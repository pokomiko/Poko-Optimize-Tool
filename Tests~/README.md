# Offline Tests (`Tests~/`)

This directory is hidden from Unity's AssetDatabase because of the trailing `~`.
Nothing in `Tests~/` is imported by Unity or included in release `.zip` or
`.unitypackage` archives.

## Layout

- `Offline/`
  - `PokoOptimizedTool.OfflineTests.csproj` — standalone `.NET 8` test runner (zero NuGet packages) that links 34 production C# files directly from `Runtime/` and `Editor/` (31 directly exercised by tests; 3 transitive compile dependencies: `PokoParameters.cs`, `PokoRanks.cs`, `PokoMoreShaders.cs`).
  - `TestFramework.cs` — minimal attribute-based runner (`[Test]`, `[TestGroup]`, `[Skip]`, JSON and JUnit XML reporting, nonzero exit on failures or zero discovered/matched tests).
  - `UnityMathRuntime.cs` — minimal Unity data-holder shells so production code runs outside Unity.
  - `*Tests.cs` — unit and safety suites for settings/presets, texture math, PNG/UnityFS binary parsing, core utilities, and package metadata.
  - `test_vpm_listing.py` — Python `unittest` suite covering VPM `index.json` merging, minimal diffs, conflict rejection, local bare-repo Git concurrent push retries, localhost HTTP live verification, mocked GitHub Pages build API states, idempotent release creation/reuse, and release recovery.
- `Functional/` — runs the real optimizer on small avatars that only exist in memory (see below).
- `Shared/`
  - `UnityMath.cs` — math, IEC sRGB, `Hash128`, leak-tracking `NativeArray<T>` and `GraphicsFormatUtility`, used by both C# suites.
- `Regression/`
  - `RegressionTests.cs` — executable regressions mapped to historical `CHANGELOG.md` fixes (`v1.1.0`–`v1.2.2`), plus isolated `[Skip]` cases for any discovered production bugs that should be fixed in separate PRs.
  - `Fixtures/FixtureBuilder.cs` — deterministic synthetic PNG (all 5 scanline filters) and UnityFS/LZ4 fixture generator.
- `Compatibility/`
  - `PokoPureCore.NetStandard.csproj` — pure `netstandard2.1` build (zero stubs) verifying `Editor/Textures/PokoStep.cs` stays engine-independent.

## Running Tests

```bash
# Run all C# offline and regression tests
dotnet run --project Tests~/Offline/PokoOptimizedTool.OfflineTests.csproj -c Release -- \
  --json test-results/offline-tests.json \
  --junit test-results/offline-tests.xml

# List tests, run one group, or filter by substring
dotnet run --project Tests~/Offline/PokoOptimizedTool.OfflineTests.csproj -c Release -- --list
dotnet run --project Tests~/Offline/PokoOptimizedTool.OfflineTests.csproj -c Release -- --group Regression
dotnet run --project Tests~/Offline/PokoOptimizedTool.OfflineTests.csproj -c Release -- --filter PokoStep

# Run the functional tests (same options)
dotnet run --project Tests~/Functional/PokoOptimizedTool.FunctionalTests.csproj -c Release -- \
  --json test-results/functional-tests.json \
  --junit test-results/functional-tests.xml

# Run Python VPM listing and release automation tests
python3 Tests~/Offline/test_vpm_listing.py --json test-results/vpm-tests.json
```

## Functional Tests (`Functional/`)

`PokoOptimizedTool.FunctionalTests.csproj` compiles all of `Runtime/` and `Editor/` (without the optional NDMF plugin) and calls `PokoOptimizer.Outfit()` and `PokoOptimizer.Baked()`, the two stages of a real upload. There is at least one test for every field of `PokoOptions`; `EveryOptionHasATest` fails when a new option has none.

- `UnityRuntime.cs`, `EditorRuntime.cs`, `VrcRuntime.cs` — a small Unity in memory: scene objects, meshes, materials, serialized objects, animation clips, animator controllers and PhysBones. Everything else comes from `Tools~/ApiCheck/Stubs/` and throws `NotSupportedException`.
- `AvatarBuilder.cs` — `TestAvatar` builds an avatar and runs the optimizer. Every run also checks that
  - no mesh, material, clip or controller of the project was changed, and
  - the avatar looks the same: the same triangles at the same places with the same materials, with a moved body and for every combination of toggles in `Looks`.
- `*Tests.cs` — the tests.

Limits:

- There is no graphics card. `PackTextures`, `CompactFormats`, `FitTextures` and `ShrinkTextures` are only tested for stepping back without one, and the before/after pictures (`CheckLook`) are off.
- This is not Unity. The runtime follows Unity's documented behavior, and `VrcRuntime.cs` approximates how the closed VRChat SDK reads PhysBone curves. Test a release in Unity as well.

To add a test, build a `TestAvatar`, call `Outfit("SomeOption")` or `Baked("SomeOption")`, and check what is left. When production code starts to use another Unity type, exclude it from the stubs with `#if !POKO_FUNCTIONAL` and implement it here with the same signatures.

`MeshTests.LeavesAccessoriesBelowRootBone` records present behavior that may not be intended: a static accessory that hangs on the skeleton is not merged by `MergeStaticMeshes`, because `PokoUsage` counts the root bone of a mesh as a reference.

## Adding a Regression Test

1. Identify the real production C# file in `Runtime/` or `Editor/`. If it is not yet linked in `Tests~/Offline/PokoOptimizedTool.OfflineTests.csproj`, add a `<Compile Include="../../..." Link="..." />` entry instead of copying the code.
2. Add a `public static void` method decorated with `[Test("...")]` in `Tests~/Regression/RegressionTests.cs` (or the matching file in `Tests~/Offline/`).
3. Assert against independently established invariants, historical bug inputs, or deterministic fixtures from `FixtureBuilder.cs` — do not mirror the implementation formula as the expected value.
4. Keep tests free of Unity Editor APIs, local avatar assets, and network calls.
5. Re-run `python3 Tools~/Validation/run_all.py`.

## Known Isolated Test

`RegressionTests.KnownBug_ThaiTallConsonantWithLowerVowel` is intentionally marked `[Skip]` because it reproduces a pre-existing bug in `Editor/UI/PokoThai.cs:42-48` where lower vowels (`U+0E38`–`U+0E3A`) overwrite the tracked base letter before checking `Tall(letter)` for a following tone mark (affecting words like `"ปุ่ม"` and `"ฝุ่น"`). Production code is unchanged in this infrastructure contribution; removing `[Skip]` immediately reproduces the failure for a follow-up bug-fix PR.
