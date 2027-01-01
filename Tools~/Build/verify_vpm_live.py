#!/usr/bin/env python3
"""
Triggers and monitors a branch-based GitHub Pages build (when --trigger-pages is set),
verifies the publicly served VPM index.json using cache-busted retries, and verifies
that the public release ZIP matches the listing checksum and expected package metadata.

Reports Pages deployment, live listing verification, and public artifact integrity as
separate statuses so partial failures are never collapsed into a misleading pass.
"""

import argparse
import hashlib
import io
import json
import os
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
import zipfile

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

import package_manifest as manifest  # noqa: E402
import update_vpm_listing as vpm  # noqa: E402

API_VERSION = "2022-11-28"


class _SafeRedirectHandler(urllib.request.HTTPRedirectHandler):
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
    return urllib.request.build_opener(_SafeRedirectHandler())


def _api_headers(token):
    headers = {
        "Accept": "application/vnd.github+json",
        "User-Agent": "poko-optimize-tool-vpm-verifier",
        "X-GitHub-Api-Version": API_VERSION,
    }
    if token:
        headers["Authorization"] = f"Bearer {token}"
    return headers


def _http_get(opener, url, headers=None, timeout=30):
    req = urllib.request.Request(url, headers=headers or {}, method="GET")
    with opener.open(req, timeout=timeout) as resp:
        return resp.status, dict(resp.headers.items()), resp.read()


def _http_post_empty(opener, url, headers=None, timeout=30):
    req = urllib.request.Request(url, data=b"", headers=headers or {}, method="POST")
    with opener.open(req, timeout=timeout) as resp:
        return resp.status, dict(resp.headers.items()), resp.read()


def _cache_busted_url(url, attempt):
    sep = "&" if "?" in url else "?"
    return f"{url}{sep}cb={int(time.time() * 1000)}-{attempt}"


def _fetch_live_listing_once(opener, listing_url, timeout=30):
    headers = {
        "Cache-Control": "no-cache",
        "Pragma": "no-cache",
        "User-Agent": "poko-optimize-tool-vpm-verifier",
    }
    _status, _headers, body = _http_get(opener, _cache_busted_url(listing_url, 0), headers=headers, timeout=timeout)
    return json.loads(body.decode("utf-8-sig"))


