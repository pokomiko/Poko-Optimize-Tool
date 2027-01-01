#!/usr/bin/env python3
"""
Adapted from AvatarTuner (Copyright (c) 2026 Awake Ngine XE, MIT License)
for Poko Optimized Tool.

Deterministically merges a validated release package entry into a VPM index.json
listing while preserving historical versions, checksums, unknown metadata,
unrelated packages, and minimal raw JSON diffs.

Usage:
    python3 Tools~/Build/update_vpm_listing.py --index index.json --zip dist/com.poko.optimized-tool-1.2.3.zip \\
        --download-url https://github.com/pokomiko/Poko-Optimize-Tool/releases/download/v1.2.3/com.poko.optimized-tool-1.2.3.zip
    python3 Tools~/Build/update_vpm_listing.py --index index.json --validate-only
"""

import argparse
import hashlib
import json
import os
import re
import sys
import tempfile
import urllib.parse
import zipfile

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

import package_manifest as manifest  # noqa: E402

SHA256_HEX_RE = re.compile(r"^[0-9a-f]{64}$")
REQUIRED_PACKAGE_FIELDS = (
    "name",
    "displayName",
    "version",
    "license",
    "author",
    "unity",
    "description",
    "vpmDependencies",
)
REQUIRED_LISTING_FIELDS = ("name", "id", "author", "url", "packages")
INHERITABLE_LINK_FIELDS = ("documentationUrl", "changelogUrl", "licensesUrl")
FORBIDDEN_URL_TOKENS = ("/api.github.com/", "/releases/draft", "/untagged-")


class ListingError(ValueError):
    """Raised when listing data, package metadata, or release URLs are invalid."""


class ConflictError(ListingError):
    """Raised when an existing listing version conflicts with the incoming entry."""


def compute_sha256(path):
    digest = hashlib.sha256()
    with open(path, "rb") as handle:
        for chunk in iter(lambda: handle.read(1 << 20), b""):
            digest.update(chunk)
    return digest.hexdigest()


def _semver_sort_key(version):
    """Returns a comparable tuple ordered ascending by SemVer 2.0.0 precedence."""
    if not manifest.is_valid_semver(version):
        raise ListingError(f"invalid SemVer version: {version!r}")
    core, sep, pre = version.partition("-")
    major, minor, patch = (int(p) for p in core.split("."))
    if not sep:
        return (major, minor, patch, 1, ())
    parts = []
    for ident in pre.split("."):
        if ident.isdigit():
            parts.append((0, int(ident), ""))
        else:
            parts.append((1, 0, ident))
    return (major, minor, patch, 0, tuple(parts))


def validate_download_url(download_url, package_id, version, repo_slug=None):
    if not isinstance(download_url, str) or not download_url.strip():
        raise ListingError("download URL must be a non-empty string")
    if any(ch.isspace() for ch in download_url):
        raise ListingError(f"download URL contains whitespace: {download_url!r}")
    parsed = urllib.parse.urlsplit(download_url)
    if parsed.scheme != "https":
        raise ListingError(f"download URL must use https: {download_url!r}")
    if not parsed.netloc:
        raise ListingError(f"download URL missing host: {download_url!r}")
    if parsed.query or parsed.fragment:
        raise ListingError(f"download URL must not contain query or fragment: {download_url!r}")
    lower_url = download_url.lower()
    for token in FORBIDDEN_URL_TOKENS:
        if token in lower_url:
            raise ListingError(f"download URL must not reference draft/API/untagged endpoint ({token}): {download_url!r}")
    expected_filename = f"{package_id}-{version}.zip"
    if not parsed.path.endswith("/" + expected_filename):
        raise ListingError(
            f"download URL path must end with '/{expected_filename}', got {download_url!r}"
        )
    if repo_slug:
        expected_url = f"https://github.com/{repo_slug}/releases/download/v{version}/{expected_filename}"
        if download_url != expected_url:
            raise ListingError(
                f"download URL mismatch: expected '{expected_url}', got '{download_url}'"
            )


