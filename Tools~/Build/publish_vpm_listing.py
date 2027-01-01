#!/usr/bin/env python3
"""
Adapted from AvatarTuner (Copyright (c) 2026 Awake Ngine XE, MIT License)
for Poko Optimized Tool.

Safely updates index.json on a Git branch (default: gh-pages) in an isolated
temporary repository without touching the caller's working tree, overwriting
unrelated website files, or force-pushing.

Handles concurrent updates by refetching the branch and cleanly reapplying
the update when a push is rejected as non-fast-forward.
"""

import argparse
import base64
import hashlib
import json
import os
import subprocess
import sys
import tempfile
import time
import urllib.parse

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

import package_manifest as manifest  # noqa: E402
import update_vpm_listing as vpm  # noqa: E402


class PublishError(RuntimeError):
    """Raised when publishing the VPM listing branch fails."""


def _sha256_file(path):
    digest = hashlib.sha256()
    with open(path, "rb") as handle:
        for chunk in iter(lambda: handle.read(1 << 20), b""):
            digest.update(chunk)
    return digest.hexdigest()


def _snapshot_tree(root):
    snapshot = {}
    for dirpath, dirnames, filenames in os.walk(root):
        dirnames[:] = sorted(d for d in dirnames if d != ".git")
        for fn in sorted(filenames):
            full = os.path.join(dirpath, fn)
            rel = manifest.posix(os.path.relpath(full, root))
            snapshot[rel] = _sha256_file(full)
    return snapshot


def _git_env(remote_url, token_env_name):
    env = os.environ.copy()
    env.setdefault("GIT_TERMINAL_PROMPT", "0")
    token = env.get(token_env_name, "") if token_env_name else ""
    parsed = urllib.parse.urlsplit(remote_url)
    if token and parsed.scheme == "https" and parsed.netloc:
        basic = base64.b64encode(f"x-access-token:{token}".encode("utf-8")).decode("ascii")
        origin = f"{parsed.scheme}://{parsed.netloc}/"
        env["GIT_CONFIG_COUNT"] = "1"
        env["GIT_CONFIG_KEY_0"] = f"http.{origin}.extraheader"
        env["GIT_CONFIG_VALUE_0"] = f"AUTHORIZATION: basic {basic}"
    return env


def _redact(text, token):
    if not token or not text:
        return text
    basic = base64.b64encode(f"x-access-token:{token}".encode("utf-8")).decode("ascii")
    return text.replace(token, "[REDACTED]").replace(basic, "[REDACTED]")


def _run_git(args, cwd, env, token="", check=True):
    proc = subprocess.run(
        ["git", *args],
        cwd=cwd,
        env=env,
        capture_output=True,
        text=True,
        encoding="utf-8",
        errors="replace",
    )
    if check and proc.returncode != 0:
        err = _redact((proc.stderr or proc.stdout).strip(), token)
        raise PublishError(f"git {' '.join(args)} failed (exit {proc.returncode}): {err}")
    return proc


def _is_non_fast_forward(output):
    lower = (output or "").lower()
    return any(
        needle in lower
        for needle in ("non-fast-forward", "fetch first", "failed to push some refs", "stale info")
    )


def _is_transient_git_error(output):
    lower = (output or "").lower()
    return any(
        needle in lower
        for needle in (
            "connection reset",
            "timed out",
            "could not resolve host",
            "unable to access",
            "the requested url returned error: 5",
            "the requested url returned error: 429",
            "temporary failure",
        )
    )