def _trigger_and_wait_pages(
    opener,
    api_url,
    repo,
    token,
    expected_branch,
    expected_commit,
    timeout_sec,
    poll_interval,
    *,
    idempotent_no_change=False,
    listing_url="",
    package_id=manifest.PACKAGE_ID,
    version="",
    expected_sha256="",
    expected_download_url="",
    historical_versions=None,
):
    if not token:
        return {"status": "failed", "detail": "missing GitHub token for Pages API"}

    pages_url = f"{api_url.rstrip('/')}/repos/{repo}/pages"
    try:
        _status, _headers, body = _http_get(opener, pages_url, headers=_api_headers(token))
        pages_info = json.loads(body.decode("utf-8"))
    except urllib.error.HTTPError as exc:
        detail = exc.read().decode("utf-8", errors="replace").strip()
        return {
            "status": "failed",
            "detail": f"GET /pages returned HTTP {exc.code}: {detail}",
        }
    except (urllib.error.URLError, TimeoutError, json.JSONDecodeError) as exc:
        return {"status": "failed", "detail": f"failed to inspect GitHub Pages config: {exc}"}

    build_type = pages_info.get("build_type", "")
    source = pages_info.get("source") or {}
    source_branch = source.get("branch", "")
    if build_type and build_type != "legacy":
        return {
            "status": "failed",
            "build_type": build_type,
            "source_branch": source_branch,
            "detail": (
                f"GitHub Pages build_type is '{build_type}'; "
                f"POST /pages/builds only supports branch-based ('legacy') Pages"
            ),
        }
    if build_type == "legacy" and source_branch and expected_branch and source_branch != expected_branch:
        return {
            "status": "failed",
            "build_type": build_type,
            "source_branch": source_branch,
            "detail": f"GitHub Pages publishes from branch '{source_branch}', expected '{expected_branch}'",
        }

    # If the listing commit was already identical, avoid queuing a redundant build when live is already current.
    if idempotent_no_change and listing_url and version and expected_sha256:
        try:
            current = _fetch_live_listing_once(opener, listing_url, timeout=20)
            errs = vpm.validate_vpm_listing(
                current,
                expected_package_id=package_id,
                expected_version=version,
                expected_sha256=expected_sha256,
                expected_url=expected_download_url or None,
                required_historical_versions=historical_versions,
            )
            if not errs:
                return {
                    "status": "already_live",
                    "build_type": build_type,
                    "source_branch": source_branch,
                    "detail": "live index.json already contains the expected entry; skipped redundant Pages build",
                }
        except Exception:
            pass

    builds_url = f"{api_url.rstrip('/')}/repos/{repo}/pages/builds"
    deadline = time.monotonic() + timeout_sec
    build_requested = False
    last_trigger_error = ""
    trigger_status = None

    attempt = 0
    while time.monotonic() < deadline:
        attempt += 1
        try:
            code, _headers, _body = _http_post_empty(opener, builds_url, headers=_api_headers(token))
            trigger_status = code
            build_requested = True
            break
        except urllib.error.HTTPError as exc:
            detail = exc.read().decode("utf-8", errors="replace").strip()
            trigger_status = exc.code
            if exc.code in (409, 422):
                # A build is already running or queued; monitor /pages/builds/latest.
                build_requested = True
                break
            if exc.code in (403, 404):
                return {
                    "status": "failed",
                    "http_status": exc.code,
                    "build_type": build_type,
                    "source_branch": source_branch,
                    "detail": (
                        f"POST /pages/builds returned HTTP {exc.code}: {detail}. "
                        f"Ensure job grants 'pages: write' and branch-based Pages is enabled."
                    ),
                }
            if exc.code in (429, 500, 502, 503, 504):
                retry_after = exc.headers.get("Retry-After")
                wait = float(retry_after) if retry_after and retry_after.isdigit() else min(poll_interval, 15.0)
                last_trigger_error = f"HTTP {exc.code}: {detail}"
                time.sleep(min(wait, max(0.05, deadline - time.monotonic())))
                continue
            return {
                "status": "failed",
                "http_status": exc.code,
                "build_type": build_type,
                "source_branch": source_branch,
                "detail": f"POST /pages/builds returned HTTP {exc.code}: {detail}",
            }
        except (urllib.error.URLError, TimeoutError) as exc:
            last_trigger_error = str(exc)
            time.sleep(min(poll_interval, max(0.05, deadline - time.monotonic())))

    if not build_requested:
        return {
            "status": "failed",
            "build_type": build_type,
            "source_branch": source_branch,
            "detail": f"timed out requesting GitHub Pages build: {last_trigger_error}",
        }

    latest_url = f"{api_url.rstrip('/')}/repos/{repo}/pages/builds/latest"
    last_build = {}
    while time.monotonic() < deadline:
        try:
            _code, _headers, body = _http_get(opener, latest_url, headers=_api_headers(token))
            last_build = json.loads(body.decode("utf-8"))
        except urllib.error.HTTPError as exc:
            if exc.code in (429, 500, 502, 503, 504):
                time.sleep(min(poll_interval, max(0.05, deadline - time.monotonic())))
                continue
            detail = exc.read().decode("utf-8", errors="replace").strip()
            return {
                "status": "failed",
                "build_type": build_type,
                "source_branch": source_branch,
                "detail": f"GET /pages/builds/latest returned HTTP {exc.code}: {detail}",
            }
        except (urllib.error.URLError, TimeoutError, json.JSONDecodeError):
            time.sleep(min(poll_interval, max(0.05, deadline - time.monotonic())))
            continue

        state = (last_build.get("status") or "").lower()
        built_commit = last_build.get("commit") or ""
        if state == "errored":
            err_msg = (last_build.get("error") or {}).get("message") or "unknown Pages build error"
            return {
                "status": "failed",
                "build_type": build_type,
                "source_branch": source_branch,
                "build_status": state,
                "commit": built_commit,
                "detail": f"GitHub Pages build errored: {err_msg}",
            }
        if state == "built":
            if not expected_commit or built_commit == expected_commit:
                return {
                    "status": "built",
                    "http_status": trigger_status,
                    "build_type": build_type,
                    "source_branch": source_branch,
                    "build_status": state,
                    "commit": built_commit,
                }
            # A newer commit on gh-pages may have been built concurrently; let live listing verify presence.
            if listing_url and version and expected_sha256:
                try:
                    current = _fetch_live_listing_once(opener, listing_url, timeout=20)
                    errs = vpm.validate_vpm_listing(
                        current,
                        expected_package_id=package_id,
                        expected_version=version,
                        expected_sha256=expected_sha256,
                        expected_url=expected_download_url or None,
                        required_historical_versions=historical_versions,
                    )
                    if not errs:
                        return {
                            "status": "built",
                            "http_status": trigger_status,
                            "build_type": build_type,
                            "source_branch": source_branch,
                            "build_status": state,
                            "commit": built_commit,
                            "detail": "newer Pages build includes expected listing entry",
                        }
                except Exception:
                    pass

        remaining = deadline - time.monotonic()
        if remaining <= 0:
            break
        time.sleep(min(poll_interval, remaining))

    return {
        "status": "timed_out",
        "build_type": build_type,
        "source_branch": source_branch,
        "build_status": last_build.get("status", ""),
        "commit": last_build.get("commit", ""),
        "detail": f"timed out waiting for GitHub Pages build for commit {expected_commit or '(latest)'}",
    }