def load_and_validate_zip_entry(
    zip_path,
    download_url,
    *,
    expected_package_id=manifest.PACKAGE_ID,
    expected_version=None,
    repo_slug=None,
    allow_prerelease=False,
):
    """Reads package.json from inside the final ZIP and builds the verified VPM version entry."""
    if not zip_path or not os.path.isfile(zip_path):
        raise ListingError(f"release ZIP not found: {zip_path}")
    if os.path.getsize(zip_path) == 0:
        raise ListingError(f"release ZIP is empty: {zip_path}")

    zip_sha256 = compute_sha256(zip_path)

    try:
        with zipfile.ZipFile(zip_path, "r") as zf:
            names = zf.namelist()
            if "package.json" not in names:
                raise ListingError(f"release ZIP missing root 'package.json': {zip_path}")
            raw_pkg = zf.read("package.json")
    except zipfile.BadZipFile as exc:
        raise ListingError(f"release ZIP is corrupted: {exc}") from exc

    try:
        pkg = json.loads(raw_pkg.decode("utf-8-sig"))
    except Exception as exc:
        raise ListingError(f"ZIP package.json is invalid JSON: {exc}") from exc

    if not isinstance(pkg, dict):
        raise ListingError("ZIP package.json root must be a JSON object")

    for field in REQUIRED_PACKAGE_FIELDS:
        val = pkg.get(field)
        if val is None or val == "" or (isinstance(val, dict) and not val):
            raise ListingError(f"ZIP package.json missing required field '{field}'")

    pkg_id = pkg["name"]
    if expected_package_id and pkg_id != expected_package_id:
        raise ListingError(f"package identifier mismatch: expected '{expected_package_id}', got {pkg_id!r}")

    version = pkg["version"]
    if not manifest.is_valid_semver(version):
        raise ListingError(f"ZIP package.json version is not valid SemVer: {version!r}")
    if expected_version is not None and version != expected_version:
        raise ListingError(f"version mismatch: expected '{expected_version}', ZIP package.json has '{version}'")
    if manifest.is_prerelease(version) and not allow_prerelease:
        raise ListingError(
            f"refusing to add prerelease version '{version}' to stable VPM listing "
            f"(pass --allow-prerelease only for non-production tests)"
        )
    if not isinstance(pkg.get("vpmDependencies"), dict):
        raise ListingError("ZIP package.json vpmDependencies must be a JSON object")

    validate_download_url(download_url, pkg_id, version, repo_slug=repo_slug)

    entry = {}
    for key, value in pkg.items():
        if key in ("url", "zipSHA256"):
            continue
        entry[key] = value
    entry["url"] = download_url
    entry["zipSHA256"] = zip_sha256
    return pkg_id, version, zip_sha256, entry