def publish_listing(
    remote_url,
    branch,
    zip_path,
    download_url,
    *,
    expected_package_id=manifest.PACKAGE_ID,
    expected_version=None,
    repo_slug=None,
    token_env="GITHUB_TOKEN",
    author_name="github-actions[bot]",
    author_email="41898282+github-actions[bot]@users.noreply.github.com",
    max_retries=5,
    retry_delay=2.0,
    allow_prerelease=False,
    dry_run=False,
):
    if max_retries < 1:
        raise PublishError("max_retries must be >= 1")
    token = os.environ.get(token_env, "") if token_env else ""
    env = _git_env(remote_url, token_env)

    # Validate package ZIP and URL before touching the remote branch.
    pkg_id, version, zip_sha256, _entry = vpm.load_and_validate_zip_entry(
        zip_path,
        download_url,
        expected_package_id=expected_package_id,
        expected_version=expected_version,
        repo_slug=repo_slug,
        allow_prerelease=allow_prerelease,
    )

    with tempfile.TemporaryDirectory(prefix="poko-vpm-publish-") as workdir:
        _run_git(["init", "-q"], workdir, env, token)
        _run_git(["config", "user.name", author_name], workdir, env, token)
        _run_git(["config", "user.email", author_email], workdir, env, token)
        _run_git(["remote", "add", "origin", remote_url], workdir, env, token)

        last_error = None
        for attempt in range(1, max_retries + 1):
            fetch = _run_git(
                ["fetch", "--depth=1", "origin", f"refs/heads/{branch}"],
                workdir,
                env,
                token,
                check=False,
            )
            if fetch.returncode != 0:
                detail = _redact((fetch.stderr or fetch.stdout).strip(), token)
                last_error = f"fetch failed on attempt {attempt}: {detail}"
                if attempt < max_retries and _is_transient_git_error(detail):
                    time.sleep(retry_delay * attempt)
                    continue
                raise PublishError(last_error)

            _run_git(["checkout", "--force", "--detach", "FETCH_HEAD"], workdir, env, token)
            _run_git(["clean", "-fdq"], workdir, env, token)
            commit_before = _run_git(["rev-parse", "HEAD"], workdir, env, token).stdout.strip()

            before_tree = _snapshot_tree(workdir)
            index_path = os.path.join(workdir, "index.json")
            if not os.path.isfile(index_path):
                raise PublishError(f"branch '{branch}' does not contain index.json")

            update_res = vpm.update_listing_file(
                index_path,
                zip_path,
                download_url,
                expected_package_id=pkg_id,
                expected_version=version,
                repo_slug=repo_slug,
                allow_prerelease=allow_prerelease,
                dry_run=False,
            )

            after_tree = _snapshot_tree(workdir)
            if set(before_tree.keys()) != set(after_tree.keys()):
                raise PublishError("unexpected file addition or deletion while updating index.json")
            unrelated = sorted(k for k in before_tree if k != "index.json")
            for rel in unrelated:
                if before_tree[rel] != after_tree[rel]:
                    raise PublishError(f"unrelated website file changed unexpectedly: {rel}")

            if update_res["status"] == "unchanged":
                return {
                    "status": "idempotent_no_change",
                    "branch": branch,
                    "commit_before": commit_before,
                    "commit_after": commit_before,
                    "package_id": update_res["package_id"],
                    "version": update_res["version"],
                    "zip_sha256": update_res["zip_sha256"],
                    "download_url": update_res["download_url"],
                    "listing_url": update_res["listing_url"],
                    "versions_before": update_res["versions_before"],
                    "versions_after": update_res["versions_after"],
                    "historical_versions": update_res["historical_versions"],
                    "attempts": attempt,
                    "unrelated_files_checked": len(unrelated),
                }

            if dry_run:
                return {
                    "status": "dry_run_updated",
                    "branch": branch,
                    "commit_before": commit_before,
                    "commit_after": commit_before,
                    "package_id": update_res["package_id"],
                    "version": update_res["version"],
                    "zip_sha256": update_res["zip_sha256"],
                    "download_url": update_res["download_url"],
                    "listing_url": update_res["listing_url"],
                    "versions_before": update_res["versions_before"],
                    "versions_after": update_res["versions_after"],
                    "historical_versions": update_res["historical_versions"],
                    "attempts": attempt,
                    "unrelated_files_checked": len(unrelated),
                }

            _run_git(["add", "--", "index.json"], workdir, env, token)
            staged = _run_git(["diff", "--cached", "--name-only"], workdir, env, token).stdout.splitlines()
            if staged != ["index.json"]:
                raise PublishError(f"refusing to commit unexpected staged files: {staged!r}")

            commit_msg = f"vpm: add {pkg_id} {version}"
            _run_git(["commit", "-q", "-m", commit_msg], workdir, env, token)
            commit_after = _run_git(["rev-parse", "HEAD"], workdir, env, token).stdout.strip()

            push = _run_git(
                ["push", "origin", f"HEAD:refs/heads/{branch}"],
                workdir,
                env,
                token,
                check=False,
            )
            if push.returncode == 0:
                return {
                    "status": "pushed",
                    "branch": branch,
                    "commit_before": commit_before,
                    "commit_after": commit_after,
                    "package_id": update_res["package_id"],
                    "version": update_res["version"],
                    "zip_sha256": update_res["zip_sha256"],
                    "download_url": update_res["download_url"],
                    "listing_url": update_res["listing_url"],
                    "versions_before": update_res["versions_before"],
                    "versions_after": update_res["versions_after"],
                    "historical_versions": update_res["historical_versions"],
                    "attempts": attempt,
                    "unrelated_files_checked": len(unrelated),
                }

            detail = _redact((push.stderr or push.stdout).strip(), token)
            last_error = f"push failed on attempt {attempt}: {detail}"
            if attempt < max_retries and (_is_non_fast_forward(detail) or _is_transient_git_error(detail)):
                time.sleep(retry_delay * attempt)
                continue
            raise PublishError(last_error)

    raise PublishError(last_error or "VPM listing publish failed")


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
    parser = argparse.ArgumentParser(description="Safely publish an updated VPM index.json to gh-pages")
    parser.add_argument("--remote-url", required=True, help="Git remote URL or local bare repository path")
    parser.add_argument("--branch", default="gh-pages", help="Target branch (default: gh-pages)")
    parser.add_argument("--zip", dest="zip_path", required=True, help="Path to validated final release VPM ZIP")
    parser.add_argument("--download-url", required=True, help="Public HTTPS release asset URL")
    parser.add_argument("--expected-package-id", default=manifest.PACKAGE_ID)
    parser.add_argument("--expected-version", default=None)
    parser.add_argument("--repo-slug", default=None, help="Optional owner/repo to enforce exact GitHub release URL")
    parser.add_argument("--github-token-env", default="GITHUB_TOKEN")
    parser.add_argument("--author-name", default="github-actions[bot]")
    parser.add_argument("--author-email", default="41898282+github-actions[bot]@users.noreply.github.com")
    parser.add_argument("--max-retries", type=int, default=5)
    parser.add_argument("--retry-delay", type=float, default=2.0)
    parser.add_argument("--allow-prerelease", action="store_true", help="Allow prerelease versions (tests only)")
    parser.add_argument("--dry-run", action="store_true", help="Compute and verify commit payload without pushing")
    parser.add_argument("--summary-out", default=None, help="Write JSON summary to this path")
    args = parser.parse_args()

    try:
        result = publish_listing(
            args.remote_url,
            args.branch,
            args.zip_path,
            args.download_url,
            expected_package_id=args.expected_package_id,
            expected_version=args.expected_version,
            repo_slug=args.repo_slug,
            token_env=args.github_token_env,
            author_name=args.author_name,
            author_email=args.author_email,
            max_retries=args.max_retries,
            retry_delay=args.retry_delay,
            allow_prerelease=args.allow_prerelease,
            dry_run=args.dry_run,
        )
        _write_summary(args.summary_out, result)
        print(
            f"VPM publish {result['status']}: {result['package_id']} {result['version']} "
            f"on {result['branch']} ({result['commit_before'][:7]} -> {result['commit_after'][:7]}, "
            f"versions {result['versions_before']} -> {result['versions_after']}, "
            f"unrelated files verified={result['unrelated_files_checked']})"
        )
        return 0
    except vpm.ConflictError as exc:
        print(f"conflict: {exc}", file=sys.stderr)
        return 2
    except (vpm.ListingError, PublishError) as exc:
        print(f"error: {exc}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
