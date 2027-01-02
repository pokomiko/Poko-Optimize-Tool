# Every mistake that was fixed, and the test that finds it again

`BugListTests` compares this list with `CHANGELOG.md` and with the tests, so it can not become old:

- every line that begins with "Fixed:" in the changelog needs a row here with the same words,
- every test named here has to exist, and
- a row without a test has to say why ("Not tested: ...").

When you fix something, write the test first and see it fail. Then fix it, and add the line to the changelog and the row to this list.
The names are `Class.Test`, and `--filter Class.Test` runs one of them.

## 1.2.6

| Fixed | Tests |
|---|---|
| outfit toggles with numbers could show the wrong clothes, or two outfits at once, after ... | `Wave4RigTests.EveryNumberLooksTheSame`<br>`Wave4RigTests.MergesNotEqual`<br>`Wave4RigTests.MergesEqualBesideLimits`<br>`Wave4RigTests.KeepsTheLastDress`<br>`Wave4RigTests.KeepsNumbersOfDroppedLayers`<br>`RandomTests.DressesByNumbers` |
| cut-out edges could get rough when a menu fades the color, moves an alpha mask or changes ... | `SizeTests.KeepsEdges`<br>`SizeTests.KeepsEdgesOfPoiyomi`<br>`Wave4ShaderTests.KnowsMovedEdgeInLilToon`<br>`Wave4ShaderTests.KnowsDitherInLilToon`<br>`Wave4ShaderTests.KnowsEdgeInPoiyomi`<br>`Wave4ShaderTests.KnowsMovedEdgeInOthers`<br>`Wave4ShaderTests.KnowsAlphaOfColorClips` |
| textures of materials with parallax, scrolling, fur, refraction, gems or UV tiling were ... | `Wave4ShaderTests.KnowsWhatMovesInLilToon`<br>`Wave4ShaderTests.KnowsWhatMovesInVariants`<br>`Wave4ShaderTests.KnowsWhatMovesInPoiyomi`<br>`Wave4ShaderTests.KnowsWhatRunsAlong`<br>`Wave4ShaderTests.UsesWhatItKnows`<br>`SizeTests.KnowsWhatMoves` |
| the AudioLink mask of a glow that a menu switches on was removed. | `Wave4ShaderTests.KeepsAudioLinkOfAMenu` |
| PhysBones of which another tool switches only one stay apart, because the toggle stopped ... | `Wave4RigTests.KeepsToggledPhysBonesApart`<br>`Wave4BakedTests.KeepsSwitchedMeshApartFromPhysBone` |
| a mesh that a menu gives a fur or SPS material keeps its vertex numbers. | `Wave4MeshTests.SwappedMaterialsKeepVertexNumbers` |
| an EditorOnly object no longer hides the real object with the same path. Without NDMF or ... | `Wave4BakedTests.KeepsToggledOutfitBehindEditorOnlyTwin`<br>`Wave4BakedTests.KeepsAnimatedShapeBehindEditorOnlyTwin`<br>`Wave4BakedTests.TakesNormalValuesFromTheRealObject` |
| Shape Changer and Merge Armature use the right object when two objects have the same path. | `Wave4BakedTests.FindsTheTargetOfAShapeChanger`<br>`Wave4BakedTests.FindsTheTargetOfMergeArmature` |
| an animation that ends up empty keeps its length, and FX layers stay as they are when ... | `Wave4BakedTests.KeepsTheLengthOfEmptyClips`<br>`Wave4BakedTests.KeepsLayersWithOverrideControllers` |
| without NDMF, a second avatar in Play Mode no longer deletes the generated files of the ... | `Wave4ForeignTests.KeepsFilesOfTheFirstAvatarInPlayMode` |

## 1.2.5

