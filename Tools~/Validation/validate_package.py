#!/usr/bin/env python3
"""
Validates Poko Optimized Tool repository metadata, assembly definitions, Unity .meta GUIDs,
version tags, generated release archives (.zip and .unitypackage), and SHA-256 checksums.

Usage:
    python3 Tools~/Validation/validate_package.py --repo .
    python3 Tools~/Validation/validate_package.py --repo . --tag v1.2.2 [--github-output path]
    python3 Tools~/Validation/validate_package.py --repo . --zip dist/*.zip --unitypackage dist/*.unitypackage --checksums dist/SHA256SUMS.txt
"""

import argparse
import hashlib
import json
import os
import re
import sys
import tarfile
import zipfile
import zlib

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
BUILD_DIR = os.path.join(os.path.dirname(SCRIPT_DIR), "Build")
if BUILD_DIR not in sys.path:
    sys.path.insert(0, BUILD_DIR)

import package_manifest as manifest  # noqa: E402


def _sha256(path):
    digest = hashlib.sha256()
    with open(path, "rb") as handle:
        for chunk in iter(lambda: handle.read(1 << 20), b""):
            digest.update(chunk)
    return digest.hexdigest()


def _is_safe_archive_path(name):
    if not name or name.startswith("/") or name.startswith("\\") or "\\" in name:
        return False
    if re.match(r"^[A-Za-z]:", name):
        return False
    parts = name.rstrip("/").split("/")
    return ".." not in parts and "." not in parts


def validate_package_json(repo_root, errors):
    pkg_path = os.path.join(repo_root, "package.json")
    if not os.path.isfile(pkg_path):
        errors.append("missing package.json")
        return None
    try:
        pkg = manifest.read_json_file(pkg_path)
    except Exception as exc:
        errors.append(f"package.json is not valid JSON: {exc}")
        return None
    if not isinstance(pkg, dict):
        errors.append("package.json root must be a JSON object")
        return None

    for field in ("name", "displayName", "version", "license", "author", "unity", "description", "vpmDependencies"):
        if field not in pkg or not pkg[field]:
            errors.append(f"package.json missing required field '{field}'")

    if pkg.get("name") != manifest.PACKAGE_ID:
        errors.append(f"package.json name must be '{manifest.PACKAGE_ID}', got {pkg.get('name')!r}")
    if pkg.get("license") != "MIT":
        errors.append(f"package.json license expected 'MIT', got {pkg.get('license')!r}")
    version = pkg.get("version", "")
    if not manifest.is_valid_semver(version):
        errors.append(f"package.json version is not valid SemVer: {version!r}")

    vpm_deps = pkg.get("vpmDependencies")
    if isinstance(vpm_deps, dict):
        if "com.vrchat.avatars" not in vpm_deps:
            errors.append("package.json vpmDependencies must declare 'com.vrchat.avatars'")
        # NDMF is optional and must not become a hard VPM dependency.
        if "nadena.dev.ndmf" in vpm_deps:
            errors.append("package.json vpmDependencies must not require optional 'nadena.dev.ndmf'")
    else:
        errors.append("package.json vpmDependencies must be an object")

    return pkg


