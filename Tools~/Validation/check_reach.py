#!/usr/bin/env python3
"""Checks that every function of the tool is called by at least one C# test, or stands in Tests~/not-called.txt with a reason.

Reads what the two test programs write with --reach: "1 name" for a function that was called, "0 name" for one that was not,
and "? name" for one with a type parameter, which .NET can not be asked about.
"""

import argparse
import json
import os
import re
import sys

# the compiler writes these for functions with "yield"; what they do is counted in the function itself
ITERATOR = re.compile(r">d__\d+")


def read_reach(paths):
    found = {}
    for path in paths:
        with open(path, "r", encoding="utf-8-sig") as handle:
            for line in handle:
                line = line.rstrip("\r\n")
                if len(line) < 3 or ITERATOR.search(line):
                    continue
                mark, name = line[0], line[2:]
                # one suite is enough
                if mark == "1" or name not in found:
                    found[name] = mark
    return found


def read_list(path):
    reasons = {}
    with open(path, "r", encoding="utf-8-sig") as handle:
        for number, line in enumerate(handle, 1):
            line = line.strip()
            if not line or line.startswith("#"):
                continue
            name, _, reason = line.partition(" | ")
            if len(reason.strip()) < 10:
                raise ValueError(f"{path}:{number}: no reason for {name}")
            reasons[name.strip()] = reason.strip()
    return reasons


def check(found, reasons):
    """Returns (errors, notes)."""
    errors = [f"no test calls {n}" for n, mark in sorted(found.items()) if mark == "0" and n not in reasons]
    errors += [f"{n} is in the list but not in the tool any more" for n in sorted(reasons) if n not in found]
    notes = [f"{n} is called now, so it can leave the list" for n in sorted(reasons) if found.get(n) == "1"]
    return errors, notes


def main():
    parser = argparse.ArgumentParser(description="Check that every function is called by a test")
    parser.add_argument("--reach", action="append", required=True, help="File written by --reach; can be given several times")
    parser.add_argument("--list", default="Tests~/not-called.txt", help="Functions without a test, with the reason")
    parser.add_argument("--json", default=None, help="Write the numbers for the job summary")
    args = parser.parse_args()

    found = read_reach(args.reach)
    called = sum(mark == "1" for mark in found.values())
    unknown = sum(mark == "?" for mark in found.values())
    if called < 1000:
        print(f"error: only {called} functions were called. Did both suites run without --filter?", file=sys.stderr)
        return 2
    errors, notes = check(found, read_list(args.list))
    print(f"{called} of {len(found)} functions are called by tests, {unknown} have a type parameter and can not be asked.")
    for text in notes:
        print("note: " + text)
    for text in errors:
        print("error: " + text, file=sys.stderr)
    if args.json:
        os.makedirs(os.path.dirname(os.path.abspath(args.json)), exist_ok=True)
        with open(args.json, "w", encoding="utf-8", newline="\n") as handle:
            json.dump({"functions": len(found), "called": called, "unknown": unknown, "missing": errors}, handle, indent=2)
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
