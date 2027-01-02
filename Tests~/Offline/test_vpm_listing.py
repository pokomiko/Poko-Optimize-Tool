#!/usr/bin/env python3
"""
Offline unit and integration tests for VPM listing updates, Git publishing/conflict
recovery, GitHub Release idempotency, release recovery, and live Pages verification.

All HTTP and Git tests run locally (temporary bare repos and localhost http.server)
without contacting GitHub or modifying any live repository or website.

Usage:
    python3 Tests~/Offline/test_vpm_listing.py
    python3 Tests~/Offline/test_vpm_listing.py --json test-results/vpm-tests.json
"""

import argparse
import hashlib
import http.server
import io
import json
import os
import subprocess
import sys
import tempfile
import threading
import time
import unittest
from unittest import mock
import urllib.parse
import urllib.request
import zipfile

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
REPO_ROOT = os.path.dirname(os.path.dirname(SCRIPT_DIR))
BUILD_DIR = os.path.join(REPO_ROOT, "Tools~", "Build")
if BUILD_DIR not in sys.path:
    sys.path.insert(0, BUILD_DIR)

import ensure_github_release as rel_api  # noqa: E402
import package_manifest as manifest  # noqa: E402
import publish_vpm_listing as vpm_pub  # noqa: E402
import recover_vpm_from_release as vpm_rec  # noqa: E402
import update_vpm_listing as vpm  # noqa: E402
import verify_vpm_live as vpm_live  # noqa: E402


SYNTHETIC_INDEX = {
    "name": "Poko Optimized Tool",
    "id": "io.github.pokomiko.poko-optimize-tool",
    "author": "pokomiko",
    "url": "https://pokomiko.github.io/Poko-Optimize-Tool/index.json",
    "packages": {
        "com.poko.optimized-tool": {
            "versions": {
                "1.2.2": {
                    "name": "com.poko.optimized-tool",
                    "displayName": "Poko Optimized Tool",
                    "version": "1.2.2",
                    "license": "MIT",
                    "author": {"name": "pokomiko"},
                    "unity": "2022.3",
                    "description": "Synthetic fixture",
                    "keywords": ["vrchat", "avatar"],
                    "vpmDependencies": {"com.vrchat.avatars": ">=3.7.0"},
                    "url": "https://github.com/pokomiko/Poko-Optimize-Tool/releases/download/v1.2.2/com.poko.optimized-tool-1.2.2.zip",
                    "zipSHA256": "57d81483dbf4b2ac5a501eb067558c99b11f75f18bdf7c1f9a492cd5ae0ad333",
                },
                "1.2.0": {
                    "name": "com.poko.optimized-tool",
                    "displayName": "Poko Optimized Tool",
                    "version": "1.2.0",
                    "license": "MIT",
                    "author": {"name": "pokomiko"},
                    "unity": "2022.3",
                    "description": "Synthetic fixture",
                    "keywords": ["vrchat", "avatar"],
                    "vpmDependencies": {"com.vrchat.avatars": ">=3.7.0"},
                    "url": "https://github.com/pokomiko/Poko-Optimize-Tool/releases/download/v1.2.0/com.poko.optimized-tool-1.2.0.zip",
                    "zipSHA256": "0e6fab1f16659947d1704fb20fd849cbf42090f2dae2cfe0a261a9117b5c3587",
                },
                "1.1.2": {
                    "name": "com.poko.optimized-tool",
                    "displayName": "Poko Optimized Tool",
                    "version": "1.1.2",
                    "license": "MIT",
                    "author": {"name": "pokomiko"},
                    "unity": "2022.3",
                    "description": "Synthetic fixture",
                    "keywords": ["vrchat", "avatar"],
                    "vpmDependencies": {"com.vrchat.avatars": ">=3.7.0"},
                    "url": "https://github.com/pokomiko/Poko-Optimize-Tool/releases/download/v1.1.2/com.poko.optimized-tool-1.1.2.zip",
                    "zipSHA256": "64152704663569d71b916e5dea9f6e0d4e8a74a4132abe5503839cd570219eae",
                },
            }
        }
    },
}


def _load_upstream_or_synthetic_index():
    proc = subprocess.run(
        ["git", "show", "upstream/gh-pages:index.json"],
        cwd=REPO_ROOT,
        capture_output=True,
        text=True,
        encoding="utf-8",
    )
    if proc.returncode == 0 and proc.stdout.strip().startswith("{"):
        return proc.stdout, True
    return json.dumps(SYNTHETIC_INDEX, indent=2) + "\n", False


def _make_package_json(version, *, pkg_id=manifest.PACKAGE_ID, extra=None, drop_fields=()):
    data = {
        "name": pkg_id,
        "displayName": "Poko Optimized Tool",
        "version": version,
        "license": "MIT",
        "author": {"name": "pokomiko"},
        "unity": "2022.3",
        "description": "Optimizes VRChat avatars without changing the original: merges meshes, material slots, textures, bones, PhysBones and FX layers. Works as an optimized clone or automatically on upload. Made for Modular Avatar setups.",
        "keywords": ["vrchat", "avatar", "optimization", "modular avatar", "ndmf"],
        "vpmDependencies": {"com.vrchat.avatars": ">=3.7.0"},
        "documentationUrl": "https://github.com/pokomiko/Poko-Optimize-Tool#readme",
        "changelogUrl": "https://github.com/pokomiko/Poko-Optimize-Tool/blob/main/CHANGELOG.md",
        "licensesUrl": "https://github.com/pokomiko/Poko-Optimize-Tool/blob/main/LICENSE.txt",
    }
    if extra:
        data.update(extra)
    for key in drop_fields:
        data.pop(key, None)
    return data


