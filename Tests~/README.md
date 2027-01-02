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
  - `BugListTests.cs` — compares `docs~/BUGS.md` with the changelog and with the tests.
  - `Processes.cs`, `Reach.cs` — `--parallel` shares the tests between processes, `--reach` writes which functions of the tool were called.
  - `test_validation_scripts.py` — tests of `check_reach.py`, `run_mutations.py` and the job summary.
  - `test_vpm_listing.py` — Python `unittest` suite covering VPM `index.json` merging, minimal diffs, conflict rejection, local bare-repo Git concurrent push retries, localhost HTTP live verification, mocked GitHub Pages build API states, idempotent release creation/reuse, and release recovery.
- `Functional/` — runs the real optimizer on small avatars that only exist in memory (see below).
- `Shared/`
  - `UnityMath.cs` — math, IEC sRGB, `Hash128`, leak-tracking `NativeArray<T>` and `GraphicsFormatUtility`, used by both C# suites.
- `Regression/`
  - `RegressionTests.cs` — executable regressions mapped to historical `CHANGELOG.md` fixes (`v1.1.0`–`v1.2.2`), plus isolated `[Skip]` cases for any discovered production bugs that should be fixed in separate PRs (none at the moment).
  - `Fixtures/FixtureBuilder.cs` — deterministic synthetic PNG (all 5 scanline filters) and UnityFS/LZ4 fixture generator.
- `mutations.json` — old mistakes that `run_mutations.py` puts back to see whether the tests still find them.
- `not-called.txt` — functions that no test calls, each with the reason.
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
  --parallel 0 \
  --json test-results/functional-tests.json \
  --junit test-results/functional-tests.xml

# Only the first quarter of them, as one of the jobs of CI does
dotnet run --project Tests~/Functional/PokoOptimizedTool.FunctionalTests.csproj -c Release -- --parallel 0 --shard 1/4

# Show every error with its place, also those that the tool catches
dotnet run --project Tests~/Functional/PokoOptimizedTool.FunctionalTests.csproj -c Release -- --filter AtlasTests.KeepsPalettes --trace

