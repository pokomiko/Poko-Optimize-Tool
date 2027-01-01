#!/usr/bin/env python3
"""
Adapted from AvatarTuner (Copyright (c) 2026 Awake Ngine XE, MIT License)
for Poko Optimized Tool.

Extracts release notes for one version from CHANGELOG.md.

Usage:
    python3 Tools~/Build/extract_release_notes.py --version 1.2.2 [--out notes.md] [--meta-out meta.json]
"""

import argparse
import json
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

import package_manifest as manifest  # noqa: E402


def main():
    parser = argparse.ArgumentParser(description="Extract release notes for a version from CHANGELOG.md")
    parser.add_argument("--version", required=True, help="SemVer version without the leading 'v'")
    parser.add_argument("--changelog", default=None, help="Path to CHANGELOG.md (defaults to repo root)")
    parser.add_argument("--out", default=None, help="Write extracted markdown body to this path (default: stdout)")
    parser.add_argument("--meta-out", default=None, help="Optional JSON metadata output path")
    args = parser.parse_args()

    if not manifest.is_valid_semver(args.version):
        print(f"error: invalid SemVer version: {args.version!r}", file=sys.stderr)
        return 1

    repo_root = manifest.repo_root_from(__file__)
    changelog = args.changelog or os.path.join(repo_root, "CHANGELOG.md")
    if not os.path.isfile(changelog):
        print(f"error: changelog not found: {changelog}", file=sys.stderr)
        return 1

    section = manifest.find_changelog_section(manifest.read_text_utf8(changelog), args.version)
    if section is None:
        print(
            f"error: CHANGELOG.md has no section for version '{args.version}'.\n"
            f"Add a heading such as '## {args.version} - YYYY-MM-DD' before tagging.",
            file=sys.stderr,
        )
        return 1

    date, body = section
    if not body:
        print(
            f"error: CHANGELOG.md section for version '{args.version}' is empty.",
            file=sys.stderr,
        )
        return 1

    notes = body + "\n"
    if args.out:
        out_dir = os.path.dirname(args.out)
        if out_dir:
            os.makedirs(out_dir, exist_ok=True)
        with open(args.out, "w", encoding="utf-8", newline="\n") as handle:
            handle.write(notes)
        print(f"wrote {args.out}")
    else:
        sys.stdout.write(notes)

    if args.meta_out:
        meta_dir = os.path.dirname(args.meta_out)
        if meta_dir:
            os.makedirs(meta_dir, exist_ok=True)
        metadata = {
            "version": args.version,
            "tag": f"v{args.version}",
            "date": date or "",
            "prerelease": manifest.is_prerelease(args.version),
            "release_title": manifest.format_release_title(args.version, date),
        }
        with open(args.meta_out, "w", encoding="utf-8", newline="\n") as handle:
            json.dump(metadata, handle, indent=2, ensure_ascii=False)
            handle.write("\n")
        print(f"wrote {args.meta_out}")

    return 0


if __name__ == "__main__":
    sys.exit(main())