def validate_vpm_listing(
    data,
    *,
    expected_package_id=None,
    expected_version=None,
    expected_sha256=None,
    expected_url=None,
    required_historical_versions=None,
    allow_prerelease=False,
):
    """Validates an entire VPM index.json structure and returns a list of errors (empty if valid)."""
    errors = []
    if not isinstance(data, dict):
        return ["VPM listing root must be a JSON object"]

    for field in REQUIRED_LISTING_FIELDS:
        if field not in data or not data[field]:
            errors.append(f"VPM listing missing required top-level field '{field}'")

    listing_url = data.get("url")
    if isinstance(listing_url, str) and listing_url:
        parsed_listing = urllib.parse.urlsplit(listing_url)
        if parsed_listing.scheme != "https" or not parsed_listing.netloc:
            errors.append(f"VPM listing top-level url must be https: {listing_url!r}")

    packages = data.get("packages")
    if not isinstance(packages, dict) or not packages:
        errors.append("VPM listing 'packages' must be a non-empty object")
        return errors

    for pkg_id, pkg_node in packages.items():
        if not isinstance(pkg_node, dict):
            errors.append(f"package '{pkg_id}' entry must be an object")
            continue
        versions = pkg_node.get("versions")
        if not isinstance(versions, dict):
            errors.append(f"package '{pkg_id}' missing 'versions' object")
            continue
        for ver_key, entry in versions.items():
            prefix = f"{pkg_id}@{ver_key}"
            if not manifest.is_valid_semver(ver_key):
                errors.append(f"{prefix}: invalid SemVer version key")
            if not isinstance(entry, dict):
                errors.append(f"{prefix}: version entry must be an object")
                continue
            for field in REQUIRED_PACKAGE_FIELDS:
                val = entry.get(field)
                if val is None or val == "" or (isinstance(val, dict) and not val):
                    errors.append(f"{prefix}: missing required field '{field}'")
            if entry.get("name") != pkg_id:
                errors.append(f"{prefix}: entry name {entry.get('name')!r} does not match package key '{pkg_id}'")
            if entry.get("version") != ver_key:
                errors.append(f"{prefix}: entry version {entry.get('version')!r} does not match version key '{ver_key}'")
            sha = entry.get("zipSHA256")
            if not isinstance(sha, str) or not SHA256_HEX_RE.fullmatch(sha):
                errors.append(f"{prefix}: invalid zipSHA256 {sha!r} (expected 64 lowercase hex characters)")
            url = entry.get("url")
            try:
                validate_download_url(url, pkg_id, ver_key)
            except ListingError as exc:
                errors.append(f"{prefix}: {exc}")

    if expected_package_id:
        if expected_package_id not in packages or not isinstance(packages.get(expected_package_id), dict):
            errors.append(f"listing missing expected package '{expected_package_id}'")
            return errors
        versions = packages[expected_package_id].get("versions", {})
        if not isinstance(versions, dict):
            return errors

        if expected_version is not None:
            if manifest.is_prerelease(expected_version) and not allow_prerelease:
                errors.append(f"unexpected prerelease version '{expected_version}' in stable listing")
            if expected_version not in versions:
                errors.append(f"listing missing expected version '{expected_version}' for '{expected_package_id}'")
            else:
                target = versions[expected_version]
                if expected_sha256 and target.get("zipSHA256") != expected_sha256:
                    errors.append(
                        f"{expected_package_id}@{expected_version}: zipSHA256 mismatch "
                        f"(expected '{expected_sha256}', got {target.get('zipSHA256')!r})"
                    )
                if expected_url and target.get("url") != expected_url:
                    errors.append(
                        f"{expected_package_id}@{expected_version}: url mismatch "
                        f"(expected '{expected_url}', got {target.get('url')!r})"
                    )

        if isinstance(required_historical_versions, dict):
            for hist_ver, hist_sha in required_historical_versions.items():
                if hist_ver not in versions:
                    errors.append(f"historical version '{hist_ver}' missing from '{expected_package_id}'")
                elif hist_sha and versions[hist_ver].get("zipSHA256") != hist_sha:
                    errors.append(
                        f"historical version '{hist_ver}' zipSHA256 changed "
                        f"(expected '{hist_sha}', got {versions[hist_ver].get('zipSHA256')!r})"
                    )
        elif required_historical_versions:
            for hist_ver in required_historical_versions:
                if hist_ver not in versions:
                    errors.append(f"historical version '{hist_ver}' missing from '{expected_package_id}'")

    return errors


def _format_inline_or_nested(value, indent_str):
    if isinstance(value, dict):
        if value and all(not isinstance(v, (dict, list)) for v in value.values()):
            compact = "{ " + ", ".join(
                f"{json.dumps(k, ensure_ascii=False)}: {json.dumps(v, ensure_ascii=False)}"
                for k, v in value.items()
            ) + " }"
            if len(compact) <= 100:
                return compact
        return json.dumps(value, indent=2, ensure_ascii=False).replace("\n", "\n" + indent_str)
    if isinstance(value, list):
        if all(not isinstance(v, (dict, list)) for v in value):
            compact = json.dumps(value, ensure_ascii=False)
            if len(compact) <= 100:
                return compact
        return json.dumps(value, indent=2, ensure_ascii=False).replace("\n", "\n" + indent_str)
    return json.dumps(value, ensure_ascii=False)


