#!/usr/bin/env python3
"""Tests of the scripts that judge the tests: check_reach.py, run_mutations.py and the new parts of write_summary.py."""

import contextlib
import io
import json
import os
import re
import subprocess
import sys
import tempfile
import unittest
from unittest import mock

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(ROOT, "Tools~", "Validation"))

import check_reach  # noqa: E402
import run_mutations  # noqa: E402
import write_summary  # noqa: E402


class ReachTests(unittest.TestCase):
    def write(self, name, text):
        path = os.path.join(self.temp.name, name)
        with open(path, "w", encoding="utf-8", newline="\n") as handle:
            handle.write(text)
        return path

    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)

    def test_one_suite_is_enough(self):
        found = check_reach.read_reach([self.write("a", "0 A.One()\n1 A.Two()\n? A.Three(T)\n"), self.write("b", "1 A.One()\n0 A.Two()\n0 A.<Run>d__3.MoveNext()\n")])
        self.assertEqual({"A.One()": "1", "A.Two()": "1", "A.Three(T)": "?"}, found)

    def test_every_gap_needs_a_reason(self):
        errors, notes = check_reach.check({"A.One()": "0", "A.Two()": "0", "A.Three()": "1"}, {"A.Two()": "nothing uses it", "A.Three()": "was hard to call", "A.Gone()": "was removed later"})
        self.assertEqual(["no test calls A.One()", "A.Gone() is in the list but not in the tool any more"], errors)
        self.assertEqual(1, len(notes))

    def test_a_line_without_a_reason_is_refused(self):
        with self.assertRaises(ValueError):
            check_reach.read_list(self.write("list", "# comment\n\nA.One()\n"))
        self.assertEqual({"A.One()": "nothing uses it"}, check_reach.read_list(self.write("list", "A.One() | nothing uses it\n")))

    def test_half_a_run_is_no_success(self):
        code = subprocess.run([sys.executable, os.path.join(ROOT, "Tools~", "Validation", "check_reach.py"), "--reach", self.write("a", "1 A.One()\n"), "--list", self.write("list", "")], capture_output=True).returncode
        self.assertEqual(2, code)


class MutationTests(unittest.TestCase):
    def test_changes_exactly_one_place(self):
        self.assertEqual("a\r\nX\r\nc", run_mutations.change("a\r\nb\r\nc", "b\nc", "X\nc"))
        for text in ("nothing", "b b"):
            with self.assertRaises(ValueError):
                run_mutations.change(text, "b", "X")

    def test_every_old_mistake_still_fits_the_source(self):
        """Fast, so CI finds a mistake that has lost its place at once and not only in the weekly run."""
        with open(os.path.join(ROOT, "Tests~", "mutations.json"), "r", encoding="utf-8") as handle:
            items = json.load(handle)
        self.assertGreater(len(items), 20)
        self.assertEqual(len(items), len({m["name"] for m in items}))
        for item in items:
            with self.subTest(item["name"]):
                for edit in [item] + item.get("also", []):
                    self.assertNotEqual(edit["old"], edit["new"])
                    run_mutations.change(run_mutations.read(os.path.join(ROOT, edit["file"])), edit["old"], edit["new"])
                for name in item["tests"].split("|"):
                    self.assertTrue(run_mutations.suites_of(name), f"no test is called {name}")

    def test_a_test_that_fails_anyway_finds_nothing(self):
        items = [{"name": "a", "tests": "KeepsSyncedLayers"}, {"name": "b", "tests": "KeepsSyncedLayers|KeepsTheFace"}]
        with mock.patch.object(run_mutations, "run_suite", return_value=["HistoryTests.KeepsSyncedLayers"]) as run:
            self.assertEqual(["HistoryTests.KeepsSyncedLayers"], run_mutations.failing_before("folder", items))
        run.assert_called_once_with("folder", "functional", "KeepsSyncedLayers|KeepsTheFace")
        with tempfile.TemporaryDirectory() as temp:
            path = os.path.join(temp, "list.json")
            with open(path, "w", encoding="utf-8") as handle:
                json.dump(items, handle)
            with mock.patch.object(run_mutations, "copy_repo"), mock.patch.object(run_mutations, "failing_before", return_value=["A.B"]), \
                    mock.patch.object(run_mutations, "try_mutation") as tried, mock.patch.object(sys, "argv", ["run_mutations.py", "--list", path]), contextlib.redirect_stderr(io.StringIO()):
                self.assertEqual(2, run_mutations.main())
            tried.assert_not_called()


    def test_shards_become_one_table(self):
        with tempfile.TemporaryDirectory() as temp:
            paths = []
            for number, failed in enumerate((0, 1)):
                paths.append(os.path.join(temp, f"{number}.json"))
                with open(paths[-1], "w", encoding="utf-8") as handle:
                    json.dump({"discovered": 3, "passed": 3 - failed, "failed": failed, "groups": {"Atlas": {"passed": 3 - failed, "failed": failed, "skipped": 0}}, "tests": [{"name": "A.B", "status": "failed", "message": "why"}] * failed}, handle)
            whole = write_summary._load_shards(paths)
            self.assertEqual([6, 5, 1, {"passed": 5, "failed": 1, "skipped": 0}, 1], [whole["discovered"], whole["passed"], whole["failed"], whole["groups"]["Atlas"], len(whole["tests"])])
            self.assertIsNone(write_summary._load_shards(paths + [os.path.join(temp, "gone.json")]))


