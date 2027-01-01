# ApiCheck — Offline Assembly & API Compatibility Harness

Type-checks all **79** production C# source files of Poko Optimized Tool across all three
assembly definitions (`netstandard2.1`, C# 9.0) against minimal signature-only stubs for
Unity 2022.3 LTS, VRChat SDK Avatars 3.7+, and NDMF 1.8+, without installing Unity.

The `~` suffix keeps Unity from importing this folder or generating `.meta` files. It is
developer tooling only and is excluded from all release packages.

## Projects and Coverage

| Project | Assembly | Source Files | Stubs Provided |
|---|---|---:|---|
| `PokoApiCheck.Runtime.csproj` | `PokoOptimizedTool.Runtime` | **3 / 3** (`Runtime/*.cs`) | `UnityEngine`, `VRC.SDKBase` |
| `PokoApiCheck.Editor.csproj` | `PokoOptimizedTool.Editor` | **75 / 75** (`Editor/**/*.cs` excluding `Editor/Ndmf/`) | Runtime + `UnityEditor`, `VRC.SDKBase.Editor`, `VRC.SDK3A` |
| `PokoApiCheck.Ndmf.csproj` | `PokoOptimizedTool.Ndmf` (`POKO_NDMF`) | **1 / 1** (`Editor/Ndmf/PokoNdmfPlugin.cs`) | Runtime + Editor + `nadena.dev.ndmf` |

Total production `.cs` files checked: **79 / 79** (0 excluded).

Pure Unity-free code (`Editor/Textures/PokoStep.cs`) is additionally compiled with **zero stubs**
in `Tests~/Compatibility/PokoPureCore.NetStandard.csproj`.

## Commands

```bash
dotnet build Tests~/Compatibility/PokoPureCore.NetStandard.csproj -c Release
dotnet build Tools~/ApiCheck/PokoApiCheck.Runtime.csproj -c Release
dotnet build Tools~/ApiCheck/PokoApiCheck.Editor.csproj -c Release
dotnet build Tools~/ApiCheck/PokoApiCheck.Ndmf.csproj -c Release
```

## Stub Fidelity Rule

Every stubbed type and member in `Stubs/` must match the real public API of Unity 2022.3 LTS,
VRChat SDK Avatars 3.7+, or NDMF 1.8+ with the same namespace, type, and signature. Never add
invented members solely to silence a compiler error — an invented member turns a real Unity
compile failure into a silent offline pass.

Blocks in `#if !POKO_FUNCTIONAL` are always part of these checks. Only `Tests~/Functional/` defines
that symbol, to replace these types with working ones of the same signature.

## Scope & Limitations

A clean build here verifies:
- C# 9.0 syntax compatibility and `.NET Standard 2.1` BCL usage.
- Assembly definition boundaries (Runtime cannot reference Editor/NDMF; Editor cannot reference NDMF).
- Type-level compatibility with the mirrored public API surface in `Stubs/`.

It does **not** execute Unity code and does **not** verify:
- Real Unity Editor compilation (including Unity-generated code or shader compilation).
- Unity serialization, Undo/Redo, Prefab Mode, asset import, or Inspector layout.
- Live VRChat SDK build/upload validation or NDMF runtime pipeline execution.
- GPU rendering, texture compression quality, or visual output.