def _build_minimal_valid_zip(path, version, *, pkg_override=None, raw_package_json=None, include_package_json=True):
    """Builds a minimal valid VPM ZIP (including required files + .meta GUIDs) for testing."""
    guid_counter = 0

    def next_meta():
        nonlocal guid_counter
        guid_counter += 1
        return f"fileFormatVersion: 2\nguid: {guid_counter:032x}\n".encode("utf-8")

    with zipfile.ZipFile(path, "w", compression=zipfile.ZIP_DEFLATED) as zf:
        if include_package_json:
            if raw_package_json is not None:
                payload = raw_package_json
            else:
                payload = json.dumps(pkg_override or _make_package_json(version), indent=2).encode("utf-8")
            zf.writestr("package.json", payload)
            zf.writestr("package.json.meta", next_meta())
        for req in manifest.REQUIRED_FILES:
            if req == "package.json":
                continue
            zf.writestr(req, b"fixture")
            zf.writestr(req + ".meta", next_meta())
    return vpm.compute_sha256(path)


def _release_url(version, repo="pokomiko/Poko-Optimize-Tool", pkg_id=manifest.PACKAGE_ID):
    return f"https://github.com/{repo}/releases/download/v{version}/{pkg_id}-{version}.zip"


def _run_git(args, cwd):
    proc = subprocess.run(["git", *args], cwd=cwd, capture_output=True, text=True, check=True)
    return proc.stdout.strip()


class _ThreadedServer(http.server.ThreadingHTTPServer):
    allow_reuse_address = True
    daemon_threads = True


def _start_server(handler_cls):
    server = _ThreadedServer(("127.0.0.1", 0), handler_cls)
    port = server.server_address[1]
    thread = threading.Thread(target=server.serve_forever, daemon=True)
    thread.start()
    return server, port


def _make_https_rewrite_opener(port):
    """Maps all HTTP/HTTPS requests strictly to localhost http.server (never hits external network)."""
    class _RewriteHandler(urllib.request.BaseHandler):
        handler_order = 0

        def _forward(self, req):
            parsed = urllib.parse.urlsplit(req.full_url)
            target = f"http://127.0.0.1:{port}{parsed.path}"
            if parsed.query:
                target += "?" + parsed.query
            headers = {k: v for k, v in req.header_items() if k.lower() != "host"}
            new_req = urllib.request.Request(target, data=req.data, headers=headers, method=req.get_method())
            return urllib.request.urlopen(new_req, timeout=15)

        def https_open(self, req):
            return self._forward(req)

        def http_open(self, req):
            return self._forward(req)

    return urllib.request.build_opener(_RewriteHandler())


class VpmListingUpdateTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory(prefix="poko-vpm-test-")
        self.root = self.tmp.name

    def tearDown(self):
        self.tmp.cleanup()

    def test_add_new_version_preserves_history_and_minimal_diff(self):
        raw_index, _is_upstream = _load_upstream_or_synthetic_index()
        index_path = os.path.join(self.root, "index.json")
        with open(index_path, "w", encoding="utf-8", newline="") as handle:
            handle.write(raw_index)

        before = json.loads(raw_index)
        before_versions = before["packages"][manifest.PACKAGE_ID]["versions"]
        zip_path = os.path.join(self.root, manifest.vpm_zip_name("1.2.3"))
        sha = _build_minimal_valid_zip(
            zip_path,
            "1.2.3",
            pkg_override=_make_package_json("1.2.3", drop_fields=("documentationUrl", "changelogUrl", "licensesUrl")),
        )
        url = _release_url("1.2.3")

        res = vpm.update_listing_file(index_path, zip_path, url, repo_slug="pokomiko/Poko-Optimize-Tool")
        self.assertEqual(res["status"], "updated")
        self.assertEqual(res["versions_before"], len(before_versions))
        self.assertEqual(res["versions_after"], len(before_versions) + 1)

        with open(index_path, "r", encoding="utf-8", newline="") as handle:
            updated_raw = handle.read()
        after = json.loads(updated_raw)

        # Repository identity untouched.
        for key in ("name", "id", "author", "url"):
            self.assertEqual(after[key], before[key])

        # Newest-first ordering puts 1.2.3 before 1.2.2.
        keys = list(after["packages"][manifest.PACKAGE_ID]["versions"].keys())
        self.assertEqual(keys[0], "1.2.3")
        self.assertEqual(keys[1:], list(before_versions.keys()))

        # All historical entries and checksums preserved verbatim.
        for ver, old_entry in before_versions.items():
            self.assertEqual(after["packages"][manifest.PACKAGE_ID]["versions"][ver], old_entry)

        # Actual ZIP SHA-256 recorded and listing link metadata carried over when omitted in package.json.
        new_entry = after["packages"][manifest.PACKAGE_ID]["versions"]["1.2.3"]
        self.assertEqual(new_entry["zipSHA256"], sha)
        self.assertEqual(new_entry["url"], url)
        latest_old = before_versions[keys[1]]
        for link_key in ("documentationUrl", "changelogUrl", "licensesUrl"):
            if link_key in latest_old:
                self.assertEqual(new_entry.get(link_key), latest_old[link_key])

        # Surgical diff: original raw text appears verbatim as suffix after the inserted version block.
        marker = f'        "1.2.2": {{'
        self.assertEqual(updated_raw.split(marker, 1)[1], raw_index.split(marker, 1)[1])

    def test_preserves_unknown_metadata_and_unrelated_packages(self):
        base = json.loads(json.dumps(SYNTHETIC_INDEX))
        base["customTopLevel"] = {"note": "keep-me", "flags": [1, 2, 3]}
        base["packages"]["com.poko.optimized-tool"]["customPkgMeta"] = "stay"
        base["packages"]["com.example.other"] = {
            "versions": {
                "2.0.0": {
                    "name": "com.example.other",
                    "displayName": "Other",
                    "version": "2.0.0",
                    "license": "MIT",
                    "author": {"name": "other"},
                    "unity": "2022.3",
                    "description": "Unrelated package",
                    "vpmDependencies": {"com.vrchat.avatars": ">=3.7.0"},
                    "url": "https://example.com/releases/com.example.other-2.0.0.zip",
                    "zipSHA256": "a" * 64,
                }
            }
        }
        index_path = os.path.join(self.root, "index.json")
        with open(index_path, "w", encoding="utf-8", newline="\n") as handle:
            json.dump(base, handle, indent=2)
            handle.write("\n")

        zip_path = os.path.join(self.root, manifest.vpm_zip_name("1.3.0"))
        _build_minimal_valid_zip(zip_path, "1.3.0")
        vpm.update_listing_file(index_path, zip_path, _release_url("1.3.0"))

        after = json.loads(open(index_path, "r", encoding="utf-8").read())
        self.assertEqual(after["customTopLevel"], {"note": "keep-me", "flags": [1, 2, 3]})
        self.assertEqual(after["packages"]["com.poko.optimized-tool"]["customPkgMeta"], "stay")
        self.assertEqual(after["packages"]["com.example.other"], base["packages"]["com.example.other"])

    def test_idempotent_duplicate_rerun_does_not_rewrite(self):
        raw_index = json.dumps(SYNTHETIC_INDEX, indent=2) + "\n"
        index_path = os.path.join(self.root, "index.json")
        with open(index_path, "w", encoding="utf-8", newline="\n") as handle:
            handle.write(raw_index)

        zip_path = os.path.join(self.root, manifest.vpm_zip_name("1.2.3"))
        _build_minimal_valid_zip(zip_path, "1.2.3")
        url = _release_url("1.2.3")

        first = vpm.update_listing_file(index_path, zip_path, url)
        self.assertEqual(first["status"], "updated")
        after_first = open(index_path, "rb").read()
        second = vpm.update_listing_file(index_path, zip_path, url)
        self.assertEqual(second["status"], "unchanged")
        self.assertEqual(open(index_path, "rb").read(), after_first)

    def test_conflicting_existing_version_fails_without_overwrite(self):
        raw_index = json.dumps(SYNTHETIC_INDEX, indent=2) + "\n"
        index_path = os.path.join(self.root, "index.json")
        with open(index_path, "w", encoding="utf-8", newline="\n") as handle:
            handle.write(raw_index)

        zip_path = os.path.join(self.root, manifest.vpm_zip_name("1.2.2"))
        _build_minimal_valid_zip(zip_path, "1.2.2")
        with self.assertRaises(vpm.ConflictError):
            vpm.update_listing_file(index_path, zip_path, _release_url("1.2.2"))
        self.assertEqual(open(index_path, "r", encoding="utf-8").read(), raw_index)

    def test_out_of_order_recovery_inserts_in_semver_position(self):
        raw_index = json.dumps(SYNTHETIC_INDEX, indent=2) + "\n"
        index_path = os.path.join(self.root, "index.json")
        with open(index_path, "w", encoding="utf-8", newline="\n") as handle:
            handle.write(raw_index)

        zip_path = os.path.join(self.root, manifest.vpm_zip_name("1.1.3"))
        _build_minimal_valid_zip(zip_path, "1.1.3")
        res = vpm.update_listing_file(index_path, zip_path, _release_url("1.1.3"))
        self.assertEqual(res["status"], "updated")
        after = json.loads(open(index_path, "r", encoding="utf-8").read())
        keys = list(after["packages"][manifest.PACKAGE_ID]["versions"].keys())
        self.assertEqual(keys, ["1.2.2", "1.2.0", "1.1.3", "1.1.2"])

    def test_rejects_invalid_json_missing_fields_and_bad_checksums(self):
        bad_index = os.path.join(self.root, "bad.json")
        open(bad_index, "w", encoding="utf-8").write("{not json")
        zip_path = os.path.join(self.root, manifest.vpm_zip_name("1.2.3"))
        _build_minimal_valid_zip(zip_path, "1.2.3")
        with self.assertRaises(vpm.ListingError):
            vpm.update_listing_file(bad_index, zip_path, _release_url("1.2.3"))

        missing_field_zip = os.path.join(self.root, "missing-field.zip")
        _build_minimal_valid_zip(
            missing_field_zip,
            "1.2.3",
            pkg_override=_make_package_json("1.2.3", drop_fields=("vpmDependencies",)),
        )
        ok_index = os.path.join(self.root, "ok.json")
        open(ok_index, "w", encoding="utf-8").write(json.dumps(SYNTHETIC_INDEX))
        with self.assertRaises(vpm.ListingError):
            vpm.update_listing_file(ok_index, missing_field_zip, _release_url("1.2.3"))

        bad_sha_data = json.loads(json.dumps(SYNTHETIC_INDEX))
        bad_sha_data["packages"][manifest.PACKAGE_ID]["versions"]["1.2.2"]["zipSHA256"] = "not-a-sha"
        self.assertTrue(any("zipSHA256" in e for e in vpm.validate_vpm_listing(bad_sha_data)))

        mismatch_key = json.loads(json.dumps(SYNTHETIC_INDEX))
        mismatch_key["packages"][manifest.PACKAGE_ID]["versions"]["1.2.2"]["version"] = "9.9.9"
        self.assertTrue(any("does not match version key" in e for e in vpm.validate_vpm_listing(mismatch_key)))

    def test_rejects_wrong_package_id_version_mismatch_missing_zip_bad_url_and_prerelease(self):
        ok_index = os.path.join(self.root, "ok.json")
        open(ok_index, "w", encoding="utf-8").write(json.dumps(SYNTHETIC_INDEX))

        with self.assertRaises(vpm.ListingError):
            vpm.update_listing_file(ok_index, os.path.join(self.root, "absent.zip"), _release_url("1.2.3"))

        wrong_id_zip = os.path.join(self.root, "wrong-id.zip")
        _build_minimal_valid_zip(wrong_id_zip, "1.2.3", pkg_override=_make_package_json("1.2.3", pkg_id="com.other.tool"))
        with self.assertRaises(vpm.ListingError):
            vpm.update_listing_file(ok_index, wrong_id_zip, _release_url("1.2.3"))

        good_zip = os.path.join(self.root, manifest.vpm_zip_name("1.2.3"))
        _build_minimal_valid_zip(good_zip, "1.2.3")
        with self.assertRaises(vpm.ListingError):
            vpm.update_listing_file(ok_index, good_zip, _release_url("1.2.3"), expected_version="1.2.4")

        for bad_url in (
            "http://github.com/pokomiko/Poko-Optimize-Tool/releases/download/v1.2.3/com.poko.optimized-tool-1.2.3.zip",
            "https://api.github.com/repos/pokomiko/Poko-Optimize-Tool/releases/assets/1/com.poko.optimized-tool-1.2.3.zip",
            "https://github.com/pokomiko/Poko-Optimize-Tool/releases/download/untagged-abc/com.poko.optimized-tool-1.2.3.zip",
            "https://github.com/pokomiko/Poko-Optimize-Tool/releases/download/v1.2.3/wrong.zip",
        ):
            with self.assertRaises(vpm.ListingError, msg=bad_url):
                vpm.update_listing_file(ok_index, good_zip, bad_url)

        pre_zip = os.path.join(self.root, manifest.vpm_zip_name("1.2.3-beta.1"))
        _build_minimal_valid_zip(pre_zip, "1.2.3-beta.1")
        with self.assertRaises(vpm.ListingError):
            vpm.update_listing_file(ok_index, pre_zip, _release_url("1.2.3-beta.1"))


class VpmGitPublishTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory(prefix="poko-vpm-git-")
        self.root = self.tmp.name
        self.bare = os.path.join(self.root, "remote.git")
        self.seed = os.path.join(self.root, "seed")
        os.makedirs(self.bare)
        os.makedirs(self.seed)
        _run_git(["init", "--bare", "-b", "gh-pages"], self.bare)
        _run_git(["init", "-b", "gh-pages"], self.seed)
        _run_git(["config", "user.name", "Test"], self.seed)
        _run_git(["config", "user.email", "test@example.invalid"], self.seed)

        open(os.path.join(self.seed, "index.json"), "w", encoding="utf-8", newline="\n").write(
            json.dumps(SYNTHETIC_INDEX, indent=2) + "\n"
        )
        open(os.path.join(self.seed, "index.html"), "w", encoding="utf-8").write("<html>site</html>\n")
        open(os.path.join(self.seed, ".nojekyll"), "wb").write(b"")
        os.makedirs(os.path.join(self.seed, "images"))
        open(os.path.join(self.seed, "images", "logo.bin"), "wb").write(b"\x89PNG\r\n\x1a\nlogo")

        _run_git(["add", "."], self.seed)
        _run_git(["commit", "-m", "seed gh-pages"], self.seed)
        _run_git(["remote", "add", "origin", self.bare], self.seed)
        _run_git(["push", "origin", "gh-pages"], self.seed)

    def tearDown(self):
        self.tmp.cleanup()

    def test_publish_preserves_website_files_and_supports_idempotent_rerun(self):
        zip_path = os.path.join(self.root, manifest.vpm_zip_name("1.2.3"))
        _build_minimal_valid_zip(zip_path, "1.2.3")
        url = _release_url("1.2.3")

        res1 = vpm_pub.publish_listing(self.bare, "gh-pages", zip_path, url, token_env="")
        self.assertEqual(res1["status"], "pushed")
        self.assertEqual(res1["unrelated_files_checked"], 3)
        self.assertEqual(res1["versions_before"], 3)
        self.assertEqual(res1["versions_after"], 4)

        # Idempotent rerun after interrupted post-push step creates no new commit.
        res2 = vpm_pub.publish_listing(self.bare, "gh-pages", zip_path, url, token_env="")
        self.assertEqual(res2["status"], "idempotent_no_change")
        self.assertEqual(res2["commit_before"], res1["commit_after"])
        self.assertEqual(res2["commit_after"], res1["commit_after"])

        # Verify unrelated website files untouched in pushed commit.
        check_html = _run_git(["show", "gh-pages:index.html"], self.bare)
        self.assertEqual(check_html, "<html>site</html>")
        self.assertEqual(_run_git(["diff-tree", "--no-commit-id", "--name-only", "-r", "gh-pages"], self.bare), "index.json")

    def test_concurrent_non_fast_forward_conflict_retries_and_merges_both_versions(self):
        zip_a = os.path.join(self.root, manifest.vpm_zip_name("1.2.3"))
        zip_b = os.path.join(self.root, manifest.vpm_zip_name("1.2.4"))
        _build_minimal_valid_zip(zip_a, "1.2.3")
        _build_minimal_valid_zip(zip_b, "1.2.4")

        original_run_git = vpm_pub._run_git
        injected = {"done": False}

        def racing_run_git(args, cwd, env, token="", check=True):
            # Right before the first push of 1.2.3, simulate another release pushing 1.2.4 first.
            if not injected["done"] and args[:1] == ["push"]:
                injected["done"] = True
                racer = os.path.join(self.root, "racer")
                _run_git(["clone", "-b", "gh-pages", self.bare, racer], self.root)
                _run_git(["config", "user.name", "Racer"], racer)
                _run_git(["config", "user.email", "racer@example.invalid"], racer)
                vpm.update_listing_file(os.path.join(racer, "index.json"), zip_b, _release_url("1.2.4"))
                _run_git(["add", "index.json"], racer)
                _run_git(["commit", "-m", "concurrent 1.2.4"], racer)
                _run_git(["push", "origin", "gh-pages"], racer)
            return original_run_git(args, cwd, env, token, check=check)

        with mock.patch.object(vpm_pub, "_run_git", side_effect=racing_run_git):
            res = vpm_pub.publish_listing(
                self.bare,
                "gh-pages",
                zip_a,
                _release_url("1.2.3"),
                token_env="",
                retry_delay=0.01,
            )

        self.assertEqual(res["status"], "pushed")
        self.assertEqual(res["attempts"], 2)
        final_index = json.loads(_run_git(["show", "gh-pages:index.json"], self.bare))
        keys = list(final_index["packages"][manifest.PACKAGE_ID]["versions"].keys())
        self.assertEqual(keys, ["1.2.4", "1.2.3", "1.2.2", "1.2.0", "1.1.2"])


class VpmLiveAndApiTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory(prefix="poko-vpm-http-")
        self.root = self.tmp.name
        self.zip_path = os.path.join(self.root, manifest.vpm_zip_name("1.2.3"))
        self.zip_sha = _build_minimal_valid_zip(self.zip_path, "1.2.3")
        self.zip_bytes = open(self.zip_path, "rb").read()
        self.url = _release_url("1.2.3")
        self.index_path = os.path.join(self.root, "index.json")
        open(self.index_path, "w", encoding="utf-8").write(json.dumps(SYNTHETIC_INDEX, indent=2) + "\n")
        vpm.update_listing_file(self.index_path, self.zip_path, self.url)
        self.fresh_index_bytes = open(self.index_path, "rb").read()
        self.stale_index_bytes = (json.dumps(SYNTHETIC_INDEX, indent=2) + "\n").encode("utf-8")
        self.historical = {
            k: v["zipSHA256"] for k, v in SYNTHETIC_INDEX["packages"][manifest.PACKAGE_ID]["versions"].items()
        }

    def tearDown(self):
        self.tmp.cleanup()

    def _run_live_against(self, handler_cls, *, expected_sha=None, trigger_pages=False, expected_commit=""):
        server, port = _start_server(handler_cls)
        try:
            opener = _make_https_rewrite_opener(port)
            api_url = f"http://127.0.0.1:{port}/api"
            with mock.patch.object(vpm_live, "_build_opener", return_value=opener):
                return vpm_live.verify_live_vpm(
                    "https://pokomiko.github.io/Poko-Optimize-Tool/index.json",
                    manifest.PACKAGE_ID,
                    "1.2.3",
                    expected_sha or self.zip_sha,
                    expected_download_url=self.url,
                    expected_commit=expected_commit,
                    historical_versions=self.historical,
                    trigger_pages=trigger_pages,
                    repo="pokomiko/Poko-Optimize-Tool",
                    api_url=api_url,
                    token="dummy-test-token" if trigger_pages else "",
                    pages_timeout=1.5,
                    live_timeout=1.5,
                    poll_interval=0.05,
                )
        finally:
            server.shutdown()
            server.server_close()

    def test_live_stale_then_fresh_and_transient_503(self):
        state = {"index_hits": 0, "zip_hits": 0}
        fresh = self.fresh_index_bytes
        stale = self.stale_index_bytes
        zbytes = self.zip_bytes

        class Handler(http.server.BaseHTTPRequestHandler):
            def log_message(self, *_args):
                pass

            def do_GET(self):
                path = urllib.parse.urlsplit(self.path).path
                if path.endswith("/index.json"):
                    state["index_hits"] += 1
                    if state["index_hits"] == 1:
                        self.send_response(503)
                        self.end_headers()
                        return
                    body = stale if state["index_hits"] == 2 else fresh
                    self.send_response(200)
                    self.send_header("Content-Type", "application/json")
                    self.end_headers()
                    self.wfile.write(body)
                elif path.endswith(".zip"):
                    state["zip_hits"] += 1
                    self.send_response(200)
                    self.end_headers()
                    self.wfile.write(zbytes)
                else:
                    self.send_response(404)
                    self.end_headers()

        res = self._run_live_against(Handler)
        self.assertEqual(res["overall_status"], "verified")
        self.assertEqual(res["live_listing"]["attempts"], 3)
        self.assertEqual(res["public_artifact"]["sha256"], self.zip_sha)

    def test_live_permanently_stale_and_corrupted_zip_and_missing_history(self):
        stale = self.stale_index_bytes
        fresh = self.fresh_index_bytes

        class StaleHandler(http.server.BaseHTTPRequestHandler):
            def log_message(self, *_args):
                pass

            def do_GET(self):
                self.send_response(200)
                self.end_headers()
                self.wfile.write(stale)

        res_stale = self._run_live_against(StaleHandler)
        self.assertEqual(res_stale["overall_status"], "failed")
        self.assertEqual(res_stale["live_listing"]["status"], "failed")

        class BadZipHandler(http.server.BaseHTTPRequestHandler):
            def log_message(self, *_args):
                pass

            def do_GET(self):
                self.send_response(200)
                self.end_headers()
                self.wfile.write(fresh if "index.json" in self.path else b"corrupted")

        res_bad_zip = self._run_live_against(BadZipHandler)
        self.assertEqual(res_bad_zip["overall_status"], "failed")
        self.assertEqual(res_bad_zip["live_listing"]["status"], "verified")
        self.assertEqual(res_bad_zip["public_artifact"]["status"], "failed")

        dropped = json.loads(fresh.decode("utf-8"))
        del dropped["packages"][manifest.PACKAGE_ID]["versions"]["1.1.2"]
        dropped_bytes = json.dumps(dropped).encode("utf-8")

        class MissingHistHandler(http.server.BaseHTTPRequestHandler):
            def log_message(self, *_args):
                pass

            def do_GET(self):
                self.send_response(200)
                self.end_headers()
                self.wfile.write(dropped_bytes)

        res_hist = self._run_live_against(MissingHistHandler)
        self.assertEqual(res_hist["overall_status"], "failed")
        self.assertIn("1.1.2", res_hist["live_listing"]["detail"])

    def test_pages_api_states_201_409_503_errored_403(self):
        fresh = self.fresh_index_bytes
        zbytes = self.zip_bytes

        for mode, expected_pages, expected_overall in (
            ("201_built", "built", "verified"),
            ("409_built", "built", "verified"),
            ("503_then_201", "built", "verified"),
            ("errored", "failed", "failed"),
            ("403_forbidden", "failed", "failed"),
            ("workflow_build_type", "failed", "failed"),
        ):
            with self.subTest(mode=mode):
                state = {"post": 0, "poll": 0}

                class ApiHandler(http.server.BaseHTTPRequestHandler):
                    def log_message(self, *_args):
                        pass

                    def do_GET(self):
                        path = urllib.parse.urlsplit(self.path).path
                        if path == "/api/repos/pokomiko/Poko-Optimize-Tool/pages":
                            self.send_response(200)
                            self.end_headers()
                            if mode == "workflow_build_type":
                                payload = {"build_type": "workflow", "source": {"branch": "gh-pages"}}
                            else:
                                payload = {"build_type": "legacy", "source": {"branch": "gh-pages"}}
                            self.wfile.write(json.dumps(payload).encode())
                        elif path == "/api/repos/pokomiko/Poko-Optimize-Tool/pages/builds/latest":
                            state["poll"] += 1
                            if mode == "errored":
                                payload = {"status": "errored", "commit": "abc123", "error": {"message": "boom"}}
                            elif state["poll"] == 1:
                                payload = {"status": "building", "commit": "abc123"}
                            else:
                                payload = {"status": "built", "commit": "abc123"}
                            self.send_response(200)
                            self.end_headers()
                            self.wfile.write(json.dumps(payload).encode())
                        elif path.endswith("/index.json"):
                            self.send_response(200)
                            self.end_headers()
                            self.wfile.write(fresh)
                        elif path.endswith(".zip"):
                            self.send_response(200)
                            self.end_headers()
                            self.wfile.write(zbytes)
                        else:
                            self.send_response(404)
                            self.end_headers()

                    def do_POST(self):
                        state["post"] += 1
                        if mode == "409_built":
                            self.send_response(409)
                            self.end_headers()
                        elif mode == "403_forbidden":
                            self.send_response(403)
                            self.end_headers()
                        elif mode == "503_then_201" and state["post"] == 1:
                            self.send_response(503)
                            self.end_headers()
                        else:
                            self.send_response(201)
                            self.end_headers()
                            self.wfile.write(b'{"status":"queued"}')

                res = self._run_live_against(ApiHandler, trigger_pages=True, expected_commit="abc123")
                self.assertEqual(res["pages_deployment"]["status"], expected_pages)
                self.assertEqual(res["overall_status"], expected_overall)
                if mode == "workflow_build_type":
                    self.assertEqual(state["post"], 0)
                    self.assertIn("legacy", res["pages_deployment"]["detail"])

    def test_ensure_release_create_reuse_missing_asset_and_conflict(self):
        dist = os.path.join(self.root, "dist")
        os.makedirs(dist)
        zname = manifest.vpm_zip_name("1.2.3")
        zpath = os.path.join(dist, zname)
        open(zpath, "wb").write(self.zip_bytes)
        sums_path = os.path.join(dist, "SHA256SUMS.txt")
        open(sums_path, "w", encoding="utf-8").write(f"{self.zip_sha}  {zname}\n")
        open(os.path.join(dist, zname + ".sha256"), "w", encoding="utf-8").write(f"{self.zip_sha}  {zname}\n")
        notes_path = os.path.join(self.root, "notes.md")
        open(notes_path, "w", encoding="utf-8").write("Notes\n")

        store = {"releases": [], "asset_data": {}, "next_id": 1, "deleted": []}

        def make_handler(port_box):
            class ReleaseHandler(http.server.BaseHTTPRequestHandler):
                def log_message(self, *_args):
                    pass

                def do_GET(self):
                    path = urllib.parse.urlsplit(self.path).path
                    if path == "/repos/owner/repo/releases":
                        self.send_response(200)
                        self.end_headers()
                        self.wfile.write(json.dumps(store["releases"]).encode())
                    elif path.startswith("/repos/owner/repo/releases/assets/"):
                        aid = int(path.rsplit("/", 1)[1])
                        data = store["asset_data"][aid]
                        self.send_response(200)
                        self.end_headers()
                        self.wfile.write(data)
                    elif path.startswith("/repos/owner/repo/releases/tags/"):
                        tag = path.rsplit("/", 1)[1]
                        rel = next((r for r in store["releases"] if r["tag_name"] == tag and not r["draft"]), None)
                        if rel is None:
                            self.send_response(404)
                            self.end_headers()
                        else:
                            self.send_response(200)
                            self.end_headers()
                            self.wfile.write(json.dumps(rel).encode())
                    elif path.startswith("/repos/owner/repo/releases/"):
                        rid = int(path.rsplit("/", 1)[1])
                        rel = next((r for r in store["releases"] if r["id"] == rid), None)
                        self.send_response(200 if rel else 404)
                        self.end_headers()
                        if rel:
                            self.wfile.write(json.dumps(rel).encode())
                    else:
                        self.send_response(404)
                        self.end_headers()

                def do_DELETE(self):
                    aid = int(urllib.parse.urlsplit(self.path).path.rsplit("/", 1)[1])
                    store["deleted"].append(aid)
                    for rel in store["releases"]:
                        rel["assets"] = [a for a in rel["assets"] if a["id"] != aid]
                    self.send_response(204)
                    self.end_headers()

                def do_POST(self):
                    parsed = urllib.parse.urlsplit(self.path)
                    length = int(self.headers.get("Content-Length", "0"))
                    body = self.rfile.read(length)
                    if parsed.path == "/repos/owner/repo/releases":
                        req = json.loads(body.decode("utf-8"))
                        rid = store["next_id"]
                        store["next_id"] += 1
                        rel = {
                            "id": rid,
                            "tag_name": req["tag_name"],
                            "draft": req["draft"],
                            "prerelease": req["prerelease"],
                            "html_url": f"https://github.com/owner/repo/releases/tag/{req['tag_name']}",
                            "upload_url": f"http://127.0.0.1:{port_box[0]}/upload/{rid}{{?name,label}}",
                            "assets": [],
                        }
                        store["releases"].append(rel)
                        self.send_response(201)
                        self.end_headers()
                        self.wfile.write(json.dumps(rel).encode())
                    elif parsed.path.startswith("/upload/"):
                        rid = int(parsed.path.rsplit("/", 1)[1])
                        name = urllib.parse.parse_qs(parsed.query)["name"][0]
                        aid = store["next_id"]
                        store["next_id"] += 1
                        store["asset_data"][aid] = body
                        asset = {
                            "id": aid,
                            "name": name,
                            "size": len(body),
                            "state": "uploaded",
                            "url": f"http://127.0.0.1:{port_box[0]}/repos/owner/repo/releases/assets/{aid}",
                            "browser_download_url": f"https://github.com/owner/repo/releases/download/v1.2.3/{name}",
                        }
                        rel = next(r for r in store["releases"] if r["id"] == rid)
                        rel["assets"].append(asset)
                        self.send_response(201)
                        self.end_headers()
                        self.wfile.write(json.dumps(asset).encode())
                    else:
                        self.send_response(404)
                        self.end_headers()

            return ReleaseHandler

        port_box = [0]
        server, port = _start_server(make_handler(port_box))
        port_box[0] = port
        api_url = f"http://127.0.0.1:{port}"
        try:
            # 1. Create (archive + .sha256 sidecar + SHA256SUMS.txt = 3 assets)
            created = rel_api.ensure_release(
                "owner/repo", "v1.2.3", "abc", "Title", "Notes\n", dist, sums_path, api_url=api_url, token="tok"
            )
            self.assertEqual(created["status"], "created")
            self.assertEqual(len(created["assets"]), 3)
            self.assertEqual(
                {a["name"] for a in created["assets"]},
                {zname, zname + ".sha256", "SHA256SUMS.txt"},
            )

            # 2. Idempotent reuse
            reused = rel_api.ensure_release(
                "owner/repo", "v1.2.3", "abc", "Title", "Notes\n", dist, sums_path, api_url=api_url, token="tok"
            )
            self.assertEqual(reused["status"], "reused")

            # 3. Recovery from published release succeeds
            rec = vpm_rec.recover_release_zip(
                "owner/repo", "v1.2.3", os.path.join(self.root, "rec"), api_url=api_url, token="tok"
            )
            self.assertEqual(rec["zip_sha256"], self.zip_sha)
            self.assertTrue(rec["checksum_asset_verified"])

            # 4. Complete missing asset
            store["releases"][0]["assets"] = [a for a in store["releases"][0]["assets"] if a["name"] != "SHA256SUMS.txt"]
            completed = rel_api.ensure_release(
                "owner/repo", "v1.2.3", "abc", "Title", "Notes\n", dist, sums_path, api_url=api_url, token="tok"
            )
            self.assertEqual(completed["status"], "completed_missing_assets")

            # An upload that broke off leaves an empty asset, which is replaced. Nothing else is ever deleted
            broken = next(a for a in store["releases"][0]["assets"] if a["name"] == zname)
            broken.update(state="starter", size=0)
            store["asset_data"][broken["id"]] = b""
            repaired = rel_api.ensure_release(
                "owner/repo", "v1.2.3", "abc", "Title", "Notes\n", dist, sums_path, api_url=api_url, token="tok"
            )
            self.assertEqual(repaired["status"], "completed_missing_assets")
            self.assertEqual(store["deleted"], [broken["id"]])

            # 5. Conflicting remote asset fails loudly
            zip_asset = next(a for a in store["releases"][0]["assets"] if a["name"] == zname)
            store["asset_data"][zip_asset["id"]] = b"tampered"
            with self.assertRaises(rel_api.ReleaseConflictError):
                rel_api.ensure_release(
                    "owner/repo", "v1.2.3", "abc", "Title", "Notes\n", dist, sums_path, api_url=api_url, token="tok"
                )
            self.assertEqual(store["deleted"], [broken["id"]])

            # 6. Recovery rejects draft and prerelease tags
            store["releases"].append({
                "id": 999, "tag_name": "v1.2.4", "draft": True, "prerelease": False, "assets": []
            })
            with self.assertRaises(vpm_rec.RecoveryError):
                vpm_rec.recover_release_zip("owner/repo", "v1.2.4", os.path.join(self.root, "rec2"), api_url=api_url)
            with self.assertRaises(vpm_rec.RecoveryError):
                vpm_rec.recover_release_zip("owner/repo", "v1.2.4-rc.1", os.path.join(self.root, "rec3"), api_url=api_url)
        finally:
            server.shutdown()
            server.server_close()