def _format_version_member(version_key, entry, key_indent, prop_indent):
    lines = [f"{key_indent}{json.dumps(version_key, ensure_ascii=False)}: {{"]
    items = list(entry.items())
    for idx, (key, value) in enumerate(items):
        comma = "," if idx + 1 < len(items) else ""
        rendered = _format_inline_or_nested(value, prop_indent)
        lines.append(f"{prop_indent}{json.dumps(key, ensure_ascii=False)}: {rendered}{comma}")
    lines.append(f"{key_indent}}}")
    return "\n".join(lines)


def _skip_ws(text, i):
    n = len(text)
    while i < n and text[i] in " \t\r\n":
        i += 1
    return i


def _scan_string(text, i):
    """Given text[i] == '"', returns (decoded_string, index_after_closing_quote)."""
    n = len(text)
    j = i + 1
    while j < n:
        ch = text[j]
        if ch == "\\":
            j += 2
            continue
        if ch == '"':
            return json.loads(text[i:j + 1]), j + 1
        j += 1
    raise ListingError("unterminated JSON string")


def _scan_value_end(text, i):
    """Returns the index immediately after the JSON value starting at i."""
    i = _skip_ws(text, i)
    n = len(text)
    if i >= n:
        raise ListingError("unexpected end of JSON")
    ch = text[i]
    if ch == '"':
        _, end = _scan_string(text, i)
        return end
    if ch in "{[":
        stack = [ch]
        j = i + 1
        while j < n and stack:
            c = text[j]
            if c == '"':
                _, j = _scan_string(text, j)
                continue
            if c in "{[":
                stack.append(c)
            elif c == "}":
                if stack[-1] != "{":
                    raise ListingError("mismatched JSON brace")
                stack.pop()
            elif c == "]":
                if stack[-1] != "[":
                    raise ListingError("mismatched JSON bracket")
                stack.pop()
            j += 1
        if stack:
            raise ListingError("unterminated JSON container")
        return j
    j = i
    while j < n and text[j] not in ",}] \t\r\n":
        j += 1
    return j


def _parse_object_members(text, obj_start):
    """Parses direct members of the JSON object at obj_start -> (members, obj_end)."""
    if text[obj_start] != "{":
        raise ListingError("expected JSON object")
    i = _skip_ws(text, obj_start + 1)
    members = []
    n = len(text)
    if i < n and text[i] == "}":
        return members, i + 1
    while i < n:
        i = _skip_ws(text, i)
        if i >= n or text[i] != '"':
            raise ListingError("expected JSON object key")
        key_start = i
        key, after_key = _scan_string(text, i)
        colon = _skip_ws(text, after_key)
        if colon >= n or text[colon] != ":":
            raise ListingError("expected ':' after JSON object key")
        val_start = _skip_ws(text, colon + 1)
        val_end = _scan_value_end(text, val_start)
        members.append({
            "key": key,
            "key_start": key_start,
            "val_start": val_start,
            "val_end": val_end,
        })
        after = _skip_ws(text, val_end)
        if after < n and text[after] == ",":
            i = after + 1
            continue
        if after < n and text[after] == "}":
            return members, after + 1
        raise ListingError("expected ',' or '}' in JSON object")
    raise ListingError("unterminated JSON object")


def _line_indent(text, idx):
    line_start = text.rfind("\n", 0, idx) + 1
    prefix = text[line_start:idx]
    if all(ch in " \t" for ch in prefix):
        return prefix
    return None