def _verify_live_listing(
    opener,
    listing_url,
    package_id,
    version,
    expected_sha256,
    expected_download_url,
    historical_versions,
    timeout_sec,
    poll_interval,
):
    deadline = time.monotonic() + timeout_sec
    last_errors = []
    attempts = 0
    headers = {
        "Cache-Control": "no-cache",
        "Pragma": "no-cache",
        "User-Agent": "poko-optimize-tool-vpm-verifier",
    }
    while True:
        attempts += 1
        try:
            _code, _headers, body = _http_get(opener, _cache_busted_url(listing_url, attempts), headers=headers)
            data = json.loads(body.decode("utf-8-sig"))
            errs = vpm.validate_vpm_listing(
                data,
                expected_package_id=package_id,
                expected_version=version,
                expected_sha256=expected_sha256,
                expected_url=expected_download_url or None,
                required_historical_versions=historical_versions,
            )
            if not errs:
                entry = data["packages"][package_id]["versions"][version]
                return {
                    "status": "verified",
                    "listing_url": listing_url,
                    "attempts": attempts,
                    "version_count": len(data["packages"][package_id]["versions"]),
                    "zip_url": entry["url"],
                    "zip_sha256": entry["zipSHA256"],
                }
            # Hard historical checksum/metadata corruption fails quickly only if version exists with wrong hash.
            last_errors = errs
            hard_mismatch = any(
                ("zipSHA256 mismatch" in e or "zipSHA256 changed" in e or "url mismatch" in e or "missing from" in e)
                for e in errs
            )
            if hard_mismatch and version in data.get("packages", {}).get(package_id, {}).get("versions", {}):
                return {
                    "status": "failed",
                    "listing_url": listing_url,
                    "attempts": attempts,
                    "detail": "; ".join(errs),
                }
        except urllib.error.HTTPError as exc:
            last_errors = [f"HTTP {exc.code} fetching {listing_url}"]
            if exc.code not in (404, 429, 500, 502, 503, 504):
                return {
                    "status": "failed",
                    "listing_url": listing_url,
                    "attempts": attempts,
                    "detail": last_errors[0],
                }
        except (urllib.error.URLError, TimeoutError, json.JSONDecodeError) as exc:
            last_errors = [str(exc)]

        remaining = deadline - time.monotonic()
        if remaining <= 0:
            break
        time.sleep(min(poll_interval, remaining))

    return {
        "status": "failed",
        "listing_url": listing_url,
        "attempts": attempts,
        "detail": "; ".join(last_errors) or "timed out verifying live listing",
    }