def validate_asmdefs(repo_root, errors):
    specs = {
        "Runtime/PokoOptimizedTool.Runtime.asmdef": {
            "name": "PokoOptimizedTool.Runtime",
            "includePlatforms": [],
            "must_ref": {"VRC.SDKBase"},
            "forbid_ref_prefix": ("PokoOptimizedTool.Editor", "PokoOptimizedTool.Ndmf", "UnityEditor", "VRC.SDKBase.Editor", "nadena.dev.ndmf"),
            "require_ndmf_define": False,
        },
        "Editor/PokoOptimizedTool.Editor.asmdef": {
            "name": "PokoOptimizedTool.Editor",
            "includePlatforms": ["Editor"],
            "must_ref": {"PokoOptimizedTool.Runtime", "VRC.SDKBase", "VRC.SDKBase.Editor", "VRC.SDK3A"},
            "forbid_ref_prefix": ("PokoOptimizedTool.Ndmf", "nadena.dev.ndmf"),
            "require_ndmf_define": False,
        },
        "Editor/Ndmf/PokoOptimizedTool.Ndmf.asmdef": {
            "name": "PokoOptimizedTool.Ndmf",
            "includePlatforms": ["Editor"],
            "must_ref": {"PokoOptimizedTool.Runtime", "PokoOptimizedTool.Editor", "nadena.dev.ndmf", "nadena.dev.ndmf.runtime"},
            "forbid_ref_prefix": (),
            "require_ndmf_define": True,
        },
    }

    for rel_path, spec in specs.items():
        abs_path = os.path.join(repo_root, rel_path)
        if not os.path.isfile(abs_path):
            errors.append(f"missing assembly definition: {rel_path}")
            continue
        try:
            data = manifest.read_json_file(abs_path)
        except Exception as exc:
            errors.append(f"{rel_path} is not valid JSON: {exc}")
            continue
        if not isinstance(data, dict):
            errors.append(f"{rel_path} root must be a JSON object")
            continue
        if data.get("name") != spec["name"]:
            errors.append(f"{rel_path} name must be '{spec['name']}', got {data.get('name')!r}")
        if data.get("includePlatforms") != spec["includePlatforms"]:
            errors.append(
                f"{rel_path} includePlatforms must be {spec['includePlatforms']}, got {data.get('includePlatforms')!r}"
            )
        if data.get("allowUnsafeCode") is not False:
            errors.append(f"{rel_path} allowUnsafeCode must be false")
        refs = data.get("references", [])
        if not isinstance(refs, list):
            errors.append(f"{rel_path} references must be a list")
            continue
        ref_set = set(refs)
        for req in spec["must_ref"]:
            if req not in ref_set:
                errors.append(f"{rel_path} missing required reference '{req}'")
        for ref in refs:
            for forbidden in spec["forbid_ref_prefix"]:
                if ref == forbidden or ref.startswith(forbidden + "."):
                    errors.append(f"{rel_path} has disallowed reference '{ref}'")
        if spec["require_ndmf_define"]:
            defines = data.get("defineConstraints", [])
            if "POKO_NDMF" not in defines:
                errors.append(f"{rel_path} must guard optional NDMF integration with defineConstraints ['POKO_NDMF']")
            vdefs = data.get("versionDefines", [])
            if not any(
                isinstance(v, dict)
                and v.get("name") == "nadena.dev.ndmf"
                and v.get("define") == "POKO_NDMF"
                and v.get("expression")
                for v in vdefs
            ):
                errors.append(f"{rel_path} must define POKO_NDMF via versionDefines for 'nadena.dev.ndmf'")

    # Ensure no unexpected .asmdef files snuck into shippable directories.
    expected = set(specs.keys())
    for root_dir in manifest.INCLUDE_DIRS:
        abs_root = os.path.join(repo_root, root_dir)
        if not os.path.isdir(abs_root):
            continue
        for dirpath, _dirnames, filenames in os.walk(abs_root):
            for fn in filenames:
                if fn.endswith(".asmdef"):
                    rel = manifest.posix(os.path.relpath(os.path.join(dirpath, fn), repo_root))
                    if rel not in expected:
                        errors.append(f"unexpected assembly definition in shippable tree: {rel}")