class WorkflowTests(unittest.TestCase):
    """What is easy to forget in one of the workflows."""

    def read(self, name):
        return run_mutations.read(os.path.join(ROOT, ".github", "workflows", name)).replace("\r\n", "\n")

    def test_a_release_needs_the_same_checks_as_ci(self):
        for name in ("ci.yml", "release.yml"):
            text = self.read(name)
            for part in ("validate_package.py", "PokoPureCore.NetStandard.csproj", "PokoApiCheck.Ndmf.csproj", "PokoOptimizedTool.OfflineTests.csproj", "PokoOptimizedTool.FunctionalTests.csproj", "check_reach.py", "test_vpm_listing.py", "test_validation_scripts.py"):
                self.assertIn(part, text, name)

    def test_the_shards_of_ci_are_complete(self):
        text = self.read("ci.yml")
        shards = [int(n) for n in re.search(r"shard: \[([\d, ]+)\]", text).group(1).split(",")]
        self.assertEqual(list(range(1, len(shards) + 1)), shards)
        self.assertEqual({str(len(shards))}, set(re.findall(r"--shard \$\{\{ matrix\.shard \}\}/(\d+)", text)))
        # every shard has to arrive at the end, or a function that only it calls would seem to have no test
        for n in shards:
            self.assertIn(f"functional-reach-{n}.txt", text)
            self.assertIn(f"functional-tests-{n}.json", text)

    def test_deep_tests_refuse_seeds_that_make_no_avatars(self):
        found = re.search(r'"\$SEEDS" =~ (\S+) && "\$SEEDS" -le (\d+)', self.read("deep-tests.yml"))
        self.assertTrue(found, "the check of the number")
        allowed = lambda n: bool(re.fullmatch(found.group(1).strip("^$"), n)) and int(n) <= int(found.group(2))
        self.assertEqual([True, True, True, False, False, False, False], [allowed(n) for n in ("1", "40", "500", "0", "000", "501", "x")])


class SummaryTests(unittest.TestCase):
    def test_shows_reach_and_mistakes(self):
        with tempfile.TemporaryDirectory() as temp:
            def put(name, data):
                path = os.path.join(temp, name)
                with open(path, "w", encoding="utf-8") as handle:
                    json.dump(data, handle)
                return path
            reach = put("reach.json", {"functions": 10, "called": 8, "unknown": 1, "missing": ["no test calls A.One()"]})
            mistakes = put("mutations.json", {"mistakes": 2, "found": 1, "results": [{"name": "old one", "found": True, "detail": "A.Test"}, {"name": "other", "found": False, "detail": "no test noticed it"}]})
            out = os.path.join(temp, "summary.md")
            subprocess.run([sys.executable, os.path.join(ROOT, "Tools~", "Validation", "write_summary.py"), "--results", "", "--reach", reach, "--mutations", mistakes, "--out", out], check=True)
            with open(out, "r", encoding="utf-8") as handle:
                text = handle.read()
        for part in ("**8 of 10**", "no test calls A.One()", "**1 of 2**", "| old one | A.Test |", "**missed**: no test noticed it"):
            self.assertIn(part, text)


if __name__ == "__main__":
    unittest.main()
