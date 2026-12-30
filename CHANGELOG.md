# Changelog

Small changes and fixes raise the last number (1.0.0 to 1.0.1), many new functions raise the middle one (1.0.0 to 1.1.0). The number is shown at the top right of the window.

## 1.1.2 - 2026-12-31

**What's Changed**

- Fixed: a matcap that several materials blur by different amounts became one texture for each amount, so the avatar could have more textures after optimizing than before. These materials now share one texture and look the same.
- Fixed: the dots in version numbers and other numbers, such as 1.1.2 or 2.83, were hard to see. They are larger now.

## 1.1.1 - 2026-12-30

**What's Changed**

- New: the window tells you when there is a newer version, with its number and how to update. It reads the public version list of this tool on GitHub at most once a day, and sends nothing about you, your project or your avatar. This works for updates after 1.1.1.
- New: find objects and textures by name in **Excluded objects and textures**. Press **+** to add what is selected in the Hierarchy or Project window, also several at once.
- Changed: Traditional Chinese uses the same round font as Simplified Chinese.

## 1.1.0 - 2026-12-30

Published as 1.6.13 at first.

**What's Changed**

- New: a red box when **VRCFury** would stop the upload or break face tracking. It lists the objects by name: a **Full Controller** with an empty field or a missing file, and the **Blendshape Optimizer** when VRCFury is newer than 1.1499, because it can then delete shapes such as `vrc.v_sil` that tools like **FermataFT** need. Click a name to select the object, hover over it to see what to do.
- New: a yellow note when **d4rkAvatarOptimizer**, **LAC: Avatar Compressor** or **AAO: Avatar Optimizer** is on the avatar. It lists what is left to each of them, and says that the numbers shown are not the final ones.
- New: the window is also available in Traditional Chinese.
- Changed: the buttons are light pastel blue. Buttons that remove something stay red.
- Faster: **Create Clone**, **Optimize outfit**, the benchmark and the upload take much less time. On a test avatar with 12 outfits and the preset High, the first run went from 122 to 71 seconds, and a repeated one from about 45 to 10 seconds.
- Faster: finished textures are kept in the `Library` folder of the project (at most 512 MB) and used again while nothing about them has changed.
- Less memory: large pictures are held one at a time. Repeated work needs about 300 MB at its peak instead of 700 to 1000 MB.
- Improved: what the tool has already found out about your textures is kept when the tool is updated.
- Fixed: the upload stopped with "stopped after ... s" on avatars with a very large FX animator. When the work on the animator takes too much time or memory, only that part is left out now and the upload goes on.
- Fixed: the upload stopped on avatars with **Avatar Pose System** ("targetTransform") or **VirtualLens2** ("VirtualLensOrigin is not found"). Objects of other setup tools now stay as they are, and the report lists them.
- Fixed: things that hang on a bone by a short path (Modular Avatar **Bone Proxy**, VRCFury **Armature Link**) could end up in the wrong place.
- Fixed: when two objects side by side had the same name, the PhysBones of the second one stopped when the first one was hidden.
- Fixed: an object that takes the place of another one with **MA Replace Object** did not always follow the switches of the old object.
- Fixed: a mesh without bones that has a **Bone Proxy** or **World Fixed Object** on it could disappear together with the outfit it was in.
- Fixed: in an animator that mixes layers with and without **Write Defaults**, merging layers could change what a value goes back to.
- Fixed: **Revert** left files in `Generated`.
- Fixed: creating a clone also saved other files of the project that you had changed but not saved yet.
- Fixed: the benchmark always showed 0 for the GPU in Unity 2022.3.
- Fixed: red errors about "Crunch compressed textures" in the Console of Unity 2022.3.
- Fixed: with the tool in Thai, some tone marks and vowels were missing, and some words could stop the window from drawing.

## 1.0.0 - 2026-12-29

First public release. Published as 1.6.4 at first.

**What's in it**

- Two ways to use it: **Create Clone Avatar**, or a component with **Apply on Upload**. The original avatar is never changed, and **Revert** takes everything back.
- Presets Low, Medium (Recommend) and High. Every option can also be switched by itself.
- Merges the meshes of an outfit, material slots, equal materials, bones, PhysBones and toggle layers, and removes unused Blendshapes, bones, colliders, objects and FX layers.
- Atlases and smaller textures for lilToon, Poiyomi, NonToon, UTS2, Standard, VRChat Mobile and Unlit. The look is compared before and after, and a merge that looks different is taken back.
- **Outfit** optimizes a single outfit, from the avatar or from a `.prefab` file.
- **Result**, **Benchmark**, **Performance Rank** and **Recommended** show what became lighter.
- Made for Modular Avatar and NDMF. Also works together with VRCFury, d4rkAvatarOptimizer, AAO: Avatar Optimizer, Avatar Compressor and PCSS4VRC.
- Languages: English, Japanese, Thai, Korean and Simplified Chinese.
