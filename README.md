<p align="center">
  <img src="Icon.png" width="128" alt="Poko Optimized Tool icon">
</p>

<h1 align="center">Poko Optimized Tool</h1>

<p align="center">
  <a href="LICENSE.txt"><img src="https://img.shields.io/badge/License-MIT-A9D8F5?style=flat&amp;labelColor=5B6B8C" alt="License: MIT"></a>
  <a href="../../releases/latest"><img src="https://img.shields.io/github/v/release/pokomiko/Poko-Optimize-Tool?label=release&amp;color=CDB9F2&amp;style=flat&amp;labelColor=5B6B8C" alt="Latest release"></a>
  <a href="../../releases/latest"><img src="https://img.shields.io/github/downloads/pokomiko/Poko-Optimize-Tool/latest/total?label=downloads%40latest&amp;color=F9C2DA&amp;style=flat&amp;labelColor=5B6B8C" alt="Downloads of the latest release"></a>
  <a href="../../releases"><img src="https://img.shields.io/github/downloads/pokomiko/Poko-Optimize-Tool/total?label=downloads%40total&amp;color=A9D8F5&amp;style=flat&amp;labelColor=5B6B8C" alt="Downloads of all releases"></a>
  <a href="#requirements"><img src="https://img.shields.io/badge/Unity-2022.3%2B-CDB9F2?style=flat&amp;labelColor=5B6B8C" alt="Unity 2022.3 or newer"></a>
  <a href="https://pokomiko.github.io/Poko-Optimize-Tool/"><img src="https://img.shields.io/badge/VCC-Add-F9C2DA?style=flat&amp;labelColor=5B6B8C" alt="Add to VCC"></a>
</p>

<p align="center">
  <b>Same quality, better performance.</b><br>
  Makes VRChat avatars lighter inside Unity. Your original avatar and its files are never changed.
</p>

<p align="center">
  <a href="#concept">Concept</a> ·
  <a href="#preview">Preview</a> ·
  <a href="#what-makes-the-avatar-heavy">File size</a> ·
  <a href="#simple-and-advanced">Simple and Advanced</a> ·
  <a href="#quest-support">Quest</a> ·
  <a href="https://pokomiko.github.io/Poko-Optimize-Tool/">Add to VCC</a> ·
  <a href="../../releases/latest">Download</a> ·
  <a href="CHANGELOG.md">Changelog</a> ·
  <a href="LICENSE.txt">MIT License</a>
</p>

<p align="center">
  <a href="https://pokomiko.github.io/Poko-Optimize-Tool/video/promo.mp4"><img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/promo.webp" width="720" alt="Promo video: an avatar with many outfits becomes lighter and looks the same"></a><br>
  <a href="https://pokomiko.github.io/Poko-Optimize-Tool/video/promo.mp4">Watch the video with sound (45 seconds)</a>
</p>

---

Poko Optimized Tool merges meshes, materials, textures, PhysBones and FX layers, and removes what nothing uses. You choose a preset, press one button, and see what became lighter. It is made for avatars with many outfits, and works best with Modular Avatar.

## Concept

> **Same quality, better performance.**

This is the reason the tool was made. A lighter avatar should not have to look worse, so every step follows the same idea:

- **The look comes first.** Your avatar should look and move as it did before. Triangles are not reduced, and a merge that looks different is taken back.
- **Remove the waste, not the detail.** The tool saves on what nobody sees: separate meshes that could be one, equal materials, textures larger than their detail, and bones, PhysBones and layers that do nothing.
- **Show it with numbers.** Result and Benchmark compare before and after, so you can see what became better on your own avatar.

## Preview

The window of version 1.1.0 with an example avatar that has two outfits, before optimizing.