class _RecordingResult(unittest.TextTestResult):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, **kwargs)
        self.records = []

    def addSuccess(self, test):
        super().addSuccess(test)
        self.records.append({"name": test.id(), "status": "passed", "message": ""})

    def addFailure(self, test, err):
        super().addFailure(test, err)
        self.records.append({"name": test.id(), "status": "failed", "message": self._exc_info_to_string(err, test)})

    def addError(self, test, err):
        super().addError(test, err)
        self.records.append({"name": test.id(), "status": "failed", "message": self._exc_info_to_string(err, test)})

    def addSkip(self, test, reason):
        super().addSkip(test, reason)
        self.records.append({"name": test.id(), "status": "skipped", "message": reason})


def main():
    parser = argparse.ArgumentParser(description="Run offline VPM listing and release automation tests")
    parser.add_argument("--json", dest="json_out", default=None, help="Write JSON results summary to path")
    args = parser.parse_args()

    loader = unittest.TestLoader()
    suite = unittest.TestSuite()
    for cls in (VpmListingUpdateTests, VpmGitPublishTests, VpmLiveAndApiTests):
        suite.addTests(loader.loadTestsFromTestCase(cls))

    started = time.monotonic()
    runner = unittest.TextTestRunner(verbosity=2, resultclass=_RecordingResult)
    result = runner.run(suite)
    elapsed_ms = round((time.monotonic() - started) * 1000.0, 1)

    discovered = result.testsRun
    failed = len(result.failures) + len(result.errors)
    skipped = len(result.skipped)
    passed = discovered - failed - skipped

    if args.json_out:
        out_dir = os.path.dirname(os.path.abspath(args.json_out))
        if out_dir:
            os.makedirs(out_dir, exist_ok=True)
        payload = {
            "suite": "vpm-python",
            "discovered": discovered,
            "passed": passed,
            "failed": failed,
            "skipped": skipped,
            "duration_ms": elapsed_ms,
            "tests": result.records,
        }
        with open(args.json_out, "w", encoding="utf-8", newline="\n") as handle:
            json.dump(payload, handle, indent=2, ensure_ascii=False)
            handle.write("\n")

    if discovered == 0:
        print("error: zero VPM tests discovered", file=sys.stderr)
        return 2
    return 0 if result.wasSuccessful() else 1


if __name__ == "__main__":
    sys.exit(main())