def _surgical_insert_version(raw_text, package_id, new_version, new_entry, insert_before_key):
    """Splices only new_version into raw index.json for minimal git diffs. Returns None on fallback."""
    newline = "\r\n" if "\r\n" in raw_text else "\n"
    normalized = raw_text.replace("\r\n", "\n")

    root_start = _skip_ws(normalized, 0)
    if root_start >= len(normalized) or normalized[root_start] != "{":
        return None
    root_members, _ = _parse_object_members(normalized, root_start)
    packages_member = next((m for m in root_members if m["key"] == "packages"), None)
    if packages_member is None:
        return None
    pkg_members, _ = _parse_object_members(normalized, packages_member["val_start"])
    target_pkg = next((m for m in pkg_members if m["key"] == package_id), None)
    if target_pkg is None:
        return None
    node_members, _ = _parse_object_members(normalized, target_pkg["val_start"])
    versions_member = next((m for m in node_members if m["key"] == "versions"), None)
    if versions_member is None:
        return None
    ver_obj_start = versions_member["val_start"]
    ver_members, ver_obj_end = _parse_object_members(normalized, ver_obj_start)

    if not ver_members:
        parent_indent = _line_indent(normalized, versions_member["key_start"])
        if parent_indent is None:
            return None
        key_indent = parent_indent + "  "
        prop_indent = key_indent + "  "
        member_text = _format_version_member(new_version, new_entry, key_indent, prop_indent)
        updated = (
            normalized[:ver_obj_start]
            + "{\n"
            + member_text
            + "\n"
            + parent_indent
            + "}"
            + normalized[ver_obj_end:]
        )
        return updated.replace("\n", newline)

    sample = ver_members[0]
    key_indent = _line_indent(normalized, sample["key_start"])
    if key_indent is None:
        return None
    prop_indent = key_indent + "  "
    if normalized[sample["val_start"]] == "{":
        sample_props, _ = _parse_object_members(normalized, sample["val_start"])
        if sample_props:
            detected = _line_indent(normalized, sample_props[0]["key_start"])
            if detected is not None:
                prop_indent = detected

    member_text = _format_version_member(new_version, new_entry, key_indent, prop_indent)

    if insert_before_key is not None:
        target = next((m for m in ver_members if m["key"] == insert_before_key), None)
        if target is None:
            return None
        line_start = normalized.rfind("\n", 0, target["key_start"]) + 1
        if not all(ch in " \t" for ch in normalized[line_start:target["key_start"]]):
            return None
        updated = normalized[:line_start] + member_text + ",\n" + normalized[line_start:]
        return updated.replace("\n", newline)

    last = ver_members[-1]
    updated = (
        normalized[:last["val_end"]]
        + ",\n"
        + member_text
        + normalized[last["val_end"]:]
    )
    return updated.replace("\n", newline)


def _diff_entries(existing, incoming):
    keys = sorted(set(existing.keys()) | set(incoming.keys()))
    diffs = []
    for key in keys:
        if key not in existing:
            diffs.append(f"added '{key}'")
        elif key not in incoming:
            diffs.append(f"removed '{key}'")
        elif existing[key] != incoming[key]:
            diffs.append(f"'{key}': existing={existing[key]!r} vs incoming={incoming[key]!r}")
    return diffs