<table>
  <tr>
    <td width="50%" valign="top">
      <b>Avatar, Preset and How to use it</b><br>
      Performance Rank of the avatar, three presets, and the choice between a clone and Apply on Upload.<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/overview.png" alt="Main window with the Performance Rank, the presets Low, Medium and High, and the two ways to use the tool">
    </td>
    <td width="50%" valign="top">
      <b>Outfit</b><br>
      Optimizes a single outfit with its own preset.<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/outfit.png" alt="Outfit card with the chosen outfit, its preset and its numbers"><br><br>
      <b>Warnings</b><br>
      Names the objects that can stop the upload, and what is left to other optimizers. Only shown when there is something to say.<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/warnings.png" alt="Red box with two VRCFury objects that miss a file, and yellow box with Avatar Compressor and d4rkAvatarOptimizer">
    </td>
  </tr>
  <tr>
    <td valign="top">
      <b>What to optimize</b><br>
      Every option has its own switch and a short explanation.<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/options.png" alt="Switches for meshes and materials">
    </td>
    <td valign="top">
      <b>Texture</b><br>
      Atlas, smaller sizes and smaller formats, each with its own switch.<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/texture.png" alt="Switches for textures">
    </td>
  </tr>
  <tr>
    <td valign="top">
      <b>Materials on this avatar</b><br>
      All materials sorted by shader, and which of them can share an Atlas.<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/materials.png" alt="Materials sorted by lilToon, UTS2, Poiyomi and another shader">
    </td>
    <td valign="top">
      <b>Safety and compatibility</b><br>
      Compares pictures before and after, and keeps MMD dances working.<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/safety.png" alt="Switches for the picture check, MMD worlds, Play Mode and the avatar ID"><br><br>
      <b>Excluded objects and textures</b><br>
      Anything you put here stays exactly as it is.<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/excluded.png" alt="Fields for objects and textures that are left alone">
    </td>
  </tr>
</table>

### Before and after

**Benchmark** compares the avatar with its optimized clone. This is the same example avatar, optimized with the preset **High**. Green is less, red is more.

<p align="center">
  <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/benchmark.png" alt="Benchmark of the example avatar before and after: CPU 18 % less, GPU 61 % less, texture memory 38 % less, 30 meshes became 12, triangles are the same">
</p>

Measured in the Unity Editor with an NVIDIA GeForce RTX 4090. Your numbers depend on your avatar and your computer.

## What makes the avatar heavy

The **Avatar** card in the **Advanced** view shows how large the avatar file is and which parts need the most, before you upload.

### File size

How large the avatar file is, next to the most that VRChat takes: 200 MB to download and 500 MB uncompressed on the PC, 10 MB and 40 MB on Quest and phones.

<p align="center">
  <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/file-size.png" alt="File size of the avatar: about 134 of 200 MB to download and about 324 of 500 MB uncompressed, marked as an estimate">
</p>

The numbers come from the last build with the VRChat SDK. Before the first one, both are marked as **Estimate**. In the **Simple** view they are shown when the file is too large.

### Heaviest parts

Every outfit and every other mesh of the avatar, the heaviest first. Choose **Texture (MB)** or **Triangles** to sort the list.

<table>
  <tr>
    <td width="50%" valign="top">
      <b>By textures</b><br>
      Which outfit needs the most texture memory.<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/heaviest-textures.png" alt="Heaviest parts sorted by textures: EclatAndCrumb with 60.8 MB is first, 13 % of the avatar">
    </td>
    <td width="50%" valign="top">
      <b>By triangles</b><br>
      Which outfit has the most polygons.<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/heaviest-triangles.png" alt="Heaviest parts sorted by triangles: KirakiraShootingStar with 151,946 is first, 19 % of the avatar">
    </td>
  </tr>
</table>

- **Click a line** to select the part in the scene. An outfit is also put into the **Outfit** card, ready to be optimized by itself.
- **Untick parts** to see how light the avatar would be without them. Nothing is deleted.

The pictures show version 1.2.1 with Ciel for the PC and many outfits.

## Quest support

The tool also works on avatars for **Quest and phones**. It recognizes them by itself, judges them by the right limits, and tells you what VRChat would switch off there, before you upload.

<table>
  <tr>
    <td width="50%" valign="top">
      <b>Quest or PC at a glance</b><br>
      Performance Rank and recommended values follow the limits for Quest and phones.<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/quest-ciel.png" alt="Avatar card of a Quest avatar with the purple label Quest, its Performance Rank and the recommended values for Quest">
    </td>
    <td width="50%" valign="top">
      <b>What does not work on Quest and phones</b><br>
      Every problem has its own line. Click one to select the object, or hover over it to see what to do.<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/quest-ciel-issues.png" alt="List of six problems: two objects with a shader that is not allowed, two PhysBone numbers over the limit, a light and a camera">
    </td>
  </tr>
</table>

The pictures show version 1.2.0 with the Quest version of Ciel. For the list, problems were added to a copy of it on purpose.

