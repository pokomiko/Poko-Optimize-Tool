#!/usr/bin/env python3
"""
Adapted from AvatarTuner (Copyright (c) 2026 Awake Ngine XE, MIT License)
for Poko Optimized Tool.

Builds reproducible distribution archives matching upstream conventions without Unity:
  - com.poko.optimized-tool-<version>.zip (+ .sha256)
  - Poko.Optimized.Tool.v<version>.unitypackage (+ .sha256)
  - SHA256SUMS.txt

The VPM ZIP preserves package.json verbatim at the archive root (no URL injection),
matching the upstream release archives. The .unitypackage installs under
Assets/pokomiko/Poko Optimized Tool with the upstream root folder GUID.

Usage:
    python3 Tools~/Build/build_packages.py [--repo .] [--out-dir dist] [--version 1.2.2]
"""

import argparse
import gzip
import hashlib
import io
import os
import subprocess
import sys
import tarfile
import time
import zipfile

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
VALIDATION_DIR = os.path.join(os.path.dirname(SCRIPT_DIR), "Validation")
for _p in (SCRIPT_DIR, VALIDATION_DIR):
    if _p not in sys.path:
        sys.path.insert(0, _p)

import package_manifest as manifest  # noqa: E402
import validate_package  # noqa: E402


def resolve_zip_timestamp(repo_root):
    env_epoch = os.environ.get("SOURCE_DATE_EPOCH")
    if env_epoch is not None and env_epoch != "":
        epoch = int(env_epoch)
    else:
        try:
            out = subprocess.check_output(
                ["git", "show", "-s", "--format=%ct", "HEAD"],
                cwd=repo_root,
                stderr=subprocess.DEVNULL,
            ).decode("utf-8").strip()
            epoch = int(out)
        except Exception:
            epoch = int(os.path.getmtime(os.path.join(repo_root, "package.json")))
    entry_time = time.gmtime(epoch)[:6]
    if not 1980 <= entry_time[0] <= 2107:
        raise ValueError(f"ZIP timestamp year {entry_time[0]} is outside 1980..2107")
    return entry_time


def collect_shippable_entries(repo_root):
    """Returns sorted (dirs_list, files_list) of relative POSIX paths excluding .meta."""
    dirs = set()
    files = []

    for root_dir in manifest.INCLUDE_DIRS:
        abs_root = os.path.join(repo_root, root_dir)
        if not os.path.isdir(abs_root):
            raise FileNotFoundError(f"missing package directory: {root_dir}")
        dirs.add(root_dir)
        for dirpath, dirnames, filenames in os.walk(abs_root):
            dirnames.sort()
            filenames.sort()
            rel_dir = manifest.posix(os.path.relpath(dirpath, repo_root))
            if rel_dir != ".":
                dirs.add(rel_dir)
            for filename in filenames:
                if filename.endswith(".meta"):
                    continue
                rel_file = manifest.posix(os.path.relpath(os.path.join(dirpath, filename), repo_root))
                files.append(rel_file)

    for filename in manifest.INCLUDE_FILES:
        abs_file = os.path.join(repo_root, filename)
        if not os.path.isfile(abs_file):
            raise FileNotFoundError(f"missing required root file: {filename}")
        files.append(filename)

    return sorted(dirs), sorted(files)


def sha256_file(path):
    digest = hashlib.sha256()
    with open(path, "rb") as handle:
        for chunk in iter(lambda: handle.read(1 << 20), b""):
            digest.update(chunk)
    return digest.hexdigest()


def write_sha256_sidecar(archive_path):
    digest = sha256_file(archive_path)
    sidecar = archive_path + ".sha256"
    with open(sidecar, "w", encoding="utf-8", newline="\n") as handle:
        handle.write(f"{digest}  {os.path.basename(archive_path)}\n")
    return digest


def build_vpm_zip(repo_root, out_path, dirs, files, entry_time):
    dir_set = set(dirs)
    file_set = set(files)
    items = []
    for d in dirs:
        items.append((d + "/", "dir", d))
        items.append((d + ".meta", "meta", d + ".meta"))
    for f in files:
        items.append((f, "file", f))
        items.append((f + ".meta", "meta", f + ".meta"))
    items.sort(key=lambda item: item[0])

    with zipfile.ZipFile(out_path, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=9) as zf:
        for arc_name, kind, rel in items:
            if kind == "dir":
                info = zipfile.ZipInfo(arc_name, entry_time)
                info.external_attr = 0o40755 << 16
                zf.writestr(info, b"")
                continue
            src = os.path.join(repo_root, rel)
            with open(src, "rb") as handle:
                data = handle.read()
            info = zipfile.ZipInfo(arc_name, entry_time)
            info.external_attr = 0o100644 << 16
            zf.writestr(info, data, compress_type=zipfile.ZIP_DEFLATED)

    return len(dir_set), len(file_set)