def merge_listing_text(
    raw_text,
    package_id,
    version,
    new_entry,
    *,
    allow_prerelease=False,
):
    """Returns (new_text, result_dict) without modifying disk."""
    try:
        data = json.loads(raw_text.lstrip("\ufeff"))
    except Exception as exc:
        raise ListingError(f"existing index.json is invalid JSON: {exc}") from exc

    pre_errors = validate_vpm_listing(data)
    if pre_errors:
        raise ListingError("existing index.json failed validation: " + "; ".join(pre_errors))

    packages = data["packages"]
    if package_id not in packages:
        raise ListingError(
            f"existing index.json does not contain package '{package_id}' "
            f"(available: {', '.join(sorted(packages.keys()))})"
        )

    existing_versions = packages[package_id]["versions"]
    historical_map = {ver: node.get("zipSHA256") for ver, node in existing_versions.items()}
    versions_before = len(existing_versions)

    # Preserve documentation/changelog/license link fields from the newest existing entry
    # when package.json omits them (matching existing VPM listing metadata conventions).
    effective_entry = dict(new_entry)
    if existing_versions:
        newest_ver = max(existing_versions.keys(), key=_semver_sort_key)
        template_entry = existing_versions[newest_ver]
        missing_links = [
            (k, template_entry[k])
            for k in INHERITABLE_LINK_FIELDS
            if k not in effective_entry and isinstance(template_entry.get(k), str) and template_entry[k]
        ]
        if missing_links:
            rebuilt = {}
            inserted_links = False
            for key, value in effective_entry.items():
                if not inserted_links and key in ("url", "zipSHA256"):
                    for lk, lv in missing_links:
                        rebuilt[lk] = lv
                    inserted_links = True
                rebuilt[key] = value
            if not inserted_links:
                for lk, lv in missing_links:
                    rebuilt[lk] = lv
            effective_entry = rebuilt
    new_entry = effective_entry

    if version in existing_versions:
        diffs = _diff_entries(existing_versions[version], new_entry)
        if not diffs:
            post_errors = validate_vpm_listing(
                data,
                expected_package_id=package_id,
                expected_version=version,
                expected_sha256=new_entry["zipSHA256"],
                expected_url=new_entry["url"],
                required_historical_versions=historical_map,
                allow_prerelease=allow_prerelease,
            )
            if post_errors:
                raise ListingError("existing matching entry failed validation: " + "; ".join(post_errors))
            return raw_text, {
                "status": "unchanged",
                "package_id": package_id,
                "version": version,
                "zip_sha256": new_entry["zipSHA256"],
                "download_url": new_entry["url"],
                "listing_url": data["url"],
                "versions_before": versions_before,
                "versions_after": versions_before,
                "historical_versions": historical_map,
            }
        raise ConflictError(
            f"version '{version}' already exists in index.json for '{package_id}' with conflicting data: "
            + "; ".join(diffs)
        )

    new_key = _semver_sort_key(version)
    insert_before_key = None
    ordered_versions = {}
    inserted = False
    for existing_ver, existing_val in existing_versions.items():
        if not inserted and new_key > _semver_sort_key(existing_ver):
            ordered_versions[version] = new_entry
            insert_before_key = existing_ver
            inserted = True
        ordered_versions[existing_ver] = existing_val
    if not inserted:
        ordered_versions[version] = new_entry

    expected_data = json.loads(json.dumps(data))
    expected_data["packages"][package_id]["versions"] = ordered_versions

    spliced = None
    try:
        spliced = _surgical_insert_version(raw_text.lstrip("\ufeff"), package_id, version, new_entry, insert_before_key)
    except ListingError:
        spliced = None

    if spliced is not None:
        try:
            if json.loads(spliced) == expected_data:
                new_text = spliced
            else:
                new_text = None
        except Exception:
            new_text = None
    else:
        new_text = None

    if new_text is None:
        newline = "\r\n" if "\r\n" in raw_text else "\n"
        new_text = (json.dumps(expected_data, indent=2, ensure_ascii=False) + "\n").replace("\n", newline)

    final_data = json.loads(new_text)
    post_errors = validate_vpm_listing(
        final_data,
        expected_package_id=package_id,
        expected_version=version,
        expected_sha256=new_entry["zipSHA256"],
        expected_url=new_entry["url"],
        required_historical_versions=historical_map,
        allow_prerelease=allow_prerelease,
    )
    if post_errors:
        raise ListingError("updated index.json failed validation: " + "; ".join(post_errors))

    return new_text, {
        "status": "updated",
        "package_id": package_id,
        "version": version,
        "zip_sha256": new_entry["zipSHA256"],
        "download_url": new_entry["url"],
        "listing_url": final_data["url"],
        "versions_before": versions_before,
        "versions_after": len(final_data["packages"][package_id]["versions"]),
        "historical_versions": historical_map,
    }