### What it does for Quest

- **Recognizes the avatar.** It counts as one for Quest when more than half of its materials use a shader that VRChat allows there, such as `VRChat/Mobile/Toon Standard`. The label **Quest** or **PC** shows which limits are used.
- **Checks the shaders.** Objects with a shader that is not allowed, such as lilToon, are listed by name. The VRChat SDK does not build an avatar for Quest with them.
- **Checks the components.** Lights, cameras, audio sources, cloth, physics and Unity constraints do not run on avatars there.
- **Checks PhysBones and Contacts.** With one more than the limit, VRChat switches off all of them, not only the extra ones.
- **Optimizes with the same presets.** Atlases also work with the `VRChat/Mobile` shaders, and **Medium** and **High** merge PhysBones with the same settings, which helps to stay below the limit.
- **Converts the textures.** A clone or outfit copy that was made while Unity was set to the other platform gets its textures converted during the upload.

| Limit for Quest and phones | Most |
|---|---|
| PhysBones | 8 |
| PhysBone transforms | 64 |
| PhysBone colliders | 16 |
| PhysBone collision checks | 64 |
| Contacts | 16 |

### How to use it for Quest

1. Prepare the Quest version of your avatar with shaders from `VRChat/Mobile`. The tool does not change shaders, so it does not turn an avatar for the PC into one for Quest.
2. Switch Unity to **Android** in the VRChat SDK window or in **Build Settings**, so the textures get the right format at once.
3. Open **Tools > Poko Optimized Tool**, choose the avatar and check that **Quest** is shown beside it.
4. Go through the list of what does not work there, if there is one.
5. Choose a preset and press **Create Clone Avatar**, or use **Apply on Upload**.

## Features

### Simple and Advanced

Choose how much you want to see, with the switch at the top of the window.

<table>
  <tr>
    <td width="50%" valign="top">
      <b>Simple</b><br>
      The avatar, the preset, one button and the result.<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/view-simple.png" alt="Simple view: avatar with rank and recommended values, three presets, and the button Create Clone Avatar">
    </td>
    <td width="50%" valign="top">
      <b>Advanced</b><br>
      All numbers, File size, Heaviest parts and every option.<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/view-advanced.png" alt="Advanced view: avatar with all numbers, file size and heaviest parts, then the presets and How to use it">
    </td>
  </tr>
</table>

- **Simple** shows the avatar, the preset, one button and the result. **Excluded objects and textures** and **Outfit** are there as well, folded until you need them. What can stop an upload is always shown.
- **Advanced** has everything: also **How to use it**, Benchmark, all details of the result, and a switch for every option.

New users start with Simple. Switch between them at the top of the window. Settings made in Advanced stay active in Simple.

### Two ways to use it

- **Create Clone Avatar** makes a separate avatar named `Name (Optimized)` next to the original. You can look at it, test it and upload it.
- **Apply on Upload** adds a component to the avatar. Every upload is optimized automatically, and the scene stays as it is.
- **Revert** removes the clone and its files, or the component.

### What it optimizes

| Zone | What it does |
|---|---|
| **Mesh** | Merges the meshes of an outfit that are always shown together, removes unused Blendshapes, and merges Blendshapes that always move together |
| **Material** | Merges equal materials and material slots, for fewer draw calls |
| **Texture** | Packs textures into an Atlas, shrinks them where no difference can be seen, uses smaller formats, and removes textures of effects that are switched off |
| **Bone** | Removes unused bones and replaces `_end` bones |
| **PhysBone** | Removes PhysBones that do nothing, merges PhysBones with the same settings, and stops those of hidden clothes |
| **Animator** | Merges toggle layers and removes FX layers that do nothing (during the upload) |
| **Avatar** | Removes objects that nothing uses |

Every option can be switched on or off by itself. Point at an option to read what it does and why it helps. Triangles are not reduced, so the shape stays the same.

### Presets

| Preset | What you get |
|---|---|
| **Low** | Only cleans up. Meshes and different materials stay separate |
| **Medium** (Recommend) | Also merges meshes, materials, textures, PhysBones and toggle layers. The best choice for most avatars |
| **High** | Also merges accessories without bones and PhysBones that can be grabbed. Only one ribbon of each merged group can be grabbed at a time |

Textures stay as sharp in High as in Medium.

### Checks the quality