def validate_repo(repo_root):
    errors = []
    pkg = validate_package_json(repo_root, errors)

    for rel in manifest.REQUIRED_FILES:
        if not os.path.isfile(os.path.join(repo_root, rel)):
            errors.append(f"required file missing: {rel}")

    if pkg is not None:
        version = pkg.get("version", "")
        poko_ver = manifest.read_poko_info_version(repo_root) if os.path.isfile(
            os.path.join(repo_root, "Editor", "Core", "PokoInfo.cs")
        ) else None
        if poko_ver is None:
            errors.append("could not parse PokoInfo.Version in Editor/Core/PokoInfo.cs")
        elif poko_ver != version:
            errors.append(f"version mismatch: package.json='{version}' != PokoInfo.Version='{poko_ver}'")

        changelog_path = os.path.join(repo_root, "CHANGELOG.md")
        if os.path.isfile(changelog_path) and manifest.is_valid_semver(version):
            section = manifest.find_changelog_section(manifest.read_text_utf8(changelog_path), version)
            if section is None:
                errors.append(f"CHANGELOG.md has no section for version '{version}'")
            elif not section[1]:
                errors.append(f"CHANGELOG.md section for version '{version}' is empty")

    validate_asmdefs(repo_root, errors)

    # Validate shippable files, dirs, .meta parity, orphan .meta files, and GUID uniqueness.
    guids = {}
    shippable_items = []

    def check_meta(rel_path):
        abs_path = os.path.join(repo_root, rel_path)
        meta_path = abs_path + ".meta"
        if not os.path.isfile(meta_path):
            errors.append(f"missing .meta file for: {rel_path}")
            return
        guid = manifest.read_guid(meta_path)
        if guid is None:
            errors.append(f"invalid .meta file (missing 32-hex lowercase guid): {rel_path}.meta")
            return
        if guid in guids:
            errors.append(f"duplicate GUID '{guid}' in {guids[guid]} and {rel_path}.meta")
        else:
            guids[guid] = f"{rel_path}.meta"

    for root_file in manifest.INCLUDE_FILES:
        if os.path.isfile(os.path.join(repo_root, root_file)):
            shippable_items.append(root_file)
            check_meta(root_file)

    for root_dir in manifest.INCLUDE_DIRS:
        abs_root = os.path.join(repo_root, root_dir)
        if not os.path.isdir(abs_root):
            errors.append(f"missing required directory: {root_dir}")
            continue
        check_meta(root_dir)
        for dirpath, dirnames, filenames in os.walk(abs_root):
            dirnames.sort()
            filenames.sort()
            for d in dirnames:
                rel = manifest.posix(os.path.relpath(os.path.join(dirpath, d), repo_root))
                reason = manifest.is_forbidden_path(rel)
                if reason:
                    errors.append(f"forbidden directory in shippable tree: {rel} ({reason})")
                    continue
                shippable_items.append(rel)
                check_meta(rel)
            for fn in filenames:
                rel = manifest.posix(os.path.relpath(os.path.join(dirpath, fn), repo_root))
                if fn.endswith(".meta"):
                    target = os.path.join(dirpath, fn[:-5])
                    if not os.path.exists(target):
                        errors.append(f"orphan .meta file with no matching asset: {rel}")
                    continue
                reason = manifest.is_forbidden_path(rel)
                if reason:
                    errors.append(f"forbidden file in shippable tree: {rel} ({reason})")
                    continue
                shippable_items.append(rel)
                check_meta(rel)

    # Ensure root folder GUID for .unitypackage does not collide with any repo GUID.
    if manifest.UNITYPACKAGE_ROOT_GUID in guids:
        errors.append(
            f"unitypackage root GUID '{manifest.UNITYPACKAGE_ROOT_GUID}' collides with {guids[manifest.UNITYPACKAGE_ROOT_GUID]}"
        )

    # Runtime sources must never reference Editor/NDMF APIs even by using directive.
    rt_dir = os.path.join(repo_root, "Runtime")
    if os.path.isdir(rt_dir):
        for fn in sorted(os.listdir(rt_dir)):
            if not fn.endswith(".cs"):
                continue
            text = manifest.read_text_utf8(os.path.join(rt_dir, fn))
            if re.search(r"\bUnityEditor\b|\bnadena\.dev\.ndmf\b", text):
                errors.append(f"Runtime/{fn} references Editor or NDMF namespace")

    return errors


