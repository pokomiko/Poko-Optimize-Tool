#!/usr/bin/env python3
"""
Downloads and verifies a VPM release ZIP from an existing published GitHub Release
so a missing VPM listing entry can be recovered without rebuilding or republishing.
"""

import argparse
import hashlib
import json
import os
import re
import sys
import urllib.error
import urllib.parse
import urllib.request

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
VALIDATION_DIR = os.path.join(os.path.dirname(SCRIPT_DIR), "Validation")
for _dir in (SCRIPT_DIR, VALIDATION_DIR):
    if _dir not in sys.path:
        sys.path.insert(0, _dir)

import ensure_github_release as rel_api  # noqa: E402
import package_manifest as manifest  # noqa: E402
import validate_package  # noqa: E402


class RecoveryError(RuntimeError):
    """Raised when recovering a release asset for VPM listing update fails."""


def _parse_expected_sha_from_sums(text, zip_name):
    for raw in text.splitlines():
        line = raw.strip()
        if not line:
            continue
        parts = line.split(None, 1)
        if len(parts) == 2 and parts[1].lstrip("*").strip() == zip_name:
            sha = parts[0].lower()
            if re.fullmatch(r"[0-9a-f]{64}", sha):
                return sha
    return None


def _parse_expected_sha_from_sidecar(text):
    token = text.strip().split(None, 1)[0].lower() if text.strip() else ""
    return token if re.fullmatch(r"[0-9a-f]{64}", token) else None


def recover_release_zip(
    repo,
    tag,
    work_dir,
    *,
    api_url="https://api.github.com",
    token="",
):
    try:
        version, is_pre = manifest.parse_tag(tag)
    except ValueError as exc:
        raise RecoveryError(str(exc)) from exc
    if is_pre:
        raise RecoveryError(f"refusing to recover prerelease tag '{tag}' into stable VPM listing")

    opener = rel_api._build_opener()
    url = f"{api_url.rstrip('/')}/repos/{repo}/releases/tags/{urllib.parse.quote(tag)}"
    req = urllib.request.Request(url, headers=rel_api._api_headers(token), method="GET")
    try:
        _status, _headers, body = rel_api._request_with_retry(opener, req)
    except rel_api.ReleaseError as exc:
        raise RecoveryError(f"failed to fetch published release for tag '{tag}': {exc}") from exc

    release = json.loads(body.decode("utf-8"))
    if release.get("draft"):
        raise RecoveryError(f"release for tag '{tag}' is a draft and cannot be added to stable VPM listing")
    if release.get("prerelease"):
        raise RecoveryError(f"release for tag '{tag}' is a prerelease and cannot be added to stable VPM listing")

    zip_name = manifest.vpm_zip_name(version)
    assets = {a.get("name"): a for a in release.get("assets", [])}
    zip_asset = assets.get(zip_name)
    if zip_asset is None:
        raise RecoveryError(f"release '{tag}' is missing expected asset '{zip_name}'")

    expected_sha = None
    sums_asset = assets.get("SHA256SUMS.txt")
    sidecar_asset = assets.get(zip_name + ".sha256")
    if sums_asset is not None:
        sums_req = urllib.request.Request(
            sums_asset["url"],
            headers=rel_api._api_headers(token, accept="application/octet-stream"),
            method="GET",
        )
        _, _, sums_bytes = rel_api._request_with_retry(opener, sums_req)
        expected_sha = _parse_expected_sha_from_sums(sums_bytes.decode("utf-8-sig"), zip_name)
    if expected_sha is None and sidecar_asset is not None:
        sc_req = urllib.request.Request(
            sidecar_asset["url"],
            headers=rel_api._api_headers(token, accept="application/octet-stream"),
            method="GET",
        )
        _, _, sc_bytes = rel_api._request_with_retry(opener, sc_req)
        expected_sha = _parse_expected_sha_from_sidecar(sc_bytes.decode("utf-8-sig"))

    os.makedirs(work_dir, exist_ok=True)
    zip_path = os.path.join(work_dir, zip_name)
    dl_req = urllib.request.Request(
        zip_asset["url"],
        headers=rel_api._api_headers(token, accept="application/octet-stream"),
        method="GET",
    )
    _, _, zip_bytes = rel_api._request_with_retry(opener, dl_req)
    with open(zip_path, "wb") as handle:
        handle.write(zip_bytes)

    actual_sha = hashlib.sha256(zip_bytes).hexdigest()
    if expected_sha is not None and actual_sha != expected_sha:
        raise RecoveryError(
            f"downloaded '{zip_name}' failed checksum check against release checksum asset "
            f"(expected {expected_sha}, got {actual_sha})"
        )

    zip_errors = validate_package.validate_zip(zip_path, version, repo_root=None)
    if zip_errors:
        raise RecoveryError(
            f"recovered '{zip_name}' failed archive validation: " + "; ".join(zip_errors)
        )

    download_url = zip_asset.get("browser_download_url") or (
        f"https://github.com/{repo}/releases/download/{tag}/{zip_name}"
    )
    return {
        "status": "recovered",
        "tag": tag,
        "version": version,
        "zip_name": zip_name,
        "zip_path": os.path.abspath(zip_path),
        "zip_size": len(zip_bytes),
        "zip_sha256": actual_sha,
        "checksum_asset_verified": expected_sha is not None,
        "download_url": download_url,
        "release_url": release.get("html_url", ""),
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
    parser = argparse.ArgumentParser(description="Recover a verified VPM ZIP from an existing GitHub Release")
    parser.add_argument("--repo", required=True, help="owner/repo")
    parser.add_argument("--tag", required=True, help="Existing stable release tag (e.g. v1.2.2)")
    parser.add_argument("--work-dir", required=True, help="Directory to save downloaded ZIP")
    parser.add_argument("--api-url", default=os.environ.get("GITHUB_API_URL") or "https://api.github.com")
    parser.add_argument("--github-token-env", default="GITHUB_TOKEN")
    parser.add_argument("--summary-out", default=None)
    args = parser.parse_args()

    try:
        token = os.environ.get(args.github_token_env, "")
        result = recover_release_zip(
            args.repo,
            args.tag,
            args.work_dir,
            api_url=args.api_url,
            token=token,
        )
        _write_summary(args.summary_out, result)
        print(
            f"Recovered {result['zip_name']} from release {result['tag']} "
            f"(sha256={result['zip_sha256']}, checksum_asset_verified={result['checksum_asset_verified']})"
        )
        return 0
    except (RecoveryError, OSError, json.JSONDecodeError) as exc:
        print(f"error: {exc}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