| Fixed | Tests |
|---|---|
| meshes whose shader looks up vertices by their number could be rebuilt at the end of an ... | `GapTests.KeepsVertexNumbers` |
| meshes with a shader that forbids batching are no longer merged at the end of an upload. | `GapTests.KeepsDeformingShadersApart` |
| lilToon materials with and without an ID mask or UDIM discard could be taken for equal. | `GapTests.ComparesMasks` |
| accessories with AudioLink or a dissolve that starts from their own position stay ... | `GapTests.KeepsEffectsByPlace` |
| bones that a VRCFury Armature Link joins were not recognized when the outfit adds ... | `GapTests.ArmatureLinkOnlyBlocksItsOwnBones` |
| the preview of the PhysBone numbers did not notice changed animations, meshes and ... | `HistoryTests.ForecastSeesEverything` |
| **Remove layers that do nothing** could move bones to a wrong place when the FX ... | `HistoryTests.KeepsLayersBesideAdditiveOnes` |
| one Modular Avatar **Shape Changer** for several outfits could lose entries or change the ... | `HistoryTests.KeepsShapeChangerEntries` |
| textures and colors that only a VRCFury toggle with **Material Property** uses could be ... | `ForeignTests.KeepsTexturesOfToggledEffects`<br>`ForeignTests.KeepsMaterialsWithToggledSettingsApart`<br>`HistoryTests.KnowsPromisedScales` |
| the mesh of an SPS plug that VRCFury finds by its bones stays as it is. Before, it could ... | `HistoryTests.KeepsPlugs`<br>`InfoTests.FindsPlugMeshes` |
| lilToon textures of a dissolve and of the 2nd and 3rd shadow stay when an animation ... | `ShaderTests.KeepsAnimatedDissolve` |
| textures that a TexTransTool component names stay the same file, paths that a VRCFury ... | `ForeignTests.KeepsChosenTextures`<br>`ForeignTests.FollowsRewrittenPaths`<br>`ForeignTests.RewritesPaths` |
| accessories without bones stay separate when another tool works on them, such as Avatar ... | `ForeignTests.KeepsMeshesThatComponentsNeed` |
| lilToon gems keep their cubemap and smoothness. A deep glow, shadow color tables, lit ... | `ShaderTests.KeepsReflectionOfGems`<br>`ShaderTests.KeepsDifferentGems`<br>`ShaderTests.KeepsDeepGlow`<br>`ShaderTests.KeepsColorTables`<br>`ShaderTests.KeepsLitOutline`<br>`ShaderTests.KnowsEffectsOfTheObject` |
| normal maps that were imported as colors, and textures with **Mip Maps Preserve ... | `TextureTests.ColorNormalMapsKeepTheirDirections`<br>`TextureTests.KeepsLevelsWithCoverage` |
| a PhysBone that starts outside of the avatar no longer changes that other object. A ... | `SafetyTests.KeepsBonesOutsideOfTheAvatar`<br>`StepTests.KeepsHiddenObjectsOfChains` |
| toggles with numbers that only come from outside, for example over OSC, are not merged ... | `StepTests.KeepsLayersWithNumbersFromOutside` |
| an uploaded clone hands its avatar ID on to the clone that replaces it, so the next ... | `SafetyTests.KeepsTheUploadId` |
| the glow of a lilToon material could disappear when it was joined with a material without ... | `AtlasTests.KeepsTheGlow` |
| textures without smoothing (Filter Mode **Point**) could become blurry when they shared a ... | `AtlasTests.KeepsPointTextures` |
| with several scenes open, the files of a clone stayed in the project when another scene ... | `SafetyTests.KeepsFilesOfTheSavedScene` |
| a d4rkAvatarOptimizer that is switched off, or sits on an object that is off, no longer ... | `Wave4ForeignTests.SeesSwitchedOffTools`<br>`ForeignTests.LeavesOthersTheirWork` |

## 1.2.4

| Fixed | Tests |
|---|---|
| **Merge accessories without bones too** left out accessories on the skeleton, below a ... | `MeshTests.MergesAccessoriesOnTheSkeleton`<br>`MeshTests.KeepsAccessoriesThatCanBeHidden` |
| **Stop PhysBones of hidden clothes** could switch off a PhysBone for good when another ... | `GapTests.KeepsPhysBonesOfTwins` |
| see-through meshes could be merged without a check at the end of an upload when **Compare ... | `GapTests.SplitsSeeThroughMeshesInTheLastStage`<br>`RareTests.KeepsOrderOfSeeThroughClothes` |
| the comparison of pictures before and after could miss a texture that moved by a pixel or ... | `HistoryTests.SeesMovedPatterns` |
| a merged accessory could vanish at the edge of the view when its bone moved far. | `GapTests.MakesRoomForAccessories`<br>`RareTests.MakesRoomForSwingingMeshes` |
| lilToon materials with and without AudioLink could be taken for equal. | `HistoryTests.TellsAudioLinkApart` |
| the preview of the upload numbers did not notice when objects were switched on or off, ... | `GapTests.ForecastSeesSwitches`<br>`PanelTests.ForecastSeesRenderers`<br>`InfoTests.ShowsRanks` |

## 1.2.3

