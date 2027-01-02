#!/usr/bin/env python3
"""Tests of the scripts that judge the tests: check_reach.py, run_mutations.py and the new parts of write_summary.py."""

import json
import os
import subprocess
import sys
import tempfile
import unittest

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(ROOT, "Tools~", "Validation"))

import check_reach  # noqa: E402
import run_mutations  # noqa: E402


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
                self.assertTrue(run_mutations.suites_of(item["tests"]), "no test has one of these names")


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
