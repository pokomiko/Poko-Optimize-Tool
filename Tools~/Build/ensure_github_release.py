#!/usr/bin/env python3
"""
Idempotently creates or verifies a GitHub Release and its validated assets.

Detects both published and draft releases via paginated /releases?per_page=100,
reuses matching releases safely, completes missing assets from interrupted runs,
and fails without deleting or overwriting on any checksum or state conflict.
"""

import argparse
import hashlib
import json
import os
import re
import sys
import time
import urllib.error
import urllib.parse
import urllib.request

LINK_NEXT_RE = re.compile(r'<([^>]+)>;\s*rel="next"')
API_VERSION = "2022-11-28"


class ReleaseError(RuntimeError):
    """Raised when creating or verifying a GitHub Release fails."""


class ReleaseConflictError(ReleaseError):
    """Raised when an existing release or asset conflicts with local validated artifacts."""


class _StripAuthRedirectHandler(urllib.request.HTTPRedirectHandler):
    """Strips Authorization when GitHub redirects asset downloads to blob storage."""

    def redirect_request(self, req, fp, code, msg, headers, newurl):
        redirected = super().redirect_request(req, fp, code, msg, headers, newurl)
        if redirected is None:
            return None
        old_host = urllib.parse.urlsplit(req.full_url).netloc.lower()
        new_host = urllib.parse.urlsplit(newurl).netloc.lower()
        if old_host != new_host:
            redirected.remove_header("Authorization")
            redirected.remove_header("authorization")
        return redirected


def _build_opener():
    return urllib.request.build_opener(_StripAuthRedirectHandler())


def _sha256_file(path):
    digest = hashlib.sha256()
    with open(path, "rb") as handle:
        for chunk in iter(lambda: handle.read(1 << 20), b""):
            digest.update(chunk)
    return digest.hexdigest()


def _parse_checksums(checksums_path, dist_dir):
    if not os.path.isfile(checksums_path):
        raise ReleaseError(f"checksums file not found: {checksums_path}")
    entries = []
    seen = set()
    with open(checksums_path, "r", encoding="utf-8-sig") as handle:
        for line_no, raw in enumerate(handle, 1):
            line = raw.strip()
            if not line:
                continue
            parts = line.split(None, 1)
            if len(parts) != 2:
                raise ReleaseError(f"malformed line {line_no} in {checksums_path}")
            expected_sha, name = parts[0].lower(), parts[1].lstrip("*").strip()
            if not re.fullmatch(r"[0-9a-f]{64}", expected_sha):
                raise ReleaseError(f"invalid SHA-256 on line {line_no} of {checksums_path}")
            if not name or "/" in name or "\\" in name or name in seen:
                raise ReleaseError(f"invalid or duplicate filename '{name}' in {checksums_path}")
            seen.add(name)
            path = os.path.join(dist_dir, name)
            if not os.path.isfile(path):
                raise ReleaseError(f"artifact listed in checksums not found: {path}")
            actual_sha = _sha256_file(path)
            if actual_sha != expected_sha:
                raise ReleaseError(
                    f"local checksum mismatch for {name}: expected {expected_sha}, got {actual_sha}"
                )
            entries.append({
                "name": name,
                "path": path,
                "size": os.path.getsize(path),
                "sha256": actual_sha,
            })

            sidecar_name = name + ".sha256"
            sidecar_path = os.path.join(dist_dir, sidecar_name)
            if sidecar_name not in seen and os.path.isfile(sidecar_path):
                with open(sidecar_path, "r", encoding="utf-8-sig") as sc_handle:
                    sc_text = sc_handle.read().strip()
                expected_sc = f"{actual_sha}  {name}"
                if sc_text != expected_sc:
                    raise ReleaseError(
                        f"sidecar checksum mismatch for {sidecar_name}: expected {expected_sc!r}, got {sc_text!r}"
                    )
                seen.add(sidecar_name)
                entries.append({
                    "name": sidecar_name,
                    "path": sidecar_path,
                    "size": os.path.getsize(sidecar_path),
                    "sha256": _sha256_file(sidecar_path),
                })

    # Include SHA256SUMS.txt itself as a release asset.
    sum_name = os.path.basename(checksums_path)
    if sum_name not in seen:
        entries.append({
            "name": sum_name,
            "path": checksums_path,
            "size": os.path.getsize(checksums_path),
            "sha256": _sha256_file(checksums_path),
        })
    if not entries:
        raise ReleaseError(f"no release artifacts found in {checksums_path}")
    return entries


