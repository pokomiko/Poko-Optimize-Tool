#!/usr/bin/env python3
"""Proves that the tests find mistakes: puts old mistakes back, one at a time, and expects the named tests to fail.

The list is Tests~/mutations.json. Everything happens in copies in a temporary folder, the repository itself is never changed.
A mistake that no test notices fails this script, and so does one whose code is not in the source any more or does not compile.
"""

import argparse
import concurrent.futures
import glob
import json
import os
import queue
import shutil
import subprocess
import sys
import tempfile
import time

REPO_ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
PARTS = ["Editor", "Runtime", "Tests~", "Tools~", "docs~", "package.json", "CHANGELOG.md"]
SUITES = {
    "functional": ("Tests~/Functional/PokoOptimizedTool.FunctionalTests.csproj", ["Tests~/Functional"]),
    "offline": ("Tests~/Offline/PokoOptimizedTool.OfflineTests.csproj", ["Tests~/Offline", "Tests~/Regression"]),
}


def copy_repo(to):
    for part in PARTS:
        source, target = os.path.join(REPO_ROOT, part), os.path.join(to, part)
        if os.path.isdir(source):
            shutil.copytree(source, target, ignore=shutil.ignore_patterns("bin", "obj", "__pycache__"))
        else:
            shutil.copy2(source, target)


def read(path):
    with open(path, "r", encoding="utf-8", newline="") as handle:
        return handle.read()


def write(path, text):
    with open(path, "w", encoding="utf-8", newline="") as handle:
        handle.write(text)


def change(text, old, new):
    """Replaces the one place, whatever line ends the file has."""
    if "\r\n" in text:
        old, new = old.replace("\n", "\r\n"), new.replace("\n", "\r\n")
    if text.count(old) != 1:
        raise ValueError(f"the code to change was found {text.count(old)} times")
    return text.replace(old, new)


def suites_of(tests):
    """The suites in which one of these tests stands."""
    names = [t for t in tests.split("|") if t]
    found = []
    for suite, (_, folders) in SUITES.items():
        code = "".join(read(f) for d in folders for f in glob.glob(os.path.join(REPO_ROOT, d, "*.cs")))
        if any(n in code for n in names):
            found.append(suite)
    return found


def build(folder, suite):
    """Compiles a suite. Returns the command that runs it, or raises with what the compiler said."""
    project = SUITES[suite][0]
    out = os.path.join(folder, "out-" + suite)
    result = subprocess.run(["dotnet", "build", project, "-c", "Release", "-o", out, "--nologo", "-v", "q"], cwd=folder, capture_output=True, text=True, encoding="utf-8", errors="replace")
    if result.returncode != 0:
        raise ValueError("does not compile:\n" + "\n".join([l for l in result.stdout.splitlines() if "error" in l][:5]))
    return ["dotnet", "exec", os.path.join(out, os.path.basename(project).replace(".csproj", ".dll"))]


def run_suite(folder, suite, tests):
    """Returns the tests that failed."""
    run = subprocess.run(build(folder, suite) + ["--filter", tests], cwd=folder, capture_output=True, text=True, encoding="utf-8", errors="replace")
    if run.returncode not in (0, 1):
        raise ValueError(f"the {suite} tests ended with {run.returncode}: {run.stdout[-300:]}{run.stderr[-300:]}")
    return [l.strip().split("] ", 1)[-1] for l in run.stdout.splitlines() if l.startswith("  FAIL [")]


def failing_before(folder, items):
    """The named tests that fail without any mistake. Such a test would seem to find every mistake."""
    names = sorted({t for item in items for t in item["tests"].split("|") if t})
    return [f for suite in suites_of("|".join(names)) for f in run_suite(folder, suite, "|".join(names))]


def try_mutation(folder, item):
    """Returns (caught, what happened)."""
    originals = {}
    try:
        # the tool sometimes has two guards against the same mistake, then both have to go
        for edit in [item] + item.get("also", []):
            path = os.path.join(folder, edit["file"])
            text = read(path)
            originals.setdefault(path, text)
            write(path, change(text, edit["old"], edit["new"]))
        failed = []
        for suite in suites_of(item["tests"]):
            failed += run_suite(folder, suite, item["tests"])
        return bool(failed), ", ".join(failed) or "no test noticed it"
    except ValueError as problem:
        return False, str(problem)
    finally:
        for path, text in originals.items():
            write(path, text)


def main():
    parser = argparse.ArgumentParser(description="Put old mistakes back and expect the tests to fail")
    parser.add_argument("--list", default=os.path.join(REPO_ROOT, "Tests~", "mutations.json"))
    parser.add_argument("--only", default="", help="Only mistakes with this text in their name")
    parser.add_argument("--workers", type=int, default=max(1, min(4, (os.cpu_count() or 2) // 2)))
    parser.add_argument("--json", default=None, help="Write the results for the job summary")
    args = parser.parse_args()

    items = [m for m in json.loads(read(args.list)) if args.only.lower() in m["name"].lower()]
    if not items:
        print("error: no mistake with this name", file=sys.stderr)
        return 2
    started = time.time()
    results = []
    with tempfile.TemporaryDirectory(prefix="poko-mutations-", ignore_cleanup_errors=True) as temp:
        free = queue.Queue()
        for n in range(min(args.workers, len(items))):
            folder = os.path.join(temp, str(n))
            os.makedirs(folder)
            copy_repo(folder)
            free.put(folder)

        first = free.get()
        already = failing_before(first, items)
        free.put(first)
        if already:
            print("error: these tests fail without any mistake, so they prove nothing: " + ", ".join(already), file=sys.stderr)
            return 2

        def work(item):
            folder = free.get()
            try:
                return try_mutation(folder, item)
            finally:
                free.put(folder)

        with concurrent.futures.ThreadPoolExecutor(free.qsize()) as pool:
            for item, (caught, text) in zip(items, pool.map(work, items)):
                print(f"{'found  ' if caught else 'MISSED '} {item['name']}\n         {text}", flush=True)
                results.append({"name": item["name"], "found": caught, "detail": text})
    missed = [r for r in results if not r["found"]]
    print(f"\n{len(results) - len(missed)} of {len(results)} mistakes were found ({time.time() - started:.0f} s).")
    if args.json:
        os.makedirs(os.path.dirname(os.path.abspath(args.json)), exist_ok=True)
        write(args.json, json.dumps({"mistakes": len(results), "found": len(results) - len(missed), "results": results}, indent=2, ensure_ascii=False))
    return 1 if missed else 0


if __name__ == "__main__":
    sys.exit(main())