def validate_zip(zip_path, expected_version, repo_root=None):
    errors = []
    if not os.path.isfile(zip_path):
        return [f"ZIP archive not found: {zip_path}"]
    if os.path.getsize(zip_path) == 0:
        return [f"ZIP archive is empty: {zip_path}"]

    try:
        with zipfile.ZipFile(zip_path, "r") as zf:
            infos = zf.infolist()
            if not infos:
                return [f"ZIP archive contains no entries: {zip_path}"]

            try:
                bad = zf.testzip()
            except (zipfile.BadZipFile, zlib.error, EOFError, OSError) as exc:
                errors.append(f"ZIP archive failed integrity check: {exc}")
                return errors
            if bad is not None:
                errors.append(f"ZIP archive failed CRC check at entry: {bad}")

            seen = set()
            names = set()
            for info in infos:
                name = info.filename
                if not _is_safe_archive_path(name):
                    errors.append(f"unsafe ZIP entry path: {name!r}")
                if name in seen:
                    errors.append(f"duplicate ZIP entry: {name}")
                seen.add(name)
                names.add(name)
                if name != "package.json":
                    reason = manifest.is_forbidden_path(name)
                    if reason:
                        errors.append(f"forbidden entry in ZIP: {name} ({reason})")

            if "package.json" not in names:
                errors.append("ZIP missing package.json at archive root")
            else:
                try:
                    pkg = json.loads(zf.read("package.json").decode("utf-8-sig"))
                except Exception as exc:
                    errors.append(f"ZIP package.json is invalid JSON: {exc}")
                    pkg = None
                if pkg is not None:
                    if pkg.get("name") != manifest.PACKAGE_ID:
                        errors.append(f"ZIP package.json name mismatch: {pkg.get('name')!r}")
                    if pkg.get("version") != expected_version:
                        errors.append(
                            f"ZIP package.json version mismatch: got {pkg.get('version')!r}, expected {expected_version!r}"
                        )
                    if repo_root is not None:
                        repo_pkg_bytes = open(os.path.join(repo_root, "package.json"), "rb").read()
                        if zf.read("package.json") != repo_pkg_bytes:
                            errors.append("ZIP package.json differs from repository package.json")

            for req in manifest.REQUIRED_FILES:
                if req not in names:
                    errors.append(f"ZIP missing required file: {req}")

            guids = {}
            for name in sorted(names):
                if name.endswith(".meta"):
                    raw = zf.read(name).decode("utf-8-sig", errors="replace").replace("\r\n", "\n")
                    m = manifest.GUID_RE.search(raw)
                    if not m:
                        errors.append(f"ZIP .meta has invalid/missing GUID: {name}")
                    elif m.group(1) in guids:
                        errors.append(f"ZIP duplicate GUID '{m.group(1)}' in {guids[m.group(1)]} and {name}")
                    else:
                        guids[m.group(1)] = name
                    continue
                target = name.rstrip("/")
                if target + ".meta" not in names:
                    errors.append(f"ZIP entry missing matching .meta: {name}")
                if repo_root is not None and not name.endswith("/"):
                    repo_file = os.path.join(repo_root, name)
                    if os.path.isfile(repo_file):
                        with open(repo_file, "rb") as handle:
                            if zf.read(name) != handle.read():
                                errors.append(f"ZIP file content differs from repo: {name}")
    except (zipfile.BadZipFile, zlib.error, EOFError, OSError) as exc:
        errors.append(f"ZIP archive is corrupted: {exc}")

    return errors