def _request_with_retry(opener, req, *, max_retries=4, retry_delay=1.5):
    for attempt in range(1, max_retries + 1):
        try:
            with opener.open(req, timeout=60) as resp:
                return resp.status, dict(resp.headers.items()), resp.read()
        except urllib.error.HTTPError as exc:
            body = exc.read()
            if exc.code in (429, 500, 502, 503, 504) and attempt < max_retries:
                retry_after = exc.headers.get("Retry-After")
                delay = float(retry_after) if retry_after and retry_after.isdigit() else retry_delay * attempt
                time.sleep(min(delay, 30.0))
                continue
            detail = body.decode("utf-8", errors="replace").strip()
            raise ReleaseError(f"HTTP {exc.code} for {req.get_method()} {req.full_url}: {detail}") from exc
        except (urllib.error.URLError, TimeoutError) as exc:
            if attempt < max_retries:
                time.sleep(retry_delay * attempt)
                continue
            raise ReleaseError(f"network error for {req.get_method()} {req.full_url}: {exc}") from exc
    raise ReleaseError(f"exhausted retries for {req.full_url}")


def _api_headers(token, accept="application/vnd.github+json", content_type=None):
    headers = {
        "Accept": accept,
        "User-Agent": "poko-optimize-tool-release-automation",
        "X-GitHub-Api-Version": API_VERSION,
    }
    if token:
        headers["Authorization"] = f"Bearer {token}"
    if content_type:
        headers["Content-Type"] = content_type
    return headers


def _find_release_by_tag(opener, api_url, repo, tag, token):
    url = f"{api_url.rstrip('/')}/repos/{repo}/releases?per_page=100"
    while url:
        req = urllib.request.Request(url, headers=_api_headers(token), method="GET")
        _status, headers, body = _request_with_retry(opener, req)
        items = json.loads(body.decode("utf-8"))
        if not isinstance(items, list):
            raise ReleaseError(f"unexpected releases payload from {url}")
        for rel in items:
            if rel.get("tag_name") == tag:
                return rel
        link_header = headers.get("Link") or headers.get("link") or ""
        match = LINK_NEXT_RE.search(link_header)
        url = match.group(1) if match else None
    return None


def _upload_asset(opener, upload_url_template, asset, token):
    base_upload = upload_url_template.split("{", 1)[0]
    upload_url = f"{base_upload}?name={urllib.parse.quote(asset['name'])}"
    with open(asset["path"], "rb") as handle:
        data = handle.read()
    content_type = "application/zip" if asset["name"].endswith(".zip") else "application/octet-stream"
    if asset["name"].endswith(".txt") or asset["name"].endswith(".sha256"):
        content_type = "text/plain; charset=utf-8"
    req = urllib.request.Request(
        upload_url,
        data=data,
        headers=_api_headers(token, content_type=content_type),
        method="POST",
    )
    _status, _headers, body = _request_with_retry(opener, req)
    uploaded = json.loads(body.decode("utf-8"))
    if uploaded.get("state") and uploaded.get("state") != "uploaded":
        raise ReleaseError(f"asset '{asset['name']}' upload ended in state {uploaded.get('state')!r}")
    return uploaded


def _download_asset_sha256(opener, asset_api_url, token):
    req = urllib.request.Request(
        asset_api_url,
        headers=_api_headers(token, accept="application/octet-stream"),
        method="GET",
    )
    _status, _headers, data = _request_with_retry(opener, req)
    return hashlib.sha256(data).hexdigest(), len(data)