def _atomic_write_text(path, text):
    parent = os.path.dirname(os.path.abspath(path))
    os.makedirs(parent, exist_ok=True)
    fd, tmp_path = tempfile.mkstemp(prefix=".index-", suffix=".tmp", dir=parent)
    try:
        with os.fdopen(fd, "w", encoding="utf-8", newline="") as handle:
            handle.write(text)
        os.replace(tmp_path, path)
    except Exception:
        if os.path.exists(tmp_path):
            os.unlink(tmp_path)
        raise


def update_listing_file(
    index_path,
    zip_path,
    download_url,
    *,
    expected_package_id=manifest.PACKAGE_ID,
    expected_version=None,
    repo_slug=None,
    allow_prerelease=False,
    dry_run=False,
):
    if not os.path.isfile(index_path):
        raise ListingError(f"index.json not found: {index_path}")
    pkg_id, version, _sha, entry = load_and_validate_zip_entry(
        zip_path,
        download_url,
        expected_package_id=expected_package_id,
        expected_version=expected_version,
        repo_slug=repo_slug,
        allow_prerelease=allow_prerelease,
    )
    with open(index_path, "r", encoding="utf-8", newline="") as handle:
        raw_text = handle.read()
    new_text, result = merge_listing_text(
        raw_text,
        pkg_id,
        version,
        entry,
        allow_prerelease=allow_prerelease,
    )
    if result["status"] == "updated" and not dry_run:
        _atomic_write_text(index_path, new_text)
    return result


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
    parser = argparse.ArgumentParser(description="Validate or update a VPM index.json listing from a release ZIP")
    parser.add_argument("--index", required=True, help="Path to VPM index.json")
    parser.add_argument("--zip", dest="zip_path", default=None, help="Path to validated final release VPM ZIP")
    parser.add_argument("--download-url", default=None, help="Public HTTPS release asset download URL")
    parser.add_argument("--expected-package-id", default=manifest.PACKAGE_ID)
    parser.add_argument("--expected-version", default=None)
    parser.add_argument("--repo-slug", default=None, help="Optional owner/repo to enforce exact GitHub release URL")
    parser.add_argument("--allow-prerelease", action="store_true", help="Allow prerelease versions (tests only)")
    parser.add_argument("--validate-only", action="store_true", help="Validate existing index.json without updating")
    parser.add_argument("--dry-run", action="store_true", help="Compute and validate update without writing index.json")
    parser.add_argument("--summary-out", default=None, help="Write JSON result summary to this path")
    args = parser.parse_args()

    try:
        if args.validate_only:
            if not os.path.isfile(args.index):
                raise ListingError(f"index.json not found: {args.index}")
            with open(args.index, "r", encoding="utf-8-sig") as handle:
                data = json.load(handle)
            errors = validate_vpm_listing(
                data,
                expected_package_id=args.expected_package_id,
                expected_version=args.expected_version,
                allow_prerelease=args.allow_prerelease,
            )
            if errors:
                for err in errors:
                    print(f"error: {err}", file=sys.stderr)
                return 1
            versions = data["packages"][args.expected_package_id]["versions"]
            result = {
                "status": "valid",
                "package_id": args.expected_package_id,
                "listing_url": data["url"],
                "version_count": len(versions),
            }
            _write_summary(args.summary_out, result)
            print(f"VPM listing valid ({args.expected_package_id}, {len(versions)} version(s))")
            return 0

        if not args.zip_path or not args.download_url:
            raise ListingError("--zip and --download-url are required unless --validate-only is specified")

        result = update_listing_file(
            args.index,
            args.zip_path,
            args.download_url,
            expected_package_id=args.expected_package_id,
            expected_version=args.expected_version,
            repo_slug=args.repo_slug,
            allow_prerelease=args.allow_prerelease,
            dry_run=args.dry_run,
        )
        _write_summary(args.summary_out, result)
        print(
            f"VPM listing {result['status']}: {result['package_id']} {result['version']} "
            f"(versions {result['versions_before']} -> {result['versions_after']})"
        )
        return 0
    except ConflictError as exc:
        print(f"conflict: {exc}", file=sys.stderr)
        return 2
    except (ListingError, json.JSONDecodeError) as exc:
        print(f"error: {exc}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
