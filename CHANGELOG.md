# Changelog

Small changes and fixes raise the last number (1.0.0 to 1.0.1), many new functions raise the middle one (1.0.0 to 1.1.0). The number is shown at the top right of the window.

## 1.2.6 - 2027-01-02

**What's Changed**

- Fixed: outfit toggles with numbers could show the wrong clothes, or two outfits at once, after their FX layers were merged. This happened when a number came in that is not in the menu, for example over OSC or saved with an earlier version of the avatar.
- Fixed: cut-out edges could get rough when a menu fades the color, moves an alpha mask or changes the cutoff. The same goes for lilToon cutouts with dither, and for Poiyomi with alpha dithering or alpha to coverage.
- Fixed: textures of materials with parallax, scrolling, fur, refraction, gems or UV tiling were judged at the wrong place and could get too small.
- Fixed: the AudioLink mask of a glow that a menu switches on was removed.
- Fixed: PhysBones of which another tool switches only one stay apart, because the toggle stopped the wrong ones after they were joined. The switch of a PhysBone on a mesh is no longer taken for the switch of the mesh.
- Fixed: a mesh that a menu gives a fur or SPS material keeps its vertex numbers.
- Fixed: an EditorOnly object no longer hides the real object with the same path. Without NDMF or VRCFury, a toggled outfit could stay on for good.
- Fixed: Shape Changer and Merge Armature use the right object when two objects have the same path.
- Fixed: an animation that ends up empty keeps its length, and FX layers stay as they are when another playable layer uses an override controller.
- Fixed: without NDMF, a second avatar in Play Mode no longer deletes the generated files of the first one.
- Changed: **Revert** is switched off for a clone that is a prefab file or is open in Prefab Mode.
- Changed: when FX layers stay because their optimization is switched off in AAO or d4rkAvatarOptimizer, the report says so.
- New: the textures of color menus also get smaller when AAO or d4rkAvatarOptimizer is on the avatar.
- New: textures of lilToon materials with UDIM discard, an ID mask or a dissolve can get smaller, and so can the second and third color texture, such as tattoos and stockings.
- New: FX layers that compare a number with "not equal" can be merged. This is the usual outfit switch with one layer per outfit.
- New: meshes that a VRCFury toggle only shows, or whose Blendshapes it moves, can get merged slots and an Atlas. Equal slots are also merged once more at the end of an upload.
- New: small textures and plain colors can share an Atlas of up to 64 KB, which saves material slots. Fine patterns on very small textures can look slightly softer there.
- New: more PhysBones stop while their clothes are hidden, and settings without effect no longer keep PhysBones apart.
- New: **Compare the look** has a **Body** view, a close look at the clothes from the neck to the thighs. Clones of earlier versions offer to take it.
- New: **Benchmark** is in the Advanced view from the start. Any two avatars can be put into its fields, also when none is chosen at the top of the window.
- New: **Remove skin hidden under clothes** no longer keeps the body from joining other meshes.

Creating a clone takes about as long as with 1.2.5. Only the first one of every avatar takes longer, because all textures are judged again.

**Thanks to**

