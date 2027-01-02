#!/usr/bin/env python3
"""Writes a concise Markdown summary of offline tests, release artifacts, and VPM listing status."""

import argparse
import json
import os
import sys


def _load_json(path):
    if not path or not os.path.isfile(path):
        return None
    with open(path, "r", encoding="utf-8-sig") as handle:
        return json.load(handle)


def _load_shards(paths):
    """The results of all shards as one. None when one of them is missing, because a part must not look like the whole."""
    parts = [_load_json(p) for p in paths]
    if not parts or any(p is None for p in parts):
        return None
    whole = {key: sum(p.get(key, 0) for p in parts) for key in ("discovered", "passed", "failed", "skipped", "filtered")}
    whole["groups"] = {}
    for part in parts:
        for name, counts in part.get("groups", {}).items():
            group = whole["groups"].setdefault(name, {})
            for key, count in counts.items():
                group[key] = group.get(key, 0) + count
    whole["tests"] = [t for p in parts for t in p.get("tests", [])]
    return whole


def _format_size(num_bytes):
    if num_bytes is None:
        return "n/a"
    if num_bytes >= 1024 * 1024:
        return f"{num_bytes:,} B ({num_bytes / (1024 * 1024):.2f} MiB)"
    if num_bytes >= 1024:
        return f"{num_bytes:,} B ({num_bytes / 1024:.1f} KiB)"
    return f"{num_bytes:,} B"


def _render_test_table(lines, heading, data):
    lines.append(f"### {heading}")
    lines.append("")
    if not data:
        lines.append("_No results file found._")
        lines.append("")
        return
    lines.append("| Discovered | Passed | Failed | Skipped | Filtered |")
    lines.append("|---:|---:|---:|---:|---:|")
    lines.append(
        f"| {data.get('discovered', 0)} | {data.get('passed', 0)} | "
        f"{data.get('failed', 0)} | {data.get('skipped', 0)} | {data.get('filtered', 0)} |"
    )
    lines.append("")
    groups = data.get("groups", {})
    if groups:
        lines.append("| Group | Passed | Failed | Skipped |")
        lines.append("|---|---:|---:|---:|")
        for group_name in sorted(groups):
            g = groups[group_name]
            lines.append(
                f"| `{group_name}` | {g.get('passed', 0)} | {g.get('failed', 0)} | {g.get('skipped', 0)} |"
            )
        lines.append("")
    failures = [t for t in data.get("tests", []) if t.get("status") == "failed"]
    if failures:
        lines.append("#### Failures")
        for item in failures:
            first_line = (item.get("message") or "").splitlines()[0] if item.get("message") else ""
            lines.append(f"- `{item.get('name')}`: {first_line}")
        lines.append("")