# Run Python VPM listing and release automation tests
python3 Tests~/Offline/test_vpm_listing.py --json test-results/vpm-tests.json
```

## Functional Tests (`Functional/`)

`PokoOptimizedTool.FunctionalTests.csproj` compiles all of `Runtime/` and `Editor/` (without the optional NDMF plugin) and calls `PokoOptimizer.Outfit()` and `PokoOptimizer.Baked()`, the two stages of a real upload. There is at least one test for every field of `PokoOptions`; `EveryOptionHasATest` fails when a new option has none. `GapTests.cs` holds savings that used to be missed, with the cases in which they must not be made.

- `UnityRuntime.cs`, `EditorRuntime.cs`, `VrcRuntime.cs` — a small Unity in memory: scene objects, meshes, materials, serialized objects, animation clips, animator controllers, PhysBones, Undo, prefabs, settings of the editor and the SDK window. Everything else comes from `Tools~/ApiCheck/Stubs/` and throws `NotSupportedException`.
- `GraphicsRuntime.cs` — a graphics card: textures with real pixels and mip levels, the block formats (real DXT1, DXT5, BC4 and BC5, imitations of BC7 and ASTC), PNG files, and the passes of `Editor/Textures/PokoTexture.shader` in C#. `GraphicsTests` compares it with `Fixtures/graphics-card.txt`, which the real graphics card of Unity 2022.3.22f1 wrote with the same cases (`GraphicsCases.cs`).
- `CameraRuntime.cs` — draws meshes with the main parts of lilToon and Poiyomi, for the pictures before and after.
- `GuiRuntime.cs` — the window without a screen: it collects the texts and buttons, can click and drag, and complains about the same frames as Unity.
- `AvatarBuilder.cs` — `TestAvatar` builds an avatar and runs the optimizer. Every run also checks that
  - no mesh, material, clip or controller of the project was changed, and
  - the avatar looks the same: the same triangles at the same places with the same materials, with a moved body and for every combination of toggles in `Looks`.
- `Studio.cs` — a `TestAvatar` with pictures on its clothes. Every run also compares the color of all surfaces, from near and from further away.

| File | What it tests |
|---|---|
| `AtlasTests`, `SizeTests`, `TextureTests`, `MaterialTests` | packing, sizes, formats, edges of cutouts, blurred matcaps, the cache |
| `ShaderTests`, `ShaderTableTests`, `Wave4ShaderTests` | what is known about Standard, VRChat Mobile, Unlit, UTS2, NonToon, Poiyomi and lilToon |
| `MeshTests`, `BoneTests`, `StepTests`, `AvatarTests`, `GapTests`, `SavingsTests`, `Wave4*Tests` | every option of the optimizer, and what has to stay |
| `ForeignTests`, `Wave4ForeignTests` | Modular Avatar, VRCFury, lilycalInventory, TexTransTool and other optimizers |
| `CloneTests`, `SafetyTests` | clones, single outfits, uploads, files, Undo; the original avatar never changes |
| `WindowTests`, `PanelTests`, `InfoTests` | every view in every language, every button, the benchmark, hints, ranks, limits and the report |
| `HistoryTests`, `../Regression` | mistakes of earlier versions, see [docs~/BUGS.md](../docs~/BUGS.md) |
| `RareTests` | cases that few avatars have |
| `ParameterTests` | which parameters can become part of a blend tree: puppets, drivers, contacts, PhysBones, animations, normal values |
| `RandomTests` | random avatars, clothes, toggles and pictures; the same seed always makes the same avatar |

### Random avatars

CI makes about 360 of them, always the same ones. `POKO_SEEDS=20` makes 20 times as many, `POKO_SEED=5000` begins with another number. A failure names its seed; this makes only that avatar again:

```bash
POKO_SEED=1139 POKO_SEEDS=0 dotnet run --project Tests~/Functional/PokoOptimizedTool.FunctionalTests.csproj -c Release -- --filter RandomTests.Pictures4
```

When the tool was wrong, build the smallest avatar that shows it, as a test of its own, and keep that one.

### Is every function tested?

`--reach` writes which functions of the tool were called. `Tools~/Validation/check_reach.py` fails when one was not called by any test and does not stand in `not-called.txt` with a reason.

### Would the tests notice a mistake?

`python3 Tools~/Validation/run_mutations.py` puts the mistakes in `mutations.json` back into a copy of the code, one at a time, and fails when the named tests still pass. `--only 1.2.5` runs some of them. When the code around a mistake has changed, `test_validation_scripts.py` fails in CI and the entry has to follow.

Limits:

- This is not Unity. The runtime follows Unity's documented behavior and what was tried out in Unity 2022.3.22f1. `VrcRuntime.cs` approximates how the closed VRChat SDK reads PhysBone curves and counts an avatar.
- Shaders are only drawn as far as the tests need it: main color, second color, masks, glow, cutout. Light, fur and outlines are not drawn.
- The NDMF plugin is only compiled, not run.
- Test a release in Unity as well.

To add a test, build a `TestAvatar`, call `Outfit("SomeOption")` or `Baked("SomeOption")`, and check what is left. When production code starts to use another Unity type, exclude it from the stubs with `#if !POKO_FUNCTIONAL` and implement it here with the same signatures.

## Adding a Regression Test

1. Identify the real production C# file in `Runtime/` or `Editor/`. If it is not yet linked in `Tests~/Offline/PokoOptimizedTool.OfflineTests.csproj`, add a `<Compile Include="../../..." Link="..." />` entry instead of copying the code.
2. Add a `public static void` method decorated with `[Test("...")]` in `Tests~/Regression/RegressionTests.cs` (or the matching file in `Tests~/Offline/`).
3. Assert against independently established invariants, historical bug inputs, or deterministic fixtures from `FixtureBuilder.cs` — do not mirror the implementation formula as the expected value.
4. Keep tests free of Unity Editor APIs, local avatar assets, and network calls.
5. Add the row to `docs~/BUGS.md`, and the mistake itself to `Tests~/mutations.json` when it is one short piece of code.
6. Re-run `python3 Tools~/Validation/run_all.py`.