| Fixed | Tests |
|---|---|
| in Thai, a tone mark above a letter with a tail and a vowel below it was drawn on top of ... | `RegressionTests.V123_ThaiTallConsonantWithLowerVowel` |

## 1.2.2

| Fixed | Tests |
|---|---|
| faces whose UV lies on a single point or a thin line of a texture, as on colour palettes, ... | `AtlasTests.KeepsPalettes`<br>`RegressionTests.V122_ThinAndPointUvGeneratesCoverageQuads` |
| a part that a blendshape or an animated scale makes much larger could look blurred then, ... | `SizeTests.KnowsWhatGrows`<br>`RegressionTests.V122_LargestScaleSuffixAggregation`<br>`RareTests.MeasuresShapesAndLargeMeshes` |
| with **Merge accessories without bones too** on and **Merge meshes** off, the step for ... | `HistoryTests.TakesAccessoriesAlone` |
| toggles in a synced FX layer could stop working after meshes were merged. | `HistoryTests.KeepsSyncedLayers` |
| after **Clean up**, Undo and Redo could bring back a clone without its meshes and ... | `HistoryTests.DropsClonesWithoutFiles` |
| the numbers in the window stayed the same when a material got another shader or other ... | `HistoryTests.WindowSeesChanges` |
| an entry in **Excluded** whose object was deleted could stop the tool with an error. | `CloneTests.TakesDeletedExclusions` |
| what went wrong while a clone was uploaded was not shown in the window. | `PanelTests.DebugShowsFailedUploads`<br>`CloneTests.StopsBrokenUploads` |
| the Result did not notice when an excluded object or texture was exchanged for another ... | `CloneTests.ComparesChoices` |
| two avatars with the same name showed each other's upload result and benchmark. | `CloneTests.KeepsUploadsApart`<br>`RareTests.RemembersFileSizes`<br>`Wave4ForeignTests.AsksSeldomForTheNumberOfAnAvatar` |
| when the VRChat SDK could not count an avatar once, the preview of the upload numbers ... | `HistoryTests.ForecastRecovers` |
| on Quest and phones, textures that were already in the best format could be compressed ... | `SizeTests.KeepsPhoneFormats` |
| an upload without NDMF left an empty `Generated` folder although there was nothing to do. | `CloneTests.UploadsWithoutNdmf`<br>`CloneTests.LeavesOtherUploadsAlone` |

## 1.2.1

| Fixed | Tests |
|---|---|
| after the avatar was moved or turned in the scene, and for some textures also after a ... | `SizeTests.RemembersAcrossRuns`<br>`RegressionTests.V121_PlacesEvenNormalizesSubUlpNoise` |
| on Quest and phones, merging PhysBones could lift an avatar with 64 PhysBone transforms ... | `HistoryTests.StopsAtTheQuestLimit` |
| the numbers, limits and rank in the window stayed the same when something on the avatar ... | `HistoryTests.WindowSeesChanges` |

## 1.2.0

| Fixed | Tests |
|---|---|
| a mesh that is always hidden could be merged with one that is always visible, and appear. | `HistoryTests.KeepsHiddenMeshesApart` |
| when two objects had the same name and place and the first one was merged or removed, its ... | `HistoryTests.KeepsTheFirstTwin`<br>`StepTests.KeepsSecondOutfitOfTheSameNameVisible` |
| the same could happen with animations that Modular Avatar only makes during the upload, ... | `HistoryTests.KeepsTheFirstTwin`<br>`Wave4BakedTests.KeepsToggledOutfitBehindEditorOnlyTwin` |
| a menu item that hides a part of a mesh with **MA Mesh Cutter** or **MA Shape Changer** ... | `HistoryTests.DeletesOnlyItsOwnPart` |
| toggles could behave differently when the FX animator has an additive layer. | `HistoryTests.KeepsLayersBesideAdditiveOnes` |
| a colour animation of one mesh could also change another mesh it was merged with. | `HistoryTests.KeepsAnimatedColorsApart` |
| removing a layer with weight 0 could change a colour. | `HistoryTests.KeepsColorsOfWeightlessLayers` |
| a slider without **Write Defaults** and with a gap between its steps could stop at a ... | `HistoryTests.KeepsSlidersWithGaps` |
| a blendshape set above its maximum became stronger than VRChat shows it. | `RegressionTests.V120_BlendShapeWeightClampedToFrames` |
| the face mesh `Body` could be merged and lose its MMD shapes although **Keep MMD** was on. | `HistoryTests.KeepsTheFace`<br>`StepTests.KeepsDanceNamesFree` |
| making an Atlas stopped with an error when the avatar has equal materials without any ... | `AtlasTests.PacksPlainColors` |
| after **Revert**, Undo and Redo could bring back a clone whose meshes and textures were ... | `HistoryTests.DropsClonesWithoutFiles` |