def _verify_public_zip(opener, zip_url, package_id, version, expected_sha256, timeout_sec, poll_interval):
    deadline = time.monotonic() + timeout_sec
    last_error = ""
    attempts = 0
    while True:
        attempts += 1
        try:
            _code, _headers, data = _http_get(
                opener,
                zip_url,
                headers={"User-Agent": "poko-optimize-tool-vpm-verifier"},
                timeout=60,
            )
            if not data:
                return {"status": "failed", "zip_url": zip_url, "attempts": attempts, "detail": "downloaded ZIP is empty"}
            actual_sha = hashlib.sha256(data).hexdigest()
            if actual_sha != expected_sha256:
                return {
                    "status": "failed",
                    "zip_url": zip_url,
                    "attempts": attempts,
                    "expected_sha256": expected_sha256,
                    "actual_sha256": actual_sha,
                    "detail": f"public ZIP SHA-256 mismatch: expected {expected_sha256}, got {actual_sha}",
                }
            try:
                with zipfile.ZipFile(io.BytesIO(data), "r") as zf:
                    if "package.json" not in zf.namelist():
                        return {
                            "status": "failed",
                            "zip_url": zip_url,
                            "attempts": attempts,
                            "detail": "public ZIP missing root package.json",
                        }
                    pkg = json.loads(zf.read("package.json").decode("utf-8-sig"))
            except (zipfile.BadZipFile, json.JSONDecodeError) as exc:
                return {
                    "status": "failed",
                    "zip_url": zip_url,
                    "attempts": attempts,
                    "detail": f"public ZIP invalid archive or package.json: {exc}",
                }

            if pkg.get("name") != package_id or pkg.get("version") != version:
                return {
                    "status": "failed",
                    "zip_url": zip_url,
                    "attempts": attempts,
                    "detail": f"public ZIP package.json mismatch: {pkg.get('name')}@{pkg.get('version')}",
                }
            return {
                "status": "verified",
                "zip_url": zip_url,
                "attempts": attempts,
                "size": len(data),
                "sha256": actual_sha,
            }
        except urllib.error.HTTPError as exc:
            last_error = f"HTTP {exc.code} downloading {zip_url}"
            if exc.code not in (429, 500, 502, 503, 504):
                return {"status": "failed", "zip_url": zip_url, "attempts": attempts, "detail": last_error}
        except (urllib.error.URLError, TimeoutError) as exc:
            last_error = str(exc)

        remaining = deadline - time.monotonic()
        if remaining <= 0:
            break
        time.sleep(min(poll_interval, remaining))

    return {
        "status": "failed",
        "zip_url": zip_url,
        "attempts": attempts,
        "detail": last_error or "timed out verifying public ZIP",
    }