- Merged pieces are compared with pictures from before. A merge that looks different is taken back.
- Smaller textures are compared with the original where they lie on your avatar. The smallest one that still looks the same from 30 cm away is used.
- Objects and textures can be excluded, so they stay exactly as they are. Find them by name, or add what is selected with **+**.

### Outfits, results and Benchmark

- **Outfit** optimizes a single outfit, from the avatar or from a `.prefab` file. It has its own preset, and the original outfit is not changed.
- **Result** shows the numbers before and after, everything that was done, and what was left alone and why.
- **Compare the look** shows pictures before and after with a line to drag between them, from the front, of the face and from behind.
- **Benchmark** compares CPU, GPU and texture memory of two avatars.
- **Performance Rank** shows the VRChat rank of the avatar, from Excellent to Very Poor, for every category.
- **Recommended** shows how close textures, polygons, PhysBones and Synced Parameters are to the recommended values.
- **File size** shows how large the avatar file of the last build is, next to the most that VRChat takes. Before the first build both sizes are estimates.
- **Heaviest parts** lists every outfit and mesh by its textures or polygons, so you can see where the most can be saved. Untick parts to see how light the avatar would be without them.

### When something goes wrong

- A step that fails is left out. The avatar is put back as it was, and the rest is done without that step.
- Problems of the avatar itself are pointed out: objects with the same name that an animation can not reach, and mixed **Write Defaults**.

### Supported shaders

Atlases work with **lilToon**, **Poiyomi** (unlocked materials), **NonToon**, **UTS2**, **Standard**, **VRChat Mobile** and **Unlit**. Other shaders keep their own textures, and their equal materials are still merged.

### Languages

The window is available in English, Japanese, Thai, Korean, Simplified Chinese and Traditional Chinese.

## Requirements