def validate_unitypackage(up_path, expected_version, repo_root=None):
    errors = []
    if not os.path.isfile(up_path):
        return [f".unitypackage not found: {up_path}"]
    if os.path.getsize(up_path) == 0:
        return [f".unitypackage is empty: {up_path}"]

    prefix = manifest.UNITYPACKAGE_INSTALL_ROOT
    try:
        with tarfile.open(up_path, "r:gz") as tar:
            members = tar.getmembers()
            if not members:
                return [f".unitypackage archive is empty: {up_path}"]

            seen_members = set()
            by_guid = {}
            for member in members:
                if member.name in seen_members:
                    errors.append(f"duplicate tar entry in .unitypackage: {member.name}")
                seen_members.add(member.name)
                if not _is_safe_archive_path(member.name):
                    errors.append(f"unsafe tar entry in .unitypackage: {member.name!r}")
                parts = member.name.split("/")
                if len(parts) == 1 and member.isdir() and re.fullmatch(r"[0-9a-f]{32}", parts[0]):
                    by_guid.setdefault(parts[0], {})
                    continue
                if len(parts) != 2 or not re.fullmatch(r"[0-9a-f]{32}", parts[0]):
                    errors.append(f"unexpected tar layout in .unitypackage: {member.name}")
                    continue
                guid, kind = parts
                if kind not in ("asset", "asset.meta", "pathname"):
                    errors.append(f"unexpected member kind in .unitypackage: {member.name}")
                    continue
                extracted = tar.extractfile(member)
                if extracted is None:
                    errors.append(f"unreadable .unitypackage member: {member.name}")
                    continue
                by_guid.setdefault(guid, {})[kind] = extracted.read()

            seen_paths = {}
            assets_by_rel = {}
            for guid, parts in by_guid.items():
                if "pathname" not in parts or "asset.meta" not in parts:
                    errors.append(f".unitypackage GUID '{guid}' missing pathname or asset.meta")
                    continue
                raw_path = parts["pathname"].decode("utf-8", errors="replace").splitlines()[0]
                if not _is_safe_archive_path(raw_path):
                    errors.append(f".unitypackage unsafe pathname: {raw_path!r}")
                if raw_path in seen_paths:
                    errors.append(f".unitypackage duplicate pathname: {raw_path}")
                seen_paths[raw_path] = guid

                meta_text = parts["asset.meta"].decode("utf-8-sig", errors="replace").replace("\r\n", "\n")
                m = manifest.GUID_RE.search(meta_text)
                if not m or m.group(1) != guid:
                    errors.append(f".unitypackage asset.meta GUID mismatch for {raw_path} (folder={guid})")

                if raw_path != prefix and not raw_path.startswith(prefix + "/"):
                    errors.append(f".unitypackage entry outside install root '{prefix}': {raw_path}")
                    continue
                if raw_path == prefix:
                    if guid != manifest.UNITYPACKAGE_ROOT_GUID:
                        errors.append(
                            f".unitypackage root folder GUID mismatch: got {guid}, expected {manifest.UNITYPACKAGE_ROOT_GUID}"
                        )
                    continue
                rel = raw_path[len(prefix) + 1:]
                reason = manifest.is_forbidden_path(rel)
                if reason:
                    errors.append(f"forbidden entry in .unitypackage: {rel} ({reason})")
                if "asset" in parts:
                    assets_by_rel[rel] = parts["asset"]

            for req in manifest.REQUIRED_FILES:
                if req not in assets_by_rel:
                    errors.append(f".unitypackage missing required asset: {req}")

            if "package.json" in assets_by_rel:
                try:
                    pkg = json.loads(assets_by_rel["package.json"].decode("utf-8-sig"))
                except Exception as exc:
                    errors.append(f".unitypackage package.json is invalid JSON: {exc}")
                    pkg = None
                if pkg is not None:
                    if pkg.get("name") != manifest.PACKAGE_ID:
                        errors.append(f".unitypackage package.json name mismatch: {pkg.get('name')!r}")
                    if pkg.get("version") != expected_version:
                        errors.append(
                            f".unitypackage package.json version mismatch: got {pkg.get('version')!r}, expected {expected_version!r}"
                        )

            if repo_root is not None:
                for rel, data in assets_by_rel.items():
                    repo_file = os.path.join(repo_root, rel)
                    if os.path.isfile(repo_file):
                        with open(repo_file, "rb") as handle:
                            if data != handle.read():
                                errors.append(f".unitypackage asset differs from repo: {rel}")
    except (tarfile.TarError, OSError, EOFError) as exc:
        errors.append(f".unitypackage archive is corrupted: {exc}")

    return errors


def validate_checksums(checksums_path, archive_paths):
    errors = []
    if not os.path.isfile(checksums_path):
        return [f"checksum file not found: {checksums_path}"]

    expected = {}
    for line in manifest.read_text_utf8(checksums_path).splitlines():
        line = line.strip()
        if not line:
            continue
        match = re.fullmatch(r"([0-9a-f]{64})\s+\*?(.+)", line)
        if not match:
            errors.append(f"invalid checksum line in {checksums_path}: {line!r}")
            continue
        expected[match.group(2)] = match.group(1)

    for archive in archive_paths:
        base = os.path.basename(archive)
        if not os.path.isfile(archive):
            errors.append(f"archive missing for checksum verification: {archive}")
            continue
        actual = _sha256(archive)
        if base not in expected:
            errors.append(f"{checksums_path} missing entry for {base}")
        elif expected[base] != actual:
            errors.append(f"SHA-256 mismatch for {base}: expected {expected[base]}, actual {actual}")
        sidecar = archive + ".sha256"
        if not os.path.isfile(sidecar):
            errors.append(f"missing .sha256 sidecar: {sidecar}")
        else:
            side_text = manifest.read_text_utf8(sidecar).strip()
            m = re.fullmatch(r"([0-9a-f]{64})\s+\*?(.+)", side_text)
            if not m or m.group(2) != base or m.group(1) != actual:
                errors.append(f"invalid or mismatched sidecar {sidecar}: {side_text!r} (actual {actual})")

    return errors