def verify_live_vpm(
    listing_url,
    package_id,
    version,
    expected_sha256,
    *,
    expected_download_url="",
    expected_branch="gh-pages",
    expected_commit="",
    historical_versions=None,
    idempotent_no_change=False,
    trigger_pages=False,
    repo="",
    api_url="https://api.github.com",
    token="",
    pages_timeout=300.0,
    live_timeout=240.0,
    poll_interval=10.0,
):
    opener = _build_opener()
    if trigger_pages:
        pages_res = _trigger_and_wait_pages(
            opener,
            api_url,
            repo,
            token,
            expected_branch,
            expected_commit,
            pages_timeout,
            poll_interval,
            idempotent_no_change=idempotent_no_change,
            listing_url=listing_url,
            package_id=package_id,
            version=version,
            expected_sha256=expected_sha256,
            expected_download_url=expected_download_url,
            historical_versions=historical_versions,
        )
    else:
        pages_res = {"status": "skipped", "detail": "--trigger-pages not specified"}

    if trigger_pages and pages_res["status"] not in ("built", "already_live"):
        return {
            "overall_status": "failed",
            "pages_deployment": pages_res,
            "live_listing": {"status": "skipped", "detail": "skipped because Pages deployment did not succeed"},
            "public_artifact": {"status": "skipped", "detail": "skipped because Pages deployment did not succeed"},
        }

    live_res = _verify_live_listing(
        opener,
        listing_url,
        package_id,
        version,
        expected_sha256,
        expected_download_url,
        historical_versions,
        live_timeout,
        poll_interval,
    )
    if live_res["status"] != "verified":
        return {
            "overall_status": "failed",
            "pages_deployment": pages_res,
            "live_listing": live_res,
            "public_artifact": {"status": "skipped", "detail": "skipped because live listing check failed"},
        }

    zip_res = _verify_public_zip(
        opener,
        live_res["zip_url"],
        package_id,
        version,
        expected_sha256,
        live_timeout,
        poll_interval,
    )
    overall = "verified" if zip_res["status"] == "verified" else "failed"
    return {
        "overall_status": overall,
        "pages_deployment": pages_res,
        "live_listing": live_res,
        "public_artifact": zip_res,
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
    parser = argparse.ArgumentParser(description="Trigger Pages build and verify live VPM listing + public ZIP")
    parser.add_argument("--repo", default="", help="owner/repo (required with --trigger-pages)")
    parser.add_argument("--listing-url", default="", help="Permanent public VPM index.json URL")
    parser.add_argument("--package-id", default=manifest.PACKAGE_ID)
    parser.add_argument("--version", default="")
    parser.add_argument("--expected-sha256", default="")
    parser.add_argument("--expected-download-url", default="")
    parser.add_argument("--expected-commit", default="")
    parser.add_argument("--expected-branch", default="gh-pages")
    parser.add_argument("--publish-summary", default=None, help="JSON summary emitted by publish_vpm_listing.py")
    parser.add_argument("--trigger-pages", action="store_true")
    parser.add_argument("--api-url", default=os.environ.get("GITHUB_API_URL") or "https://api.github.com")
    parser.add_argument("--github-token-env", default="GITHUB_TOKEN")
    parser.add_argument("--pages-timeout", type=float, default=300.0)
    parser.add_argument("--live-timeout", type=float, default=240.0)
    parser.add_argument("--poll-interval", type=float, default=10.0)
    parser.add_argument("--summary-out", default=None)
    args = parser.parse_args()

    pub = {}
    if args.publish_summary and os.path.isfile(args.publish_summary):
        with open(args.publish_summary, "r", encoding="utf-8-sig") as handle:
            pub = json.load(handle)

    listing_url = args.listing_url or pub.get("listing_url", "")
    package_id = args.package_id or pub.get("package_id", manifest.PACKAGE_ID)
    version = args.version or pub.get("version", "")
    expected_sha256 = (args.expected_sha256 or pub.get("zip_sha256", "")).lower()
    expected_download_url = args.expected_download_url or pub.get("download_url", "")
    expected_commit = args.expected_commit or pub.get("commit_after", "")
    expected_branch = args.expected_branch or pub.get("branch", "gh-pages")
    historical_versions = pub.get("historical_versions")
    idempotent = pub.get("status") == "idempotent_no_change"

    if not listing_url or not version or not expected_sha256:
        print("error: --listing-url, --version, and --expected-sha256 (or --publish-summary) are required", file=sys.stderr)
        return 1
    if args.trigger_pages and not args.repo:
        print("error: --repo is required with --trigger-pages", file=sys.stderr)
        return 1

    token = os.environ.get(args.github_token_env, "")
    result = verify_live_vpm(
        listing_url,
        package_id,
        version,
        expected_sha256,
        expected_download_url=expected_download_url,
        expected_branch=expected_branch,
        expected_commit=expected_commit,
        historical_versions=historical_versions,
        idempotent_no_change=idempotent,
        trigger_pages=args.trigger_pages,
        repo=args.repo,
        api_url=args.api_url,
        token=token,
        pages_timeout=args.pages_timeout,
        live_timeout=args.live_timeout,
        poll_interval=args.poll_interval,
    )
    _write_summary(args.summary_out, result)
    print(
        f"VPM live verification {result['overall_status']}: "
        f"pages={result['pages_deployment']['status']}, "
        f"listing={result['live_listing']['status']}, "
        f"zip={result['public_artifact']['status']}"
    )
    if result["overall_status"] != "verified":
        for stage in ("pages_deployment", "live_listing", "public_artifact"):
            detail = result[stage].get("detail")
            if result[stage]["status"] not in ("verified", "built", "already_live", "skipped") and detail:
                print(f"error ({stage}): {detail}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