- [overgodev](https://github.com/overgodev), who made most of the changes of this version and the tests for them ([#11](https://github.com/pokomiko/Poko-Optimize-Tool/pull/11))

## 1.2.5 - 2027-01-02

**What's Changed**

- Fixed: meshes whose shader looks up vertices by their number could be rebuilt at the end of an upload, or when slots were merged and textures packed. These are SPS of VRCFury, TPS, and the ID mask of lilToon by vertex number. They now stay as they are.
- Fixed: meshes with a shader that forbids batching are no longer merged at the end of an upload.
- Fixed: lilToon materials with and without an ID mask or UDIM discard could be taken for equal.
- Fixed: accessories with AudioLink or a dissolve that starts from their own position stay separate, because the effect would move with a merged mesh.
- Fixed: bones that a VRCFury Armature Link joins were not recognized when the outfit adds something to their names, such as `Hips_Dress` or `Armature.Dress`. Their PhysBones could be grouped although they had to stay. This also works when **Ignore name suffix/prefix** is left empty and VRCFury finds the addition itself.
- Fixed: the preview of the PhysBone numbers did not notice changed animations, meshes and components of other tools, also not the animations in **Merge Animator** and in VRCFury. While it waits, the window says that it will count again.
- Fixed: **Remove layers that do nothing** could move bones to a wrong place when the FX controller has an additive layer, because even empty layers matter there. They now stay.
- Fixed: one Modular Avatar **Shape Changer** for several outfits could lose entries or change the wrong mesh when its meshes were merged into more than one. Clothes could then clip through each other, or the meshes stayed unmerged.
- Fixed: textures and colors that only a VRCFury toggle with **Material Property** uses could be removed or mixed with others, and parts that **Scale** makes larger could look blurry. VRCFury creates these animations later, so the tool now reads the toggles themselves.
- Fixed: the mesh of an SPS plug that VRCFury finds by its bones stays as it is. Before, it could be merged with clothes, which then moved with it.
- Fixed: lilToon textures of a dissolve and of the 2nd and 3rd shadow stay when an animation switches them on.
- Fixed: textures that a TexTransTool component names stay the same file, paths that a VRCFury Full Controller rewrites are followed, and settings that a lilycalInventory item switches on are kept.
- Fixed: accessories without bones stay separate when another tool works on them, such as Avatar Optimizer, Meshia or a toggle of lilycalInventory.
- Fixed: lilToon gems keep their cubemap and smoothness. A deep glow, shadow color tables, lit outlines and effects that go by the place of the object are handled as well.
- Fixed: normal maps that were imported as colors, and textures with **Mip Maps Preserve Coverage** or **Fadeout Mip Maps**, keep their look from further away.
- Fixed: a PhysBone that starts outside of the avatar no longer changes that other object. A hidden object that is a bone of a PhysBone stays.
- Fixed: toggles with numbers that only come from outside, for example over OSC, are not merged any more.
- Fixed: an uploaded clone hands its avatar ID on to the clone that replaces it, so the next upload does not become a new avatar.
- Fixed: the glow of a lilToon material could disappear when it was joined with a material without one, if the glow has its own tiling or UV. With **Compare pictures before and after** on, the two stayed separate instead. They are now joined and keep the glow.
- Fixed: textures without smoothing (Filter Mode **Point**) could become blurry when they shared a mask with other materials and landed on the same Atlas.
- Fixed: with several scenes open, the files of a clone stayed in the project when another scene was saved before the one the clone was in.
- Fixed: a d4rkAvatarOptimizer that is switched off, or sits on an object that is off, no longer keeps steps from being done here.
- Changed: **Revert** and **Replace** move the files of a clone to the recycle bin instead of deleting them. When the clone is in the saved scene, this waits until the scene is saved without it.
- New: when a merged set of meshes looks different at the end of an upload, the mesh that does not fit is searched for and the others are still merged. Before, the whole set could stay apart. A large real avatar ends up with 47 meshes instead of 48.
- New: **Merge equal materials** also finds copies of one texture in several files, as when two outfits bring the same matcap. Only one of them is kept, and materials that only differed in that become one. Textures have to match in every pixel and in their settings, and kept textures stay.
- New: when a Quest clone is uploaded for the PC, opaque textures that were small on Quest become DXT1, which needs half the memory of BC7. Fine color gradients can look slightly coarser there.
- New: the textures of color menus get smaller too. Materials that a menu swaps are changed at the end of the upload, when it is certain where each color is shown. The step is left out when AAO or d4rkAvatarOptimizer is on the avatar.
- New: textures that a material still has from an earlier shader are left out of the upload.
- New: hidden objects that nothing can switch on are removed even when they have physics, colliders, cloth or constraints.
- New: PhysBones that ignore some of their own bones can be merged.
- New: **Remove skin hidden under clothes**. Bodies often have Shrink Blendshapes that pull the skin together below a sleeve or a boot. When such a shape is always on, the polygons it has pulled together are left out. Skin that a menu or another Blendshape can show again stays. So does a part that is only made smaller, like short nails. Off in every preset.
- New: **Replace other optimizers**, in the safety settings. Does the steps of d4rkAvatarOptimizer, AAO Trace And Optimize and Avatar Compressor here and switches them off on the copy that is uploaded. What was excluded in those tools stays as it is, on a clone too. Off by default.

Creating a clone takes as long as with 1.2.4. Only the first one of every avatar takes longer, because all textures are judged again.

**Thanks to**

- [overgodev](https://github.com/overgodev), who made most of the changes of this version and the tests for them ([#6](https://github.com/pokomiko/Poko-Optimize-Tool/pull/6), [#7](https://github.com/pokomiko/Poko-Optimize-Tool/pull/7), [#8](https://github.com/pokomiko/Poko-Optimize-Tool/pull/8), [#9](https://github.com/pokomiko/Poko-Optimize-Tool/pull/9), [#10](https://github.com/pokomiko/Poko-Optimize-Tool/pull/10)).

## 1.2.4 - 2027-01-02

**What's Changed**

Creating a clone again is faster than with 1.2.3:

| | 1.2.3 | 1.2.4 | Faster by |
|---|---:|---:|---:|
| Best case | 14,060 ms | 13,039 ms | **1,021 ms** |
| p90 | 14,910 ms | 13,955 ms | **955 ms** |
| p99 | 15,128 ms | 14,042 ms | **1,086 ms** |
| Worst case | 15,128 ms | 14,042 ms | **1,086 ms** |

Measured with one large real avatar, Medium, 20 rounds per version on one computer. Best and worst case are the fastest and the slowest of these rounds. p90 is the time that 90 % of the rounds stayed within. With 20 rounds, p99 is the same as the worst case.

- Fixed: **Merge accessories without bones too** left out accessories on the skeleton, below a bone that a mesh, a PhysBone or a PhysBone collider points at. They are now merged as well and still follow their bone. Accessories that can be switched on and off on their own stay separate.
- New: during an upload, objects that nothing can switch on are also removed after Modular Avatar and VRCFury have done their work, and **Merge accessories without bones too** works there as well. Avatars with many accessories can end up with fewer meshes and material slots than before.
- New: **Merge toggle layers** also merges toggles above a layer that holds the normal values, and the object toggles that Modular Avatar builds. Toggles that change materials or depend on another object keep their own layer.
- New: PhysBones that are off and can never be switched on are removed.
- New: opaque textures in BC7 or without compression are also tried as DXT1, which needs half the memory of BC7. They only change when the quality check finds no visible difference.
- New: more lilToon materials with AudioLink or dissolve can share one texture.
- New: the window points out meshes whose bones are missing, with the number of bones and of the points that need them.
- New: in **Simple** and in the **Benchmark**, the window now also says when textures can end up larger than with Avatar Compressor alone, and why.
- Faster: bones are looked up once and not for every point of a mesh, which saves about 0.2 seconds on a large avatar.
- Faster: animations are read once per run, and the window does less work while you edit an avatar.
- Fixed: **Stop PhysBones of hidden clothes** could switch off a PhysBone for good when another object had the same path.
- Fixed: see-through meshes could be merged without a check at the end of an upload when **Compare pictures before and after** was off.
- Fixed: the comparison of pictures before and after could miss a texture that moved by a pixel or two, because lighter and darker pixels cancelled each other out.
- Fixed: a merged accessory could vanish at the edge of the view when its bone moved far.
- Fixed: lilToon materials with and without AudioLink could be taken for equal.
- Fixed: the preview of the upload numbers did not notice when objects were switched on or off, and an error of the VRChat SDK while counting could keep the window from being drawn.
- Changed: textures are judged by new rules, so the first clone of each avatar after this update takes as long as a new one.

**Thanks to**

- [overgodev](https://github.com/overgodev), who made most of the changes of this version and the tests for them ([#3](https://github.com/pokomiko/Poko-Optimize-Tool/pull/3), [#4](https://github.com/pokomiko/Poko-Optimize-Tool/pull/4), [#5](https://github.com/pokomiko/Poko-Optimize-Tool/pull/5)).
- [awakenginexe](https://github.com/awakenginexe) for the automatic tests and releases ([#1](https://github.com/pokomiko/Poko-Optimize-Tool/pull/1)).

## 1.2.3 - 2027-01-01

**What's Changed**

- Faster: the first clone of a large avatar with many textures takes about 10 % less time. The graphics card now prepares textures before they are compressed, which one core had to do alone, and large image files no longer hold up the others. The clone looks exactly the same, with the same size and number of material slots. Small avatars and clones that were already measured take as long as before.
- Fixed: in Thai, a tone mark above a letter with a tail and a vowel below it was drawn on top of the tail. Thanks to awakenginexe.

## 1.2.2 - 2027-01-01

**What's Changed**

- Changed: the tool is now in `Assets/pokomiko/Poko Optimized Tool`, and new clones get their files there. Updating with the Unity package keeps the folder you have, and clones with files in `Assets/Poko Optimized Tool/Generated` still work.
- Fixed: faces whose UV lies on a single point or a thin line of a texture, as on colour palettes, could get a wrong colour after the texture was made smaller or packed.
- Fixed: a part that a blendshape or an animated scale makes much larger could look blurred then, because only its present size was measured. Some textures can be a little larger than with 1.2.1 because of this and the fix above.
- Fixed: with **Merge accessories without bones too** on and **Merge meshes** off, the step for meshes stopped with an error and was left out.
- Fixed: toggles in a synced FX layer could stop working after meshes were merged.
- Fixed: after **Clean up**, Undo and Redo could bring back a clone without its meshes and textures. It is now removed again.
- Fixed: the numbers in the window stayed the same when a material got another shader or other textures, when the size of a texture was changed, or when the parameters or an animator were edited.
- Fixed: an entry in **Excluded** whose object was deleted could stop the tool with an error.
- Fixed: what went wrong while a clone was uploaded was not shown in the window.
- Fixed: the Result did not notice when an excluded object or texture was exchanged for another one.
- Fixed: two avatars with the same name showed each other's upload result and benchmark.
- Fixed: when the VRChat SDK could not count an avatar once, the preview of the upload numbers stayed empty until Unity was restarted.
- Fixed: on Quest and phones, textures that were already in the best format could be compressed once more.
- Fixed: an upload without NDMF left an empty `Generated` folder although there was nothing to do.

## 1.2.1 - 2027-01-01

**What's Changed**

- New: **Simple** and **Advanced** view. Simple shows the avatar, the preset, one button and the result, with excluded objects and single outfits in two folded cards. What can stop an upload is always shown, and settings made in Advanced stay active. New users start with Simple; if you have used the tool before, the window opens in Advanced as you know it.
- New: **Compare the look** in the Result shows pictures of the avatar before and after with a line to drag between them, from the front, of the face and from behind. The pictures are taken when a clone is created and show what was switched on in the scene.
- New: **Heaviest parts** lists every outfit and every other mesh of the avatar with its textures and polygons, the heaviest first, so you can see where the most can be saved. Click a line to select the part. An outfit is also put into the **Outfit** card. Untick parts to see how light the avatar would be without them; nothing is deleted.
- New: **File size** shows how large the avatar file is, next to the most that VRChat takes: 200 MB to download and 500 MB uncompressed on the PC, 10 MB and 40 MB on Quest and phones. The numbers come from the last build with the VRChat SDK. Before the first one, both sizes are estimates.
- Faster: the first clone of an avatar takes about 20 to 40 % less time, and the first upload with **Apply on Upload** about 15 % less. Image files are now read on all cores, and versions of a texture that can not win are no longer tried.
- Fixed: after the avatar was moved or turned in the scene, and for some textures also after a restart of Unity, everything that was already measured was measured again. The next clone is now quick wherever the avatar stands.
- Fixed: on Quest and phones, merging PhysBones could lift an avatar with 64 PhysBone transforms over that limit, and VRChat then switches off all of them. Merging now stops before the limit.
- Fixed: the numbers, limits and rank in the window stayed the same when something on the avatar was deleted, added or exchanged. They are now counted again by themselves.

## 1.2.0 - 2026-12-31

**What's Changed**

- New: **Quest avatars**. The window shows **Quest** or **PC** beside the avatar, and the Performance Rank and the recommended values follow the limits of that kind. An avatar counts as one for Quest when more than half of its materials use a shader that VRChat allows there.
- New: a list of what does not work on Quest and phones: shaders that are not allowed, components that VRChat switches off, and too many PhysBones or Contacts. Click a line to select the object, hover over it to see what to do.
- New: a clone or outfit copy that was made for the other platform gets its textures converted during the upload.
- New: a step that fails no longer stops everything. The avatar is put back as it was, the rest is done without that step, and the Result says what was left out and why.
- New: a yellow note about problems of the avatar itself: objects with the same name that an animation can not reach, and an animator that mixes **Write Defaults** on and off.
- New: **Synced Parameters** shows how many of the 256 bits are used, with those of Modular Avatar. Those of VRCFury are only known after an upload.
- Fixed: a mesh that is always hidden could be merged with one that is always visible, and appear.
- Fixed: when two objects had the same name and place and the first one was merged or removed, its animation moved the second one instead.
- Fixed: the same could happen with animations that Modular Avatar only makes during the upload, when the first of the two objects was hidden and removed.
- Fixed: a menu item that hides a part of a mesh with **MA Mesh Cutter** or **MA Shape Changer** (Delete) could also hide other parts of that mesh.
- Fixed: toggles could behave differently when the FX animator has an additive layer.
- Fixed: a colour animation of one mesh could also change another mesh it was merged with.
- Fixed: removing a layer with weight 0 could change a colour.
- Fixed: a slider without **Write Defaults** and with a gap between its steps could stop at a value in between.
- Fixed: a blendshape set above its maximum became stronger than VRChat shows it.
- Fixed: the face mesh `Body` could be merged and lose its MMD shapes although **Keep MMD** was on.
- Fixed: making an Atlas stopped with an error when the avatar has equal materials without any texture.
- Fixed: after **Revert**, Undo and Redo could bring back a clone whose meshes and textures were already deleted.

## 1.1.3 - 2026-12-31

**What's Changed**

- New: a yellow note when **LAC: Avatar Compressor** is on the avatar and **Shrink textures** is on. Textures can then be much larger than with LAC alone, and the note says how to make them smaller.
- Fixed: an **Animator Layer Control** that fades an empty FX layer could fade a different layer, because the empty one was removed.
- Fixed: meshes with different colours could all get the same colour when one animation changes the colour of all of them.
- Fixed: the upload could stop when two meshes that are merged have a blendshape with the same name that must keep its name.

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