## 1.1.3

| Fixed | Tests |
|---|---|
| an **Animator Layer Control** that fades an empty FX layer could fade a different layer, ... | `HistoryTests.KeepsFadedLayers` |
| meshes with different colours could all get the same colour when one animation changes ... | `HistoryTests.KeepsDifferentRestColors` |
| the upload could stop when two meshes that are merged have a blendshape with the same ... | `HistoryTests.KeepsEqualFixedNamesApart` |

## 1.1.2

| Fixed | Tests |
|---|---|
| a matcap that several materials blur by different amounts became one texture for each ... | `SizeTests.SharesBlurredMatcaps`<br>`RareTests.BakesBlurOfPoiyomi` |
| the dots in version numbers and other numbers, such as 1.1.2 or 2.83, were hard to see. ... | Not tested: The size of a dot in a font can only be seen. Check it in the window. |

## 1.1.0

| Fixed | Tests |
|---|---|
| the upload stopped with "stopped after ... s" on avatars with a very large FX animator. ... | `HistoryTests.LeavesOutWhatTakesTooLong`<br>`CoreAndSafetyTests.LimitChecksTimeoutAndNoneBypass` |
| the upload stopped on avatars with **Avatar Pose System** ("targetTransform") or ... | `AvatarTests.LeavesForeignTools`<br>`RareTests.KnowsTheBody` |
| things that hang on a bone by a short path (Modular Avatar **Bone Proxy**, VRCFury ... | `HistoryTests.KeepsShortPaths` |
| when two objects side by side had the same name, the PhysBones of the second one stopped ... | `GapTests.KeepsPhysBonesOfTwins` |
| an object that takes the place of another one with **MA Replace Object** did not always ... | `HistoryTests.FollowsReplacedObjects` |
| a mesh without bones that has a **Bone Proxy** or **World Fixed Object** on it could ... | `HistoryTests.FollowsReplacedObjects`<br>`ForeignTests.KeepsMeshesThatComponentsNeed` |
| in an animator that mixes layers with and without **Write Defaults**, merging layers ... | `HistoryTests.KeepsMixedDefaults` |
| **Revert** left files in `Generated`. | `CloneTests.MakesClones`<br>`SafetyTests.KeepsFilesOfTheSavedScene` |
| creating a clone also saved other files of the project that you had changed but not saved ... | `HistoryTests.SavesOnlyItsOwnFiles` |
| the benchmark always showed 0 for the GPU in Unity 2022.3. | `WindowTests.RunsTheBenchmark` |
| red errors about "Crunch compressed textures" in the Console of Unity 2022.3. | `SizeTests.ReadsCrunched`<br>`RareTests.PacksCrunched` |
| with the tool in Thai, some tone marks and vowels were missing, and some words could stop ... | `CoreAndSafetyTests.ThaiToneMarkHandling`<br>`RegressionTests.V110_ThaiToneMarkStacking` |

## Found by reviews, before anybody met it

These were mistakes of a version that was not released yet, so they are not in the changelog.

| Mistake | Tests |
|---|---|
| A number between two values of a menu showed a mix of two outfits after the layers had become one. | `Wave4RigTests.EveryNumberLooksTheSame`<br>`Wave4RigTests.MergesEqualBesideLimits`<br>`RandomTests.DressesByNumbers` |
| A layer that asks for "not equal" and stays alone lost the values that it needs. | `Wave4RigTests.KeepsNotEqualInOtherLayers` |
| The limit of a Poiyomi cutout ignored a fixed shift of the alpha. | `SizeTests.KeepsEdgesOfPoiyomi`<br>`Wave4ShaderTests.KnowsEdgeInPoiyomi` |
| The tags of a locked Poiyomi material were not looked at when only the present look was asked for. | `Wave4ShaderTests.KnowsEdgeInPoiyomi` |
| Strands of lilToon fur counted as a cut-out edge. | `Wave4ShaderTests.KnowsDitherInLilToon` |
| A contact, a constraint or a head chop that only follows a bone kept its PhysBone apart. | `Wave4RigTests.JoinsFollowedPhysBones` |
| A join of meshes that needed a picture was built twice. | `Wave4MeshTests.JoinWithoutHiddenSkinIsBuiltOnce` |