def main():
    parser = argparse.ArgumentParser(description="Write CI/release/VPM Markdown summary")
    parser.add_argument("--title", default="Offline CI Summary")
    parser.add_argument("--package-name", default=None)
    parser.add_argument("--version", default=None)
    parser.add_argument("--tag", default=None)
    parser.add_argument("--commit-sha", default=None)
    parser.add_argument("--results", default="test-results/offline-tests.json")
    parser.add_argument("--functional-results", nargs="+", default=None, help="One file, or those of all shards")
    parser.add_argument("--vpm-results", default=None)
    parser.add_argument("--reach", default=None, help="Numbers written by check_reach.py")
    parser.add_argument("--mutations", default=None, help="Results written by run_mutations.py")
    parser.add_argument("--checksums", default=None)
    parser.add_argument("--dist-dir", default=None)
    parser.add_argument("--metadata-status", default=None)
    parser.add_argument("--compile-status", default=None)
    parser.add_argument("--build-status", default=None)
    parser.add_argument("--release-summary", default=None)
    parser.add_argument("--vpm-publish-summary", default=None)
    parser.add_argument("--vpm-live-summary", default=None)
    parser.add_argument("--out", default=None, help="Output file (defaults to GITHUB_STEP_SUMMARY or stdout)")
    args = parser.parse_args()

    lines = [f"## {args.title}", ""]

    meta_rows = []
    if args.package_name:
        meta_rows.append(("Package", f"`{args.package_name}`"))
    if args.version:
        meta_rows.append(("Version", f"`{args.version}`"))
    if args.tag:
        meta_rows.append(("Tag", f"`{args.tag}`"))
    if args.commit_sha:
        meta_rows.append(("Commit SHA", f"`{args.commit_sha}`"))
    if meta_rows:
        lines.append("| Field | Value |")
        lines.append("|---|---|")
        for label, value in meta_rows:
            lines.append(f"| {label} | {value} |")
        lines.append("")

    if args.metadata_status or args.compile_status or args.build_status:
        lines.append("### Build & Validation")
        if args.metadata_status:
            lines.append(f"- Package metadata & assembly validation: **{args.metadata_status}**")
        if args.compile_status:
            lines.append(f"- Offline C# compilation & API stub checks: **{args.compile_status}**")
        if args.build_status:
            lines.append(f"- Package build & archive validation: **{args.build_status}**")
        lines.append("")

    if args.results and os.path.isfile(args.results):
        _render_test_table(lines, "Offline & Regression Tests (C#)", _load_json(args.results))
    elif args.results and not (args.functional_results and not os.path.isfile(args.results)) and not (args.release_summary or args.vpm_publish_summary or args.vpm_live_summary):
        _render_test_table(lines, "Offline & Regression Tests (C#)", None)

    if args.functional_results:
        _render_test_table(lines, "Functional Tests of the Optimizer (C#)", _load_shards(args.functional_results))

    reach = _load_json(args.reach)
    if reach:
        lines += ["### Functions called by tests", "", f"**{reach['called']} of {reach['functions']}**, and {reach['unknown']} that .NET can not be asked about.", ""]
        lines += [f"- {text}" for text in reach["missing"]] + ([""] if reach["missing"] else [])

    mutations = _load_json(args.mutations)
    if mutations:
        lines += ["### Old mistakes that the tests find again", "", f"**{mutations['found']} of {mutations['mistakes']}**", "", "| Mistake | Found by |", "|---|---|"]
        for item in mutations["results"]:
            detail = item["detail"].splitlines()[0].replace("|", "/") if item["detail"] else ""
            lines.append(f"| {item['name']} | {detail if item['found'] else '**missed**: ' + detail} |")
        lines.append("")

    vpm_tests = _load_json(args.vpm_results) if args.vpm_results else None
    if vpm_tests is not None:
        _render_test_table(lines, "VPM Listing & Release Automation Tests (Python)", vpm_tests)

    rel_sum = _load_json(args.release_summary)
    pub_sum = _load_json(args.vpm_publish_summary)
    live_sum = _load_json(args.vpm_live_summary)

    # Show generated package table if checksums file exists.
    if args.checksums and os.path.isfile(args.checksums):
        base_dir = args.dist_dir or os.path.dirname(os.path.abspath(args.checksums))
        rows = []
        with open(args.checksums, "r", encoding="utf-8-sig") as handle:
            for raw in handle:
                text = raw.strip()
                if not text:
                    continue
                parts = text.split(None, 1)
                if len(parts) == 2:
                    sha, fname = parts[0], parts[1].lstrip("*").strip()
                    fpath = os.path.join(base_dir, fname)
                    size = os.path.getsize(fpath) if os.path.isfile(fpath) else None
                    rows.append((fname, _format_size(size), sha))
        if rows:
            lines.append("### Package Artifacts (SHA-256)")
            lines.append("")
            lines.append("| File | Size | SHA-256 |")
            lines.append("|---|---:|---|")
            for fname, size_str, sha in rows:
                lines.append(f"| `{fname}` | {size_str} | `{sha}` |")
            lines.append("")

    # Separate stage statuses for release and VPM deployment (never collapse partial success).
    needs_recovery = False
    if rel_sum or pub_sum or live_sum:
        lines.append("### Release & VPM Stage Status")
        lines.append("")
        lines.append("| Stage | Status | Details |")
        lines.append("|---|---|---|")
        if args.build_status:
            lines.append(f"| Build & Validation | `{args.build_status}` | Offline tests, compilation checks, and package archives |")
        if rel_sum:
            rstat = rel_sum.get("status", "unknown")
            rurl = rel_sum.get("html_url", "")
            detail = f"draft={rel_sum.get('draft')}, prerelease={rel_sum.get('prerelease')}"
            if rurl:
                detail += f" — {rurl}"
            lines.append(f"| GitHub Release | `{rstat}` | {detail} |")
            if rstat not in ("created", "reused", "completed_missing_assets"):
                needs_recovery = True
        if pub_sum:
            pstat = pub_sum.get("status", "unknown")
            vb = pub_sum.get("versions_before", "?")
            va = pub_sum.get("versions_after", "?")
            cb = (pub_sum.get("commit_before") or "")[:7]
            ca = (pub_sum.get("commit_after") or "")[:7]
            detail = f"branch=`{pub_sum.get('branch', 'gh-pages')}`, versions `{vb} -> {va}`, commit `{cb} -> {ca}`"
            lines.append(f"| VPM Listing Update | `{pstat}` | {detail} |")
            if pstat not in ("pushed", "idempotent_no_change", "dry_run_updated"):
                needs_recovery = True
        if live_sum:
            pg = live_sum.get("pages_deployment") or {}
            lv = live_sum.get("live_listing") or {}
            zp = live_sum.get("public_artifact") or {}
            lines.append(f"| GitHub Pages Deployment | `{pg.get('status', 'unknown')}` | {pg.get('detail') or pg.get('commit') or ''} |")
            lines.append(f"| Live Listing Verification | `{lv.get('status', 'unknown')}` | {lv.get('detail') or lv.get('listing_url') or ''} |")
            lines.append(f"| Public Artifact Integrity | `{zp.get('status', 'unknown')}` | {zp.get('detail') or zp.get('sha256') or ''} |")
            if pg.get("status") not in ("built", "already_live", "skipped"):
                needs_recovery = True
            if lv.get("status") != "verified" or zp.get("status") != "verified":
                needs_recovery = True
        lines.append("")

    if needs_recovery:
        tag_hint = args.tag or (f"v{args.version}" if args.version else "vX.Y.Z")
        lines.append("### Recovery Instructions")
        lines.append("")
        lines.append(
            f"The GitHub Release is never deleted if VPM listing or Pages verification fails. "
            f"To recover without rebuilding or republishing `{tag_hint}`:"
        )
        lines.append("")
        lines.append("1. Run **Actions -> Release -> Run workflow** with `mode: recover-vpm` and `tag: " + tag_hint + "`.")
        lines.append("2. Or run locally with a token that has `contents: write` and `pages: write`:")
        lines.append("```bash")
        lines.append(f"python3 Tools~/Build/recover_vpm_from_release.py --repo <owner/repo> --tag {tag_hint} --work-dir /tmp/poko-recover --summary-out /tmp/recover.json")
        lines.append("```")
        lines.append("Then pass the recovered ZIP and URL to `publish_vpm_listing.py` and `verify_vpm_live.py --trigger-pages`.")
        lines.append("")

    lines.append(
        "> Scope note: these checks run the real optimizer on avatars in memory, with a small imitation of Unity, its graphics "
        "card and the VRChat SDK, and compile against minimal API stubs. They do not replace a test in the real Unity Editor, "
        "a real upload, or a look at the avatar in VRChat."
    )
    output = "\n".join(lines) + "\n"

    target = args.out or os.environ.get("GITHUB_STEP_SUMMARY")
    if target:
        with open(target, "a", encoding="utf-8", newline="\n") as handle:
            handle.write(output)
    else:
        sys.stdout.write(output)
    return 0


if __name__ == "__main__":
    sys.exit(main())
