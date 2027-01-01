# Packaging, Tag Releases, and Automated VPM Listing

This document covers local deterministic package builds, the tag-triggered GitHub
Release workflow, automatic VPM listing updates on `gh-pages`, and recovery steps.

## Normal Release Workflow (Upstream Maintainer)

This workflow is designed to require no personal access tokens, extra secrets, or
extra repository variables under a standard branch-based (`legacy`) GitHub Pages
configuration where workflow-level `contents: write` and `pages: write` permissions
are allowed for `GITHUB_TOKEN`. The workflow uses the built-in `GITHUB_TOKEN` with
explicit job-level permissions (`contents: read` for `build`, `contents: write` for
`release`, and `contents: write` + `pages: write` for `update-vpm`).

To publish a release:

1. Update the version in `package.json` and `Editor/Core/PokoInfo.cs` (`PokoInfo.Version`).
2. Add a matching section to `CHANGELOG.md` (for example `## 1.2.3 - 2027-01-15`).
3. Commit and push the changes to `main`.
4. Create and push the matching SemVer tag:

```bash
git tag v1.2.3
git push origin v1.2.3
```

What `.github/workflows/release.yml` runs automatically on the tagged commit:

1. **`build` job (`contents: read`)**: validates tag format, SemVer consistency across tag/`package.json`/`PokoInfo.Version`/`CHANGELOG.md`, metadata, assembly boundaries, pure `netstandard2.1`, 3-assembly API checks, C# offline/regression and functional tests, and Python VPM tests; extracts release notes; builds deterministic `com.poko.optimized-tool-<ver>.zip` and `Poko.Optimized.Tool.v<ver>.unitypackage` with `.sha256` sidecars and `SHA256SUMS.txt`; validates both archives and uploads them under a rerun-safe per-attempt artifact name (`poko-release-<ver>-<run_id>-<run_attempt>`).
2. **`release` job (`contents: write`)**: downloads the exact validated artifact bundle (never rebuilds), verifies `SHA256SUMS.txt`, and calls `Tools~/Build/ensure_github_release.py` to create or idempotently verify the GitHub Release with all 5 assets attached.
   - On the upstream repository (`fork == false`), valid stable tags publish a public GitHub Release; SemVer prerelease tags (e.g. `v1.3.0-rc.1`) publish a GitHub Prerelease.
   - On forks (`fork == true`), releases are always created as **draft** (`--draft`), preventing accidental public releases during fork testing.
3. **`update-vpm` job (`contents: write`, `pages: write`)**: runs only when `!fork` and the tag is a stable release (or via manual `recover-vpm` dispatch).
   - Reads `package.json` from inside the final release ZIP and computes `zipSHA256` from the actual ZIP bytes.
   - Fetches `gh-pages`, verifies unrelated website files (`index.html`, `.nojekyll`, `Icon.png`, `fonts/`, `images/`, `video/`) are untouched, inserts only the new version entry into `index.json` in newest-first SemVer order (preserving repository identity, unknown fields, unrelated packages, and all historical versions/checksums), commits only `index.json`, and pushes without `--force` (retrying cleanly on non-fast-forward races).
   - Because commits pushed with `GITHUB_TOKEN` do not auto-trigger branch-based Pages builds, `Tools~/Build/verify_vpm_live.py --trigger-pages` checks that GitHub Pages uses branch-based (`legacy`) mode (failing explicitly on non-`legacy` modes such as `workflow`), calls `POST /repos/{owner}/{repo}/pages/builds`, monitors `GET /repos/{owner}/{repo}/pages/builds/latest`, checks the live `index.json` with cache-busting retries, and downloads the public ZIP to confirm its SHA-256 matches the listing.
   - Reports build, GitHub Release, VPM listing update, Pages deployment, live listing verification, and public ZIP integrity as separate rows in the Job Summary.

> **Repository setting note:** Ensure repository Actions workflow permissions allow the
> workflow's explicit `contents: write` and `pages: write` grants (or that branch-based
> GitHub Pages from `gh-pages` remains enabled). If your organization restricts
> `GITHUB_TOKEN` from requesting Pages builds (`HTTP 403`), check repository Actions
> settings before switching strategies.

## Local Package Building and Validation

```bash
# Build VPM ZIP, .unitypackage, .sha256 sidecars, and SHA256SUMS.txt into dist/
python3 Tools~/Build/build_packages.py --repo . --out-dir dist

# Validate archives and checksums against a release tag
python3 Tools~/Validation/validate_package.py \
  --repo . \
  --tag v1.2.2 \
  --zip dist/com.poko.optimized-tool-1.2.2.zip \
  --unitypackage dist/Poko.Optimized.Tool.v1.2.2.unitypackage \
  --checksums dist/SHA256SUMS.txt

# Validate an existing VPM index.json
python3 Tools~/Build/update_vpm_listing.py --index index.json --validate-only
```

Generated ZIP archives keep `package.json` verbatim at the archive root (no `"url"` injected).
Generated `.unitypackage` archives install under `Assets/pokomiko/Poko Optimized Tool`
using root folder GUID `a4e12b31d2352ab459a8f72cc6ab633c`.

## Dry Runs (`build-only`)

Trigger **Actions -> Release -> Run workflow** with `mode: build-only` (and optional `tag`).
This runs all validation, tests, package generation, and checksum checks without creating
a release or touching `gh-pages`.

## Recovery Procedures

The pipeline never deletes an existing GitHub Release when a later VPM listing or
GitHub Pages step fails, and never overwrites conflicting release assets or listing
versions.

- **Re-run after a transient release failure**: re-run the workflow. `ensure_github_release.py`
  detects both published and draft releases via paginated `/releases`, verifies existing
  asset SHA-256 checksums, skips exact matches, and uploads only missing assets.
- **Recover a missing VPM entry from an already published release** (without rebuilding or
  republishing):
  1. Run **Actions -> Release -> Run workflow** with `mode: recover-vpm` and `tag: vX.Y.Z`.
  2. Or run manually with a token that has `contents: write` and `pages: write`:

```bash
python3 Tools~/Build/recover_vpm_from_release.py \
  --repo pokomiko/Poko-Optimize-Tool \
  --tag v1.2.2 \
  --work-dir /tmp/poko-recover \
  --summary-out /tmp/recover.json

python3 Tools~/Build/publish_vpm_listing.py \
  --remote-url https://github.com/pokomiko/Poko-Optimize-Tool.git \
  --branch gh-pages \
  --zip /tmp/poko-recover/com.poko.optimized-tool-1.2.2.zip \
  --download-url https://github.com/pokomiko/Poko-Optimize-Tool/releases/download/v1.2.2/com.poko.optimized-tool-1.2.2.zip \
  --repo-slug pokomiko/Poko-Optimize-Tool \
  --expected-version 1.2.2 \
  --summary-out /tmp/vpm-publish.json

python3 Tools~/Build/verify_vpm_live.py \
  --trigger-pages \
  --repo pokomiko/Poko-Optimize-Tool \
  --publish-summary /tmp/vpm-publish.json \
  --summary-out /tmp/vpm-live.json
```

If an existing version in `index.json` has a different checksum or metadata,
`update_vpm_listing.py` exits with code `2` and refuses to overwrite it so the conflict
can be investigated manually.