def ensure_release(
    repo,
    tag,
    commit_sha,
    title,
    notes_text,
    dist_dir,
    checksums_file,
    *,
    draft=False,
    prerelease=False,
    api_url="https://api.github.com",
    token="",
):
    if not token:
        raise ReleaseError("missing GitHub token for release API operations")
    local_assets = _parse_checksums(checksums_file, dist_dir)
    opener = _build_opener()
    existing = _find_release_by_tag(opener, api_url, repo, tag, token)

    if existing is None:
        payload = json.dumps({
            "tag_name": tag,
            "target_commitish": commit_sha,
            "name": title,
            "body": notes_text,
            "draft": bool(draft),
            "prerelease": bool(prerelease),
        }).encode("utf-8")
        create_url = f"{api_url.rstrip('/')}/repos/{repo}/releases"
        req = urllib.request.Request(
            create_url,
            data=payload,
            headers=_api_headers(token, content_type="application/json"),
            method="POST",
        )
        _status, _headers, body = _request_with_retry(opener, req)
        release = json.loads(body.decode("utf-8"))
        for asset in local_assets:
            _upload_asset(opener, release["upload_url"], asset, token)
        status = "created"
    else:
        if bool(existing.get("draft")) != bool(draft):
            raise ReleaseConflictError(
                f"existing release for '{tag}' has draft={existing.get('draft')}, expected draft={bool(draft)}"
            )
        if bool(existing.get("prerelease")) != bool(prerelease):
            raise ReleaseConflictError(
                f"existing release for '{tag}' has prerelease={existing.get('prerelease')}, "
                f"expected prerelease={bool(prerelease)}"
            )
        remote_by_name = {a.get("name"): a for a in existing.get("assets", [])}
        uploaded_missing = False
        for asset in local_assets:
            remote = remote_by_name.get(asset["name"])
            if remote is not None and remote.get("state") == "starter":
                # an upload that broke off leaves this empty entry, and GitHub refuses the same name until it is gone
                req = urllib.request.Request(remote["url"], headers=_api_headers(token), method="DELETE")
                _request_with_retry(opener, req)
                remote = None
            if remote is None:
                _upload_asset(opener, existing["upload_url"], asset, token)
                uploaded_missing = True
                continue
            remote_sha, remote_size = _download_asset_sha256(opener, remote["url"], token)
            if remote_size != asset["size"] or remote_sha != asset["sha256"]:
                raise ReleaseConflictError(
                    f"existing asset '{asset['name']}' on release '{tag}' conflicts with local validated artifact "
                    f"(remote size={remote_size} sha256={remote_sha}, local size={asset['size']} sha256={asset['sha256']})"
                )
        release = existing
        status = "completed_missing_assets" if uploaded_missing else "reused"

    # Re-fetch release state to verify all expected assets are uploaded cleanly.
    verify_url = f"{api_url.rstrip('/')}/repos/{repo}/releases/{release['id']}"
    req = urllib.request.Request(verify_url, headers=_api_headers(token), method="GET")
    _status, _headers, body = _request_with_retry(opener, req)
    final_rel = json.loads(body.decode("utf-8"))
    final_by_name = {a.get("name"): a for a in final_rel.get("assets", [])}

    verified_assets = []
    zip_asset_url = ""
    for asset in local_assets:
        remote = final_by_name.get(asset["name"])
        if remote is None:
            raise ReleaseError(f"release verification failed: missing asset '{asset['name']}'")
        if remote.get("state") and remote.get("state") != "uploaded":
            raise ReleaseError(f"release verification failed: asset '{asset['name']}' state={remote.get('state')!r}")
        if remote.get("size") is not None and int(remote["size"]) != asset["size"]:
            raise ReleaseError(
                f"release verification failed: asset '{asset['name']}' size={remote['size']} != {asset['size']}"
            )
        dl_url = remote.get("browser_download_url", "")
        if asset["name"].endswith(".zip"):
            zip_asset_url = dl_url
        verified_assets.append({
            "name": asset["name"],
            "size": asset["size"],
            "sha256": asset["sha256"],
            "browser_download_url": dl_url,
        })

    return {
        "status": status,
        "release_id": final_rel["id"],
        "html_url": final_rel.get("html_url", ""),
        "tag_name": final_rel.get("tag_name", tag),
        "draft": bool(final_rel.get("draft")),
        "prerelease": bool(final_rel.get("prerelease")),
        "zip_asset_url": zip_asset_url,
        "assets": verified_assets,
    }


def _write_summary(path, payload):
    if not path:
        return
    parent = os.path.dirname(os.path.abspath(path))
    if parent:
        os.makedirs(parent, exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as handle:
        json.dump(payload, handle, indent=2, ensure_ascii=False)
        handle.write("\n")


def main():
    parser = argparse.ArgumentParser(description="Create or idempotently verify a GitHub Release")
    parser.add_argument("--repo", required=True, help="owner/repo")
    parser.add_argument("--tag", required=True)
    parser.add_argument("--commit-sha", required=True)
    parser.add_argument("--title", required=True)
    parser.add_argument("--notes-file", required=True)
    parser.add_argument("--dist-dir", required=True)
    parser.add_argument("--checksums-file", required=True)
    parser.add_argument("--draft", action="store_true")
    parser.add_argument("--prerelease", action="store_true")
    parser.add_argument("--api-url", default=os.environ.get("GITHUB_API_URL") or "https://api.github.com")
    parser.add_argument("--github-token-env", default="GITHUB_TOKEN")
    parser.add_argument("--summary-out", default=None)
    args = parser.parse_args()

    try:
        with open(args.notes_file, "r", encoding="utf-8-sig") as handle:
            notes = handle.read()
        token = os.environ.get(args.github_token_env, "")
        result = ensure_release(
            args.repo,
            args.tag,
            args.commit_sha,
            args.title,
            notes,
            args.dist_dir,
            args.checksums_file,
            draft=args.draft,
            prerelease=args.prerelease,
            api_url=args.api_url,
            token=token,
        )
        _write_summary(args.summary_out, result)
        print(
            f"GitHub Release {result['status']}: {result['tag_name']} "
            f"(draft={result['draft']}, prerelease={result['prerelease']}, assets={len(result['assets'])})"
        )
        return 0
    except ReleaseConflictError as exc:
        print(f"conflict: {exc}", file=sys.stderr)
        return 2
    except (ReleaseError, OSError, json.JSONDecodeError) as exc:
        print(f"error: {exc}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