def main():
    parser = argparse.ArgumentParser(description="Validate Poko Optimized Tool package, tag, and archives")
    parser.add_argument("--repo", default=None, help="Repository root")
    parser.add_argument("--tag", default=None, help="Validate a release tag (e.g. v1.2.2) against package metadata")
    parser.add_argument("--version", default=None, help="Validate an explicit version string (without leading v)")
    parser.add_argument("--zip", dest="zip_path", default=None, help="VPM ZIP archive to verify")
    parser.add_argument("--unitypackage", dest="up_path", default=None, help=".unitypackage archive to verify")
    parser.add_argument("--checksums", default=None, help="SHA256SUMS.txt file to verify")
    parser.add_argument("--github-output", default=None, help="Append validated release outputs to this file")
    parser.add_argument("--json-out", default=None, help="Write validated release metadata JSON to this path")
    args = parser.parse_args()

    repo_root = os.path.abspath(args.repo or manifest.repo_root_from(__file__))
    errors = validate_repo(repo_root)

    tag_info = None
    if args.tag is not None or args.version is not None:
        raw_tag = args.tag if args.tag is not None else f"v{args.version}"
        try:
            tag_version, prerelease = manifest.parse_tag(raw_tag)
        except ValueError as exc:
            errors.append(str(exc))
            tag_version, prerelease = None, False

        if tag_version is not None:
            pkg_path = os.path.join(repo_root, "package.json")
            pkg_ver = manifest.read_json_file(pkg_path).get("version") if os.path.isfile(pkg_path) else None
            poko_ver = manifest.read_poko_info_version(repo_root) if os.path.isfile(
                os.path.join(repo_root, "Editor", "Core", "PokoInfo.cs")
            ) else None
            if pkg_ver != tag_version:
                errors.append(f"tag version '{tag_version}' does not match package.json version '{pkg_ver}'")
            if poko_ver != tag_version:
                errors.append(f"tag version '{tag_version}' does not match PokoInfo.Version '{poko_ver}'")
            changelog_path = os.path.join(repo_root, "CHANGELOG.md")
            date = None
            if os.path.isfile(changelog_path):
                section = manifest.find_changelog_section(manifest.read_text_utf8(changelog_path), tag_version)
                if section is None:
                    errors.append(f"CHANGELOG.md has no section for tag version '{tag_version}'")
                elif not section[1]:
                    errors.append(f"CHANGELOG.md section for tag version '{tag_version}' is empty")
                else:
                    date = section[0]
            tag_info = {
                "tag": raw_tag,
                "version": tag_version,
                "prerelease": prerelease,
                "date": date or "",
                "release_title": manifest.format_release_title(tag_version, date),
            }

    expected_ver = None
    if tag_info is not None:
        expected_ver = tag_info["version"]
    elif os.path.isfile(os.path.join(repo_root, "package.json")):
        try:
            expected_ver = manifest.read_json_file(os.path.join(repo_root, "package.json")).get("version")
        except Exception:
            expected_ver = None

    archives = []
    if args.zip_path:
        archives.append(args.zip_path)
        errors.extend(validate_zip(args.zip_path, expected_ver, repo_root))
    if args.up_path:
        archives.append(args.up_path)
        errors.extend(validate_unitypackage(args.up_path, expected_ver, repo_root))
    if args.checksums:
        errors.extend(validate_checksums(args.checksums, archives))

    if errors:
        for err in errors:
            print(f"error: {err}", file=sys.stderr)
        print(f"validation FAILED ({len(errors)} error(s))", file=sys.stderr)
        return 1

    if tag_info is not None:
        if args.github_output:
            with open(args.github_output, "a", encoding="utf-8", newline="\n") as handle:
                handle.write(f"tag={tag_info['tag']}\n")
                handle.write(f"version={tag_info['version']}\n")
                handle.write(f"prerelease={'true' if tag_info['prerelease'] else 'false'}\n")
                handle.write(f"date={tag_info['date']}\n")
                handle.write(f"release_title={tag_info['release_title']}\n")
        if args.json_out:
            out_dir = os.path.dirname(args.json_out)
            if out_dir:
                os.makedirs(out_dir, exist_ok=True)
            with open(args.json_out, "w", encoding="utf-8", newline="\n") as handle:
                json.dump(tag_info, handle, indent=2, ensure_ascii=False)
                handle.write("\n")

    msg = f"validation passed (version={expected_ver}"
    if archives:
        msg += f", archives={len(archives)}"
    if tag_info is not None:
        msg += f", tag={tag_info['tag']}, prerelease={tag_info['prerelease']}"
    msg += ")"
    print(msg)
    return 0


if __name__ == "__main__":
    sys.exit(main())
