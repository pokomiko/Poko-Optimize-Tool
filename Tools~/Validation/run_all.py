#!/usr/bin/env python3
"""Single-command local verification runner for Poko Optimized Tool (no Unity required)."""

import argparse
import os
import subprocess
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
REPO_ROOT = os.path.dirname(os.path.dirname(SCRIPT_DIR))


def run_step(label, cmd, cwd):
    print(f"\n==> {label}")
    print("    " + " ".join(cmd))
    result = subprocess.run(cmd, cwd=cwd)
    if result.returncode != 0:
        print(f"FAILED: {label} (exit {result.returncode})", file=sys.stderr)
        return False
    return True


def main():
    parser = argparse.ArgumentParser(description="Run all offline validation, builds, tests, and optional packaging")
    parser.add_argument("--build-packages", action="store_true", help="Also build and verify dist/ packages")
    parser.add_argument("--out-dir", default="dist", help="Package output directory when --build-packages is set")
    parser.add_argument("--results-dir", default="test-results", help="Test results output directory")
    parser.add_argument("--mutations", action="store_true", help="Also put old mistakes back and expect the tests to fail (some minutes)")
    parser.add_argument("--no-restore", action="store_true", help="Pass --no-restore to dotnet commands")
    args = parser.parse_args()

    py = sys.executable
    nr = ["--no-restore"] if args.no_restore else []
    results_dir = os.path.join(REPO_ROOT, args.results_dir)
    os.makedirs(results_dir, exist_ok=True)

    steps = [
        ("Package metadata & assembly validation", [py, "Tools~/Validation/validate_package.py", "--repo", "."]),
        ("Pure netstandard2.1 compatibility build", ["dotnet", "build", "Tests~/Compatibility/PokoPureCore.NetStandard.csproj", "-c", "Release", *nr]),
        ("API check: Runtime assembly", ["dotnet", "build", "Tools~/ApiCheck/PokoApiCheck.Runtime.csproj", "-c", "Release", *nr]),
        ("API check: Editor assembly", ["dotnet", "build", "Tools~/ApiCheck/PokoApiCheck.Editor.csproj", "-c", "Release", *nr]),
        ("API check: NDMF assembly", ["dotnet", "build", "Tools~/ApiCheck/PokoApiCheck.Ndmf.csproj", "-c", "Release", *nr]),
        (
            "Offline & regression test suite",
            [
                "dotnet", "run", "--project", "Tests~/Offline/PokoOptimizedTool.OfflineTests.csproj",
                "-c", "Release", *nr, "--",
                "--json", os.path.join(args.results_dir, "offline-tests.json"),
                "--junit", os.path.join(args.results_dir, "offline-tests.xml"),
                "--reach", os.path.join(args.results_dir, "offline-reach.txt"),
            ],
        ),
        (
            "Functional test suite",
            [
                "dotnet", "run", "--project", "Tests~/Functional/PokoOptimizedTool.FunctionalTests.csproj",
                "-c", "Release", *nr, "--",
                "--parallel", "0",
                "--json", os.path.join(args.results_dir, "functional-tests.json"),
                "--junit", os.path.join(args.results_dir, "functional-tests.xml"),
                "--reach", os.path.join(args.results_dir, "functional-reach.txt"),
            ],
        ),
        (
            "Every function is called by a test",
            [
                py, "Tools~/Validation/check_reach.py",
                "--reach", os.path.join(args.results_dir, "offline-reach.txt"),
                "--reach", os.path.join(args.results_dir, "functional-reach.txt"),
                "--json", os.path.join(args.results_dir, "reach.json"),
            ],
        ),
        (
            "VPM listing & release automation tests",
            [
                py, "Tests~/Offline/test_vpm_listing.py",
                "--json", os.path.join(args.results_dir, "vpm-tests.json"),
            ],
        ),
        ("Tests of the validation scripts", [py, "Tests~/Offline/test_validation_scripts.py"]),
    ]

    if args.mutations:
        steps.append(("Old mistakes are found again", [py, "Tools~/Validation/run_mutations.py", "--json", os.path.join(args.results_dir, "mutations.json")]))

    if args.build_packages:
        steps.append(("Build and validate release packages", [py, "Tools~/Build/build_packages.py", "--repo", ".", "--out-dir", args.out_dir]))

    for label, cmd in steps:
        if not run_step(label, cmd, REPO_ROOT):
            return 1

    print("\nALL OFFLINE CHECKS PASSED.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
