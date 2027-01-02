# Offline Testing and Compatibility Checks

This repository includes offline checks that run on standard Ubuntu GitHub-hosted
runners and local developer machines without Unity Editor, a Unity license, VRChat
SDK downloads, or avatar assets.

## Prerequisites

- `.NET 8 SDK` (`8.0.x`)
- `Python 3.11+` (standard library only; no `pip install` needed)
- `git`

## Single-Command Local Runner

```bash
# Metadata validation, netstandard2.1 build, 3-assembly API checks, C# offline and functional tests, and Python VPM tests
python3 Tools~/Validation/run_all.py

# Include deterministic VPM ZIP + .unitypackage build and archive verification into dist/
python3 Tools~/Validation/run_all.py --build-packages
```

```bash
# Also put old mistakes back and expect the tests to fail (some minutes)
python3 Tools~/Validation/run_all.py --mutations
```

Useful standalone commands:

```bash
python3 Tools~/Validation/validate_package.py --repo .
dotnet build Tests~/Compatibility/PokoPureCore.NetStandard.csproj -c Release
dotnet build Tools~/ApiCheck/PokoApiCheck.Runtime.csproj -c Release
dotnet build Tools~/ApiCheck/PokoApiCheck.Editor.csproj -c Release
dotnet build Tools~/ApiCheck/PokoApiCheck.Ndmf.csproj -c Release
dotnet run --project Tests~/Offline/PokoOptimizedTool.OfflineTests.csproj -c Release -- --group Regression
dotnet run --project Tests~/Functional/PokoOptimizedTool.FunctionalTests.csproj -c Release
python3 Tests~/Offline/test_vpm_listing.py
python3 Tests~/Offline/test_validation_scripts.py
```

## What Offline Checks Cover

1. **Package metadata and assembly boundaries** (`Tools~/Validation/validate_package.py`)
   - `package.json` identifier, SemVer version, required fields, optional NDMF non-dependency.
   - Consistency between `package.json`, `Editor/Core/PokoInfo.cs` (`PokoInfo.Version`), and `CHANGELOG.md`.
   - All three `.asmdef` files (`Runtime`, `Editor`, `Ndmf`) and strict `Runtime` isolation from `UnityEditor`/`nadena.dev.ndmf`.
   - `.meta` parity, valid GUIDs, zero orphan `.meta` files, zero duplicate GUIDs, and collision checks against the `.unitypackage` root GUID.
2. **Compilation coverage (79 / 79 production `.cs` files)**
   - Pure `netstandard2.1` (zero stubs): `Editor/Textures/PokoStep.cs`.
   - `PokoApiCheck.Runtime` (`Tools~/ApiCheck/`): 3 / 3 `Runtime/*.cs` files against minimal `UnityEngine` + `VRC.SDKBase` stubs.
   - `PokoApiCheck.Editor`: 75 / 75 `Editor/**/*.cs` files (excluding `Editor/Ndmf/`) against minimal `UnityEngine`, `UnityEditor`, `VRC.SDKBase`, and `VRC.SDK3A` stubs.
   - `PokoApiCheck.Ndmf` (`POKO_NDMF`): 1 / 1 `Editor/Ndmf/PokoNdmfPlugin.cs` against minimal `nadena.dev.ndmf` stubs.
3. **Executable C# offline and regression tests** (`Tests~/Offline/`, `Tests~/Regression/`)
   - Links 34 / 79 production `.cs` files directly (no copied algorithms): 31 directly exercised by behavioral tests and 3 linked as transitive compile dependencies (`PokoParameters.cs`, `PokoRanks.cs`, `PokoMoreShaders.cs`).
   - Covers settings and presets (`Default`, `Low`, `Medium`, `High`, cloning, `KeepMmd`), texture sizing/aspect/mipmap/memory/color/block-format math, PNG filter decoding and UnityFS parsing, localization completeness across all 6 languages, resource limits, cache persistence/corruption recovery, report rollback, path normalization, BlendShape clamping, relative animation suffix matching, thin/point UV quad generation, and legacy folder migration.
4. **Functional tests of the optimizer** (`Tests~/Functional/`)
   - Runs the real `PokoOptimizer` with every production file except the NDMF plugin on avatars built in memory, with at least one test for every `PokoOptions` field, all presets, exclusions, `KeepMmd` and the recovery from a failed step.
   - After every run it compares all visible triangles (posed, and for each toggle) and checks that no asset of the project was changed.
   - Packs, shrinks and compresses textures with real pixels on an imitated graphics card, which is compared with numbers of a real one, and checks that the surfaces keep their colors.
   - Draws the whole window in every language, clicks every button, makes clones and single outfits, runs uploads without NDMF and the benchmark.
   - Makes random avatars with fixed seeds. See `Tests~/README.md` for all of this and for the limits.
5. **VPM listing and release automation tests** (`Tests~/Offline/test_vpm_listing.py`)
   - Exercises `index.json` updates against a local copy of `upstream/gh-pages:index.json` (with a synthetic fallback for shallow clones).
   - Verifies minimal raw JSON diffs, historical version/checksum preservation, unknown metadata and unrelated packages, SemVer out-of-order insertion, idempotent reruns, conflict rejection, invalid inputs, local bare-repo concurrent push retries, localhost HTTP stale/retry/corruption checks, mocked GitHub Pages build API states, idempotent release handling, and release recovery.

6. **Checks of the tests themselves**
   - `docs~/BUGS.md` lists every fix of the changelog with its test. `BugListTests` fails when a fix is missing there or a named test does not exist.
   - `Tools~/Validation/check_reach.py` fails when a function of the tool is called by no test and has no reason in `Tests~/not-called.txt`.
   - `Tools~/Validation/run_mutations.py` puts old mistakes back and fails when no test notices them.

## Deep Tests

`.github/workflows/deep-tests.yml` runs once a week and by hand (**Actions -> Deep tests -> Run workflow**). It makes 40 times as many random avatars as CI, with other numbers in every run, and puts all old mistakes back. A failure of it does not block a release, but it is a mistake in the tool or in the tests: run the seed it names again as described in `Tests~/README.md`.

## What Offline Checks Do Not Replace

Offline checks verify pure C# behavior, the optimizer on an in-memory stand-in for Unity,
archive/metadata invariants, and compilation against minimal API stubs. They **do not** verify:

- Real Unity Editor compilation against official Unity 2022.3 assemblies.
- The real behavior of Unity where the imitation differs from it, shader compilation, and how the window looks.
- Real VRChat SDK avatar validation, upload hooks, PhysBone behavior, or Quest build limits inside Unity.
- Real Modular Avatar, VRCFury, or NDMF pass execution and visual output.
- How the real shaders draw the avatar.

When updating Unity, VRChat SDK, or NDMF APIs in production code, update only the
minimal matching signatures in `Tools~/ApiCheck/Stubs/` (see `Tools~/ApiCheck/README.md`)
and keep stubs free of fake runtime behavior. Working replacements for the functional tests
belong in `Tests~/Functional/`.

## Interpreting CI Summaries

Every CI run writes a GitHub Actions Job Summary and uploads `test-results/` for 14 days:

- **Functions called by tests**, and the ones without a test if there are any.
- **Discovered / Passed / Failed / Skipped / Filtered** counts for the C# and Python suites.
- Package build smoke test artifact table with exact byte sizes and SHA-256 checksums.
- A non-zero exit code is returned on any failure or when zero tests are discovered or matched by a filter.