def build_unitypackage(repo_root, out_path, dirs, files):
    root_meta_bytes = manifest.FOLDER_META_TEMPLATE.format(
        guid=manifest.UNITYPACKAGE_ROOT_GUID
    ).encode("utf-8")

    # Sort GUID entries deterministically by logical package path.
    entries = []
    entries.append((manifest.UNITYPACKAGE_INSTALL_ROOT, manifest.UNITYPACKAGE_ROOT_GUID, None, root_meta_bytes))
    for d in dirs:
        meta_path = os.path.join(repo_root, d + ".meta")
        guid = manifest.read_guid(meta_path)
        with open(meta_path, "rb") as handle:
            meta_bytes = handle.read()
        entries.append((f"{manifest.UNITYPACKAGE_INSTALL_ROOT}/{d}", guid, None, meta_bytes))
    for f in files:
        abs_file = os.path.join(repo_root, f)
        meta_path = abs_file + ".meta"
        guid = manifest.read_guid(meta_path)
        with open(meta_path, "rb") as handle:
            meta_bytes = handle.read()
        entries.append((f"{manifest.UNITYPACKAGE_INSTALL_ROOT}/{f}", guid, abs_file, meta_bytes))

    entries.sort(key=lambda item: item[0])

    raw_tar = io.BytesIO()
    with tarfile.open(fileobj=raw_tar, mode="w", format=tarfile.USTAR_FORMAT) as tar:
        def add_bytes(name, data):
            info = tarfile.TarInfo(name)
            info.size = len(data)
            info.mode = 0o644
            info.mtime = 0
            info.uid = 0
            info.gid = 0
            info.uname = ""
            info.gname = ""
            tar.addfile(info, io.BytesIO(data))

        def add_dir(name):
            info = tarfile.TarInfo(name)
            info.type = tarfile.DIRTYPE
            info.mode = 0o755
            info.mtime = 0
            info.uid = 0
            info.gid = 0
            info.uname = ""
            info.gname = ""
            tar.addfile(info)

        # Sort tar directory records by GUID for fully deterministic output.
        for pathname, guid, abs_file, meta_bytes in sorted(entries, key=lambda e: e[1]):
            add_dir(guid)
            if abs_file is not None:
                with open(abs_file, "rb") as handle:
                    add_bytes(f"{guid}/asset", handle.read())
            add_bytes(f"{guid}/asset.meta", meta_bytes)
            add_bytes(f"{guid}/pathname", pathname.encode("utf-8"))

    with open(out_path, "wb") as handle:
        with gzip.GzipFile(filename="", mode="wb", fileobj=handle, mtime=0, compresslevel=9) as gz:
            gz.write(raw_tar.getvalue())


def main():
    parser = argparse.ArgumentParser(description="Build VPM ZIP and .unitypackage archives without Unity")
    parser.add_argument("--repo", default=None, help="Repository root (defaults to parent of Tools~)")
    parser.add_argument("--out-dir", default=None, help="Output directory (defaults to <repo>/dist)")
    parser.add_argument("--version", default=None, help="Expected version (validated against package.json)")
    args = parser.parse_args()

    repo_root = os.path.abspath(args.repo or manifest.repo_root_from(__file__))
    out_dir = os.path.abspath(args.out_dir or os.path.join(repo_root, "dist"))

    repo_errors = validate_package.validate_repo(repo_root)
    if repo_errors:
        for err in repo_errors:
            print(f"error: {err}", file=sys.stderr)
        return 1

    pkg = manifest.read_json_file(os.path.join(repo_root, "package.json"))
    version = pkg["version"]
    if args.version and args.version != version:
        print(
            f"error: requested version '{args.version}' does not match package.json version '{version}'",
            file=sys.stderr,
        )
        return 1

    entry_time = resolve_zip_timestamp(repo_root)
    dirs, files = collect_shippable_entries(repo_root)
    os.makedirs(out_dir, exist_ok=True)

    zip_path = os.path.join(out_dir, manifest.vpm_zip_name(version))
    up_path = os.path.join(out_dir, manifest.unitypackage_name(version))

    dir_count, file_count = build_vpm_zip(repo_root, zip_path, dirs, files, entry_time)
    build_unitypackage(repo_root, up_path, dirs, files)

    zip_sha = write_sha256_sidecar(zip_path)
    up_sha = write_sha256_sidecar(up_path)

    sums_path = os.path.join(out_dir, "SHA256SUMS.txt")
    with open(sums_path, "w", encoding="utf-8", newline="\n") as handle:
        handle.write(f"{zip_sha}  {os.path.basename(zip_path)}\n")
        handle.write(f"{up_sha}  {os.path.basename(up_path)}\n")

    archive_errors = []
    archive_errors.extend(validate_package.validate_zip(zip_path, version, repo_root))
    archive_errors.extend(validate_package.validate_unitypackage(up_path, version, repo_root))
    archive_errors.extend(validate_package.validate_checksums(sums_path, [zip_path, up_path]))
    if archive_errors:
        for err in archive_errors:
            print(f"error: {err}", file=sys.stderr)
        return 1

    print(f"built {zip_path} ({os.path.getsize(zip_path)} bytes, {file_count} files, {dir_count} dirs)")
    print(f"  sha256: {zip_sha}")
    print(f"built {up_path} ({os.path.getsize(up_path)} bytes)")
    print(f"  sha256: {up_sha}")
    print(f"wrote {sums_path}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