| | Version |
|---|---|
| Unity | 2022.3 or newer |
| VRChat SDK - Avatars | 3.7.0 or newer |
| [NDMF](https://github.com/bdunderscore/ndmf) (optional, recommended) | 1.8.0 or newer |
| [Modular Avatar](https://github.com/bdunderscore/modular-avatar) (optional, recommended) | A version that works with the NDMF above |

## Installation

Back up your Unity project first, then choose **one** of the two ways.

### VCC (recommended)

Repository link for the VRChat Creator Companion:

```
https://pokomiko.github.io/Poko-Optimize-Tool/index.json
```

1. Open **[the VCC page of this tool](https://pokomiko.github.io/Poko-Optimize-Tool/)** and press **Add to VCC**. VCC opens and asks you to confirm.

   Or add it by hand: in VCC, open **Settings > Packages > Add Repository**, paste the link above, press **Add** and confirm.
2. In VCC, open **Projects** and press **Manage Project** on your avatar project.
3. Find **Poko Optimized Tool** in the list and press **+**.
4. Open the project and start the tool from **Tools > Poko Optimized Tool**.

ALCOM can use the same link.

**Update:** choose the newer version in **Manage Project**.

### Unity package

1. Download the latest `Poko Optimized Tool vX.X.X.unitypackage` from [Releases](../../releases/latest).
2. Open your avatar project in Unity and drag the file into the **Project** window.
3. Press **Import**, then open the tool from **Tools > Poko Optimized Tool**.

**Update:** import the newer `.unitypackage` over the old version. Your clones in `Generated` stay.

The window tells you when there is a newer version. While it is open, it reads the public version list of this tool on GitHub at most once a day. Nothing about you, your project or your avatar is sent.

### Changing from the Unity package to VCC

Do not keep both in one project, or Unity shows errors. Close Unity and delete everything in `Assets/Poko Optimized Tool` **except** the folder `Generated` and `Generated.meta`, then add the tool in VCC. `Generated` holds the meshes and textures of your clones.

## Manual Installation

Use this if you want to install from the source code.

1. Press **Code > Download ZIP** on this page and unpack it, or clone the repository.
2. Create the folder `Assets/Poko Optimized Tool` in your Unity project.
3. Copy everything into it, including the `.meta` files, so that `package.json` is at `Assets/Poko Optimized Tool/package.json`.
4. Go back to Unity and wait until it has compiled.

Keep exactly this folder name and place. The tool stores the files of your clones in `Assets/Poko Optimized Tool/Generated`, also when it was installed with VCC.

**Uninstall:** first press **Revert** on every avatar and outfit that uses the tool. Then remove the package in VCC, if you installed it there, and delete the folder `Assets/Poko Optimized Tool`. Clones and outfit copies lose their meshes and textures when `Generated` is deleted.

## Usage

### Optimize an avatar

1. Open **Tools > Poko Optimized Tool** and drag your avatar from the scene into the **Avatar** field.
2. Choose a **Preset**.
3. The simple view creates a clone. For Apply on Upload, switch to **Advanced** and choose it in **How to use it**.
4. Press **Create Clone Avatar**. Apply on Upload is active as soon as you choose it; there, **Preview** is optional and shows beforehand what the upload will do.
5. Look at the **Result**, drag the line in **Compare the look**, and try all outfits and menus once.
6. Upload with the VRChat SDK as usual:
   - With **Create Clone Avatar**, upload the clone. It becomes a new avatar unless you turn on **Keep the avatar ID on the clone**.
   - With **Apply on Upload**, upload the original. The preview clone does not have to be uploaded.

### Optimize a single outfit

1. In the **Outfit** card, press **Choose** or drag in an outfit from the avatar or a `.prefab` file.
2. Choose the preset for outfits in the same card.
3. Press **Optimize this outfit**. The copy `Name (Optimized)` appears next to the original.
4. To wear the copy, delete the old outfit and give the copy its name, so that menus and animations find it. Keep a backup.

### Compare two avatars

1. In the **Benchmark** card, put the avatar before optimizing into **Before** and the optimized one into **After**.
2. Press **Start Benchmark**. Green needs less than before, red needs more.

When **After** is empty, a hidden copy is optimized just for the benchmark. The times come from your computer in the Unity Editor and are only for comparing.

### When something looks wrong

- Put the object into **Excluded objects and textures**, or choose a lower preset, and create the clone again.
- Press **Debug**, then **Copy**, and add the text to your [issue](../../issues).

## Recommended

- **Start with Medium.** Choose High when the avatar has many ribbons and skirts, or is close to the limit of 256 PhysBones.
- **Set up outfits with Modular Avatar**, so the tool can see which parts belong together.
- **Unlock Poiyomi materials** before optimizing, so their textures can be packed.
- **Use Apply on Upload for avatars you change often.** The VRChat SDK then counts the PhysBones that are left after optimizing.
- **Keep the `Generated` folder** as long as you use a clone. Folders that are not used any more are shown with a **Clean up** button.
- **Other optimizers can stay on the avatar.** Avatar Compressor leaves the textures alone that this tool has taken care of. If d4rkAvatarOptimizer or AAO: Avatar Optimizer is on the avatar, FX layers and the last mesh step are left to it. The window lists them, because the numbers it shows do not include their work.

## License

[MIT License](LICENSE.txt), Copyright (c) 2026 pokomiko.

The fonts in `Editor/UI/Fonts` have their own license, the SIL Open Font License 1.1. See [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).

## Author

**pokomiko**

## Credits

This tool has learned from these projects, all under the MIT License. Thank you!

| Project | Author | What it taught |
|---|---|---|
| [Avatar Compressor](https://github.com/Limitex/avatar-compressor) | Limitex | Sizes that follow the detail of a texture, the preset High Quality |
| [d4rkAvatarOptimizer](https://github.com/d4rkc0d3r/d4rkAvatarOptimizer) | d4rkpl4y3r | Optimizing on upload, merging toggle layers |
| [AAO: Avatar Optimizer](https://github.com/anatawa12/AvatarOptimizer) | anatawa12 | Merging PhysBones, the PhysBone count of the VRChat SDK |
| [NDMF](https://github.com/bdunderscore/ndmf) and [Modular Avatar](https://github.com/bdunderscore/modular-avatar) | bd_ | Changing an avatar without touching the original |
| [lilToon](https://github.com/lilxyzw/lilToon) | lilxyzw | What every texture slot does |

Fonts: [Mitr](https://github.com/cadsondemak/mitr), [M PLUS Rounded 1c](https://fonts.google.com/specimen/M+PLUS+Rounded+1c), [Jua](https://fonts.google.com/specimen/Jua) and [ZCOOL KuaiLe](https://github.com/googlefonts/zcool-kuaile).

None of these authors are involved in this tool or responsible for it. Poko Optimized Tool is not affiliated with VRChat Inc.
