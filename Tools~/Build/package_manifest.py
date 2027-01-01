"""Shared package contract and helpers for Poko Optimized Tool build and validation tooling."""

import json
import os
import re

PACKAGE_ID = "com.poko.optimized-tool"
DISPLAY_NAME = "Poko Optimized Tool"
UNITYPACKAGE_INSTALL_ROOT = "Assets/pokomiko/Poko Optimized Tool"
UNITYPACKAGE_ROOT_GUID = "a4e12b31d2352ab459a8f72cc6ab633c"
UNITYPACKAGE_PREFIX = "Poko.Optimized.Tool.v"

INCLUDE_DIRS = ("Editor", "Runtime")
INCLUDE_FILES = (
    "package.json",
    "LICENSE.txt",
    "THIRD-PARTY-NOTICES.txt",
    "README.md",
    "CHANGELOG.md",
    "Icon.png",
)

REQUIRED_FILES = (
    "package.json",
    "LICENSE.txt",
    "THIRD-PARTY-NOTICES.txt",
    "README.md",
    "CHANGELOG.md",
    "Icon.png",
    "Runtime/PokoOptimizedTool.Runtime.asmdef",
    "Runtime/PokoSettings.cs",
    "Runtime/PokoOptimizedAvatar.cs",
    "Runtime/PokoOptimizedOutfit.cs",
    "Editor/PokoOptimizedTool.Editor.asmdef",
    "Editor/Ndmf/PokoOptimizedTool.Ndmf.asmdef",
    "Editor/Ndmf/PokoNdmfPlugin.cs",
    "Editor/Core/PokoInfo.cs",
    "Editor/Textures/PokoTexture.shader",
    "Editor/UI/Fonts/OFL-Jua.txt",
    "Editor/UI/Fonts/OFL-MPLUSRounded1c.txt",
    "Editor/UI/Fonts/OFL-Mitr.txt",
    "Editor/UI/Fonts/OFL-ZCOOLKuaiLe.txt",
)

FORBIDDEN_SEGMENTS = frozenset({
    ".git",
    ".github",
    ".local-pr-prep",
    "Tests~",
    "Tools~",
    "docs~",
    "dist",
    "test-results",
    "Generated",
    "bin",
    "obj",
    "__pycache__",
})

FORBIDDEN_FILENAMES = frozenset({
    ".gitignore",
    ".gitattributes",
    ".env",
})

FORBIDDEN_SUFFIXES = (
    ".unitypackage",
    ".zip",
    ".sha256",
    ".csproj",
    ".sln",
    ".pem",
    ".key",
    ".tmp",
    ".bak",
    ".pyc",
)

# Strict SemVer 2.0.0 subset (no leading zeroes in numeric identifiers, optional prerelease).
SEMVER_RE = re.compile(
    r"^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)"
    r"(?:-((?:0|[1-9][0-9]*|[0-9]*[A-Za-z-][0-9A-Za-z-]*)"
    r"(?:\.(?:0|[1-9][0-9]*|[0-9]*[A-Za-z-][0-9A-Za-z-]*))*))?$"
)

GUID_RE = re.compile(r"^guid:\s*([0-9a-f]{32})\s*$", re.MULTILINE)
POKO_INFO_VERSION_RE = re.compile(
    r'\bpublic\s+const\s+string\s+Version\s*=\s*"([^"]+)"\s*;'
)
CHANGELOG_HEADING_TEMPLATE = (
    r"^##\s+v?{version}(?:\s*-\s*(\d{{4}}-\d{{2}}-\d{{2}}))?[ \t]*$"
)

FOLDER_META_TEMPLATE = (
    "fileFormatVersion: 2\n"
    "guid: {guid}\n"
    "folderAsset: yes\n"
    "DefaultImporter:\n"
    "  externalObjects: {{}}\n"
    "  userData: \n"
    "  assetBundleName: \n"
    "  assetBundleVariant: \n"
)


def posix(path):
    return path.replace("\\", "/")


def repo_root_from(script_file):
    return os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(script_file))))


def read_text_utf8(path):
    with open(path, "r", encoding="utf-8-sig") as handle:
        return handle.read()


def read_json_file(path):
    return json.loads(read_text_utf8(path))


def is_valid_semver(version):
    return bool(version) and SEMVER_RE.fullmatch(version) is not None


def is_prerelease(version):
    return "-" in version


def parse_tag(tag):
    """Validates a v<semver> tag and returns (version, prerelease_bool) or raises ValueError."""
    if not tag or not tag.startswith("v"):
        raise ValueError(f"tag '{tag}' must start with 'v' followed by a valid SemVer version (e.g. v1.2.2)")
    version = tag[1:]
    if not is_valid_semver(version):
        raise ValueError(f"tag '{tag}' is not a valid SemVer tag (expected vMAJOR.MINOR.PATCH[-prerelease])")
    return version, is_prerelease(version)


def read_guid(meta_path):
    text = read_text_utf8(meta_path).replace("\r\n", "\n").replace("\r", "\n")
    match = GUID_RE.search(text)
    return match.group(1) if match else None


def read_poko_info_version(repo_root):
    info_path = os.path.join(repo_root, "Editor", "Core", "PokoInfo.cs")
    text = read_text_utf8(info_path)
    match = POKO_INFO_VERSION_RE.search(text)
    return match.group(1) if match else None


def find_changelog_section(changelog_text, version):
    """Returns (date_or_none, body_text) for the given version, or None if missing."""
    normalized = changelog_text.replace("\r\n", "\n").replace("\r", "\n")
    heading_re = re.compile(
        CHANGELOG_HEADING_TEMPLATE.format(version=re.escape(version)),
        re.MULTILINE,
    )
    match = heading_re.search(normalized)
    if match is None:
        return None
    date = match.group(1)
    rest = normalized[match.end():]
    next_heading = re.search(r"^##\s", rest, re.MULTILINE)
    body = rest[:next_heading.start()] if next_heading else rest
    return date, body.strip()


def format_release_title(version, date):
    if date:
        return f"{DISPLAY_NAME} v{version} ({date})"
    return f"{DISPLAY_NAME} v{version}"


def is_forbidden_path(rel_path):
    """Returns a reason string if rel_path must never appear in a shippable archive."""
    norm = posix(rel_path).strip("/")
    if not norm:
        return None
    segments = norm.split("/")
    for seg in segments:
        if seg in FORBIDDEN_SEGMENTS:
            return f"forbidden path segment '{seg}'"
    base = segments[-1]
    if base in FORBIDDEN_FILENAMES:
        return f"forbidden file '{base}'"
    lower = base.lower()
    for suffix in FORBIDDEN_SUFFIXES:
        if lower.endswith(suffix):
            return f"forbidden file suffix '{suffix}'"
    return None


def vpm_zip_name(version):
    return f"{PACKAGE_ID}-{version}.zip"


def unitypackage_name(version):
    return f"{UNITYPACKAGE_PREFIX}{version}.unitypackage"
