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
  Makes VRChat avatars lighter inside Unity. Your original avatar and its files are never changed.<br>
  <b>見た目はそのまま、もっと軽く。</b><br>
  Unity の中で VRChat アバターを軽くします。元のアバターとファイルは変更しません。
</p>

<p align="center">
  <a href="#concept">Concept コンセプト</a> ·
  <a href="#preview">Preview プレビュー</a> ·
  <a href="#what-makes-the-avatar-heavy">File size ファイルサイズ</a> ·
  <a href="#simple-and-advanced">Simple and Advanced シンプルと詳細</a> ·
  <a href="#how-each-function-works">How it works 仕組み</a> ·
  <a href="#with-other-optimizers">With other optimizers 他ツールとの併用</a> ·
  <a href="#quest-support">Quest</a> ·
  <a href="https://pokomiko.github.io/Poko-Optimize-Tool/">Add to VCC</a> ·
  <a href="../../releases/latest">Download ダウンロード</a> ·
  <a href="CHANGELOG.md">Changelog 更新履歴</a> ·
  <a href="LICENSE.txt">MIT License</a>
</p>

<p align="center">
  <a href="https://pokomiko.github.io/Poko-Optimize-Tool/video/promo.mp4"><picture><source type="image/avif" srcset="https://pokomiko.github.io/Poko-Optimize-Tool/images/promo.avif"><img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/promo.webp" width="720" alt="Promo video: an avatar with many outfits becomes lighter and looks the same"></picture></a><br>
  <a href="https://pokomiko.github.io/Poko-Optimize-Tool/video/promo.mp4">Watch the video with sound (45 seconds) · 音声付きの動画を見る（45秒）</a><br>
  <a href="#how-each-function-works">How does it work? See the second video · どうして軽くなるの？ 仕組みの動画へ</a>
</p>

<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/divider.png" width="100%" alt="">

Poko Optimized Tool merges meshes, materials, textures, PhysBones and FX layers, and removes what nothing uses. You choose a preset, press one button, and see what became lighter. It is made for avatars with many outfits, and works best with Modular Avatar.<br>メッシュ・マテリアル・テクスチャ・PhysBone・FX レイヤーを統合し、使われていないものを取り除きます。プリセットを選んでボタンを1つ押すだけで、何が軽くなったかを確認できます。衣装の多いアバター向けで、Modular Avatar と組み合わせると最も効果的です。

<a name="concept"></a>

## Concept · コンセプト

> **Same quality, better performance.**

This is the reason the tool was made. A lighter avatar should not have to look worse, so every step follows the same idea:<br>このツールを作った理由です。軽くするために見た目を犠牲にする必要はありません。すべての処理は、次の考え方に沿っています。

- **The look comes first.** Your avatar should look and move as it did before. Triangles are not reduced, and a merge that looks different is taken back.<br>**見た目が第一。** 見た目も動きも以前のままです。ポリゴンは減らさず、見た目が変わる統合は取り消します。
- **Remove the waste, not the detail.** The tool saves on what nobody sees: separate meshes that could be one, equal materials, textures larger than their detail, and bones, PhysBones and layers that do nothing.<br>**細部ではなく、無駄を削る。** まとめられるメッシュ、同じマテリアル、必要以上に大きいテクスチャ、何もしていないボーン・PhysBone・レイヤーなど、見えない部分を減らします。
- **Show it with numbers.** Result and Benchmark compare before and after, so you can see what became better on your own avatar.<br>**数字で見せる。** 結果とベンチマークで前後を比べ、自分のアバターで何が良くなったかを確認できます。

<a name="preview"></a>

## Preview · プレビュー

The window of version 1.1.0 with an example avatar that has two outfits, before optimizing.<br>バージョン 1.1.0 の画面です。衣装が2つあるサンプルアバターの、最適化前の状態です。

<table>
  <tr>
    <td width="50%" valign="top">
      <b>Avatar, Preset and How to use it</b><br>
      Performance Rank of the avatar, three presets, and the choice between a clone and Apply on Upload.<br>
      Performance Rank、3つのプリセット、クローン作成か Apply on Upload かの選択。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/overview.png" alt="Main window with the Performance Rank, the presets Low, Medium and High, and the two ways to use the tool">
    </td>
    <td width="50%" valign="top">
      <b>Outfit</b><br>
      Optimizes a single outfit with its own preset.<br>
      衣装1つだけを、専用のプリセットで最適化します。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/outfit.png" alt="Outfit card with the chosen outfit, its preset and its numbers"><br><br>
      <b>Warnings</b><br>
      Names the objects that can stop the upload, and what is left to other optimizers. Only shown when there is something to say.<br>
      アップロードを止める可能性のあるオブジェクトと、他の最適化ツールに任せる内容を表示します。該当するときだけ表示されます。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/warnings.png" alt="Red box with two VRCFury objects that miss a file, and yellow box with Avatar Compressor and d4rkAvatarOptimizer">
    </td>
  </tr>
  <tr>
    <td valign="top">
      <b>What to optimize</b><br>
      Every option has its own switch and a short explanation.<br>
      項目ごとにスイッチと短い説明があります。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/options.png" alt="Switches for meshes and materials">
    </td>
    <td valign="top">
      <b>Texture</b><br>
      Atlas, smaller sizes and smaller formats, each with its own switch.<br>
      アトラス化・縮小・小さい形式を、それぞれ切り替えられます。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/texture.png" alt="Switches for textures">
    </td>
  </tr>
  <tr>
    <td valign="top">
      <b>Materials on this avatar</b><br>
      All materials sorted by shader, and which of them can share an Atlas.<br>
      シェーダー別のマテリアル一覧と、アトラスにまとめられるもの。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/materials.png" alt="Materials sorted by lilToon, UTS2, Poiyomi and another shader">
    </td>
    <td valign="top">
      <b>Safety and compatibility</b><br>
      Compares pictures before and after, and keeps MMD dances working.<br>
      前後の画像を比べ、MMD ダンスにも対応したままにします。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/safety.png" alt="Switches for the picture check, MMD worlds, Play Mode and the avatar ID"><br><br>
      <b>Excluded objects and textures</b><br>
      Anything you put here stays exactly as it is.<br>
      ここに入れたものは一切変更しません。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/excluded.png" alt="Fields for objects and textures that are left alone">
    </td>
  </tr>
</table>

<a name="before-and-after"></a>

### Before and after · 最適化の前と後

**Benchmark** compares the avatar with its optimized clone. This is the same example avatar, optimized with the preset **High**. Green is less, red is more.<br>アバターと最適化済みクローンを比べます。同じサンプルアバターをプリセット **High** で最適化した結果です。緑は減少、赤は増加です。

<p align="center">
  <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/benchmark.png" alt="Benchmark of the example avatar before and after: CPU 18 % less, GPU 61 % less, texture memory 38 % less, 30 meshes became 12, triangles are the same">
</p>

Measured in the Unity Editor with an NVIDIA GeForce RTX 4090. Your numbers depend on your avatar and your computer.<br>NVIDIA GeForce RTX 4090 を使い、Unity エディターで測定しました。数値はアバターとパソコンによって変わります。

<a name="what-makes-the-avatar-heavy"></a>

## What makes the avatar heavy · アバターを重くしているもの

The **Avatar** card in the **Advanced** view shows how large the avatar file is and which parts need the most, before you upload.<br>**詳細**表示の**アバター**カードで、ファイルの大きさと重いパーツをアップロード前に確認できます。

<a name="file-size"></a>

### File size · ファイルサイズ

How large the avatar file is, next to the most that VRChat takes: 200 MB to download and 500 MB uncompressed on the PC, 10 MB and 40 MB on Quest and phones.<br>アバターのファイルサイズを VRChat の上限と並べて表示します。上限は PC がダウンロード 200 MB・展開後 500 MB、Quest とスマートフォンが 10 MB・40 MB です。

<p align="center">
  <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/file-size.png" alt="File size of the avatar: about 134 of 200 MB to download and about 324 of 500 MB uncompressed, marked as an estimate">
</p>

The numbers come from the last build with the VRChat SDK. Before the first one, both are marked as **Estimate**. In the **Simple** view they are shown when the file is too large.<br>数値は VRChat SDK での最後のビルドのものです。最初のビルドまでは、どちらも **概算**と表示されます。**シンプル**表示では、大きすぎるときに表示されます。

<a name="heaviest-parts"></a>

### Heaviest parts · 重いパーツ

Every outfit and every other mesh of the avatar, the heaviest first. Choose **Texture (MB)** or **Triangles** to sort the list.<br>すべての衣装とその他のメッシュを、重い順に表示します。**テクスチャ (MB)** か**三角形の数**で並べ替えられます。

<table>
  <tr>
    <td width="50%" valign="top">
      <b>By textures</b><br>
      Which outfit needs the most texture memory.<br>
      テクスチャメモリを最も使う衣装が分かります。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/heaviest-textures.png" alt="Heaviest parts sorted by textures: EclatAndCrumb with 60.8 MB is first, 13 % of the avatar">
    </td>
    <td width="50%" valign="top">
      <b>By triangles</b><br>
      Which outfit has the most polygons.<br>
      ポリゴンが最も多い衣装が分かります。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/heaviest-triangles.png" alt="Heaviest parts sorted by triangles: KirakiraShootingStar with 151,946 is first, 19 % of the avatar">
    </td>
  </tr>
</table>

- **Click a line** to select the part in the scene. An outfit is also put into the **Outfit** card, ready to be optimized by itself.<br>**行をクリック**すると、シーンでそのパーツを選択します。衣装は**衣装**カードにも入り、そのまま単体で最適化できます。
- **Untick parts** to see how light the avatar would be without them. Nothing is deleted.<br>**チェックを外す**と、そのパーツがない場合の軽さが分かります。何も削除されません。

The pictures show version 1.2.1 with Ciel for the PC and many outfits.<br>画像はバージョン 1.2.1 と、衣装をたくさん入れた PC 版の Ciel です。

<a name="quest-support"></a>

## Quest support · Quest 対応

The tool also works on avatars for **Quest and phones**. It recognizes them by itself, judges them by the right limits, and tells you what VRChat would switch off there, before you upload.<br>**Quest とスマートフォン**向けのアバターにも使えます。自動で判別して正しい上限で評価し、VRChat で無効になるものをアップロード前に知らせます。

<table>
  <tr>
    <td width="50%" valign="top">
      <b>Quest or PC at a glance</b><br>
      Performance Rank and recommended values follow the limits for Quest and phones.<br>
      Performance Rank と推奨値が、Quest とスマートフォンの上限に合わせて変わります。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/quest-ciel.png" alt="Avatar card of a Quest avatar with the purple label Quest, its Performance Rank and the recommended values for Quest">
    </td>
    <td width="50%" valign="top">
      <b>What does not work on Quest and phones</b><br>
      Every problem has its own line. Click one to select the object, or hover over it to see what to do.<br>
      問題を1行ずつ表示します。クリックで対象を選択、マウスを重ねると対処方法が出ます。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/quest-ciel-issues.png" alt="List of six problems: two objects with a shader that is not allowed, two PhysBone numbers over the limit, a light and a camera">
    </td>
  </tr>
</table>

The pictures show version 1.2.0 with the Quest version of Ciel. For the list, problems were added to a copy of it on purpose.<br>画像はバージョン 1.2.0 と Quest 版の Ciel です。一覧の問題は、説明のためにコピーへわざと追加したものです。

<a name="what-it-does-for-quest"></a>

### What it does for Quest · Quest 向けにすること

- **Recognizes the avatar.** It counts as one for Quest when more than half of its materials use a shader that VRChat allows there, such as `VRChat/Mobile/Toon Standard`. The label **Quest** or **PC** shows which limits are used.<br>**アバターを判別。** 半分を超えるマテリアルが `VRChat/Mobile/Toon Standard` など VRChat の許可するシェーダーを使っていれば、Quest 用と判断します。**Quest** か **PC** のラベルで、どちらの上限を使っているか分かります。
- **Checks the shaders.** Objects with a shader that is not allowed, such as lilToon, are listed by name. The VRChat SDK does not build an avatar for Quest with them.<br>**シェーダーを確認。** lilToon など使えないシェーダーのオブジェクトを名前で表示します。残っていると、VRChat SDK は Quest 用アバターをビルドしません。
- **Checks the components.** Lights, cameras, audio sources, cloth, physics and Unity constraints do not run on avatars there.<br>**コンポーネントを確認。** ライト・カメラ・オーディオソース・クロス・物理演算・Unity のコンストレイントは、Quest のアバターでは動きません。
- **Checks PhysBones and Contacts.** With one more than the limit, VRChat switches off all of them, not only the extra ones.<br>**PhysBone と Contact を確認。** 上限を1つでも超えると、超えた分だけでなくすべてが無効になります。
- **Optimizes with the same presets.** Atlases also work with the `VRChat/Mobile` shaders, and **Medium** and **High** merge PhysBones with the same settings, which helps to stay below the limit.<br>**同じプリセットで最適化。** アトラスは `VRChat/Mobile` のシェーダーでも使えます。**Medium** と **High** は同じ設定の PhysBone を統合するため、上限に収めやすくなります。
- **Converts the textures.** A clone or outfit copy that was made while Unity was set to the other platform gets its textures converted during the upload.<br>**テクスチャを変換。** 別のプラットフォームの設定で作ったクローンや衣装のコピーは、アップロード時にテクスチャを変換します。

| Limit for Quest and phones · Quest とスマートフォンの上限 | Most · 最大 |
|---|---|
| PhysBones | 8 |
| PhysBone transforms | 64 |
| PhysBone colliders | 16 |
| PhysBone collision checks | 64 |
| Contacts | 16 |

<a name="how-to-use-it-for-quest"></a>

### How to use it for Quest · Quest での使い方

1. Prepare the Quest version of your avatar with shaders from `VRChat/Mobile`. The tool does not change shaders, so it does not turn an avatar for the PC into one for Quest.<br>`VRChat/Mobile` のシェーダーを使った Quest 版アバターを用意します。このツールはシェーダーを変えないため、PC 用アバターを Quest 用に変換することはできません。
2. Switch Unity to **Android** in the VRChat SDK window or in **Build Settings**, so the textures get the right format at once.<br>VRChat SDK の画面か **Build Settings** で Unity を **Android** に切り替えると、最初から正しい形式のテクスチャになります。
3. Open **Tools > Poko Optimized Tool**, choose the avatar and check that **Quest** is shown beside it.<br>**Tools > Poko Optimized Tool** を開いてアバターを選び、横に **Quest** と表示されるか確認します。
4. Go through the list of what does not work there, if there is one.<br>使えないものの一覧が出ていれば、順に対処します。
5. Choose a preset and press **Create Clone Avatar**, or use **Apply on Upload**.<br>プリセットを選んで **Create Clone Avatar** を押すか、**Apply on Upload** を使います。

<a name="features"></a>

## Features · 機能

<a name="simple-and-advanced"></a>

### Simple and Advanced · シンプルと詳細

Choose how much you want to see, with the switch at the top of the window.<br>画面上部のスイッチで、表示する量を選べます。

<table>
  <tr>
    <td width="50%" valign="top">
      <b>Simple</b><br>
      The avatar, the preset, one button and the result.<br>
      アバター、プリセット、ボタン1つと結果だけ。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/view-simple.png" alt="Simple view: avatar with rank and recommended values, three presets, and the button Create Clone Avatar">
    </td>
    <td width="50%" valign="top">
      <b>Advanced</b><br>
      All numbers, File size, Heaviest parts and every option.<br>
      すべての数値、ファイルサイズ、重いパーツ、全項目。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/view-advanced.png" alt="Advanced view: avatar with all numbers, file size and heaviest parts, then the presets and How to use it">
    </td>
  </tr>
</table>

- **Simple** shows the avatar, the preset, one button and the result. **Excluded objects and textures** and **Outfit** are there as well, folded until you need them. What can stop an upload is always shown.<br>**シンプル**はアバター・プリセット・ボタン1つ・結果を表示します。**除外するオブジェクトとテクスチャ**と**衣装**は、必要になるまで折りたたまれています。アップロードを止める可能性のあるものは常に表示します。
- **Advanced** has everything: also **How to use it**, Benchmark, all details of the result, and a switch for every option.<br>**詳細**ではすべてを表示します。**使い方を選ぶ**、ベンチマーク、結果の詳細、全項目のスイッチもあります。

New users start with Simple. Switch between them at the top of the window. Settings made in Advanced stay active in Simple.<br>初めて使うときはシンプルで始まり、画面上部で切り替えられます。詳細で変えた設定は、シンプルでも有効です。

<a name="two-ways-to-use-it"></a>

### Two ways to use it · 2つの使い方

- **Create Clone Avatar** makes a separate avatar named `Name (Optimized)` next to the original. You can look at it, test it and upload it.<br>元のアバターの隣に、`名前 (Optimized)` という別のアバターを作ります。見て、試して、アップロードできます。
- **Apply on Upload** adds a component to the avatar. Every upload is optimized automatically, and the scene stays as it is.<br>アバターにコンポーネントを追加し、アップロードのたびに自動で最適化します。シーンはそのままです。
- **Revert** removes the clone and its files, or the component.<br>クローンとそのファイル、またはコンポーネントを削除して元に戻します。

<a name="what-it-optimizes"></a>

### What it optimizes · 最適化の対象

| Zone · 対象 | What it does · 内容 |
|---|---|
| **Mesh** | Merges the meshes of an outfit that are always shown together, removes unused Blendshapes, and merges Blendshapes that always move together<br>常に一緒に表示されるメッシュを結合し、未使用のブレンドシェイプを削除し、一緒に動くものを統合 |
| **Material** | Merges equal materials and material slots, for fewer draw calls<br>同じマテリアルとスロットを統合し、ドローコールを削減 |
| **Texture** | Packs textures into an Atlas, shrinks them where no difference can be seen, uses smaller formats, and removes textures of effects that are switched off<br>アトラス化、違いが見えない範囲での縮小、小さい形式の使用、オフの機能のテクスチャの除去 |
| **Bone** | Removes unused bones and replaces `_end` bones<br>未使用のボーンを削除し、`_end` ボーンを置き換え |
| **PhysBone** | Removes PhysBones that do nothing, merges PhysBones with the same settings, and stops those of hidden clothes<br>効果のない PhysBone を削除、同じ設定のものを統合、非表示の衣装のものを停止 |
| **Animator** | Merges toggle layers and removes FX layers that do nothing (during the upload)<br>オン/オフのレイヤーを統合し、効果のない FX レイヤーを削除（アップロード時） |
| **Avatar** | Removes objects that nothing uses<br>使われていないオブジェクトを削除 |

Every option can be switched on or off by itself. Point at an option to read what it does and why it helps, or read [how each function works](#how-each-function-works). Triangles are not reduced, so the shape stays the same.<br>各項目は個別に切り替えられ、マウスを重ねると内容と効果が表示されます。詳しくは[各機能の仕組み](#how-each-function-works)をご覧ください。ポリゴンは減らさないため、形は変わりません。

<a name="presets"></a>

### Presets · プリセット

| Preset · プリセット | What you get · 内容 |
|---|---|
| **Low** | Only cleans up. Meshes and different materials stay separate<br>整理だけ。メッシュと異なるマテリアルは分かれたまま |
| **Medium** (Recommend) | Also merges meshes, materials, textures, PhysBones and toggle layers. The best choice for most avatars<br>メッシュ・マテリアル・テクスチャ・PhysBone・切り替えレイヤーも統合。ほとんどのアバターにおすすめ |
| **High** | Also merges accessories without bones and PhysBones that can be grabbed. Only one ribbon of each merged group can be grabbed at a time<br>ボーンのない小物と、つかめる PhysBone も統合。同じグループでは同時に1本だけつかめます |

Textures stay as sharp in High as in Medium.<br>High でも、テクスチャの鮮明さは Medium と同じです。

<a name="checks-the-quality"></a>

### Checks the quality · 品質の確認

- Merged pieces are compared with pictures from before. A merge that looks different is taken back.<br>統合した部分を統合前の画像と比べ、見た目が変わる場合は取り消します。
- Smaller textures are compared with the original where they lie on your avatar. The smallest one that still looks the same from 30 cm away is used.<br>縮小したテクスチャは、アバター上で見える部分を元の画像と比べます。30 cm の距離から見て同じに見える中で、最も小さいものを使います。
- Objects and textures can be excluded, so they stay exactly as they are. Find them by name, or add what is selected with **+**.<br>オブジェクトやテクスチャを除外すると、そのまま残ります。名前で探すか、選択中のものを **+** で追加します。

<a name="outfits-results-and-benchmark"></a>

### Outfits, results and Benchmark · 衣装・結果・ベンチマーク

- **Outfit** optimizes a single outfit, from the avatar or from a `.prefab` file. It has its own preset, and the original outfit is not changed.<br>**衣装**：アバター内の衣装、または `.prefab` ファイルの衣装1つを最適化します。専用のプリセットがあり、元の衣装は変更しません。
- **Result** shows the numbers before and after, everything that was done, and what was left alone and why.<br>**結果**：前後の数値、行ったこと、変更しなかったものとその理由を表示します。
- **Compare the look** shows pictures before and after with a line to drag between them, from the front, of the face and from behind.<br>**見た目を比べる**：正面・顔・背面の前後の画像を、境目の線を動かして比べます。
- **Benchmark** compares CPU, GPU and texture memory of two avatars.<br>**ベンチマーク**：2つのアバターの CPU・GPU・テクスチャメモリを比べます。
- **Performance Rank** shows the VRChat rank of the avatar, from Excellent to Very Poor, for every category.<br>**Performance Rank**：VRChat のランクを、Excellent から Very Poor まで項目ごとに表示します。
- **Recommended** shows how close textures, polygons, PhysBones and Synced Parameters are to the recommended values.<br>**推奨値**：テクスチャ・ポリゴン・PhysBone・同期パラメーターが、推奨値にどれだけ近いかを表示します。
- **File size** shows how large the avatar file of the last build is, next to the most that VRChat takes. Before the first build both sizes are estimates.<br>**ファイルサイズ**：最後のビルドのファイルサイズを、VRChat の上限と並べて表示します。最初のビルドまでは概算です。
- **Heaviest parts** lists every outfit and mesh by its textures or polygons, so you can see where the most can be saved. Untick parts to see how light the avatar would be without them.<br>**重いパーツ**：衣装とメッシュをテクスチャかポリゴンの順に並べ、どこを減らせるかを示します。チェックを外すと、それがない場合の軽さが分かります。

<a name="when-something-goes-wrong"></a>

### When something goes wrong · 問題が起きたとき

- A step that fails is left out. The avatar is put back as it was, and the rest is done without that step.<br>失敗した処理は飛ばします。アバターをその処理の前に戻し、残りを続けます。
- Problems of the avatar itself are pointed out: objects with the same name that an animation can not reach, and mixed **Write Defaults**.<br>アバター自体の問題も知らせます。同じ名前のためアニメーションが届かないオブジェクトや、**Write Defaults** の混在などです。

<a name="supported-shaders"></a>

### Supported shaders · 対応シェーダー

Atlases work with **lilToon**, **Poiyomi** (unlocked materials), **NonToon**, **UTS2**, **Standard**, **VRChat Mobile** and **Unlit**. Other shaders keep their own textures, and their equal materials are still merged.<br>アトラス化は **lilToon**・**Poiyomi**（ロック解除済み）・**NonToon**・**UTS2**・**Standard**・**VRChat Mobile**・**Unlit** に対応しています。その他のシェーダーはテクスチャをそのまま残し、同じマテリアルの統合だけを行います。

<a name="languages"></a>

### Languages · 対応言語

The window is available in English, Japanese, Thai, Korean, Simplified Chinese and Traditional Chinese.<br>画面は英語・日本語・タイ語・韓国語・簡体字中国語・繁体字中国語に対応しています。

<a name="how-each-function-works"></a>

## How each function works · 各機能の仕組み

What every switch in **What to optimize** does to your avatar, why that makes it lighter, and what the tool takes care of. The work is done on a clone or during the upload, never on your original files.<br>
**最適化する項目**のスイッチごとに、何をするのか、なぜ軽くなるのか、何に気を付けているのかを説明します。作業はクローンまたはアップロード時に行い、元のファイルは変更しません。

<p align="center">
  <a href="https://pokomiko.github.io/Poko-Optimize-Tool/video/how-it-works.mp4"><picture><source type="image/avif" srcset="https://pokomiko.github.io/Poko-Optimize-Tool/images/how-it-works.avif?v=2"><img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/how-it-works.webp?v=2" width="720" alt="Video: how the tool makes an avatar lighter in seven steps, for PC and Quest avatars"></picture></a><br>
  <a href="https://pokomiko.github.io/Poko-Optimize-Tool/video/how-it-works.mp4">Watch how it works, with sound (86 seconds) · 仕組みを音声付きの動画で見る（86秒）</a>
</p>

The labels show which presets use a function · ラベルは、その機能を使うプリセットです：
<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-low.png" height="20" alt="Low"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-manual.png" height="20" alt="Off by default">

| Word · 用語 | What it means · 意味 |
|---|---|
| **Draw call**<br>ドローコール | One order from the CPU to the GPU to draw something. Every material slot of every mesh needs at least one.<br>CPU から GPU への描画の命令。メッシュのマテリアルスロットごとに、少なくとも1回必要です。 |
| **VRAM** | The memory of the graphics card. Textures take most of it, for everyone who sees your avatar.<br>グラフィックボードのメモリ。大部分はテクスチャが使い、あなたのアバターを見る人全員に影響します。 |
| **Material slot**<br>マテリアルスロット | A part of a mesh with its own material.<br>メッシュの中で、1つのマテリアルを使う部分。 |
| **Atlas**<br>アトラス | One large texture that holds the textures of several materials.<br>複数のマテリアルのテクスチャをまとめた1枚のテクスチャ。 |

### Mesh · メッシュ

<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/how-mesh.png" width="100%" alt="Mesh: before and after">

<table>
  <tr>
    <td width="30%" valign="top">
      <b>Merge meshes</b><br>
      メッシュを結合<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      Finds the meshes of one outfit that are always shown together and builds one mesh out of them, with all their bones and Blendshapes.<br>
      同じ衣装の中で常に一緒に表示されるメッシュを探し、ボーンとブレンドシェイプを保ったまま1つのメッシュにまとめます。<br><br>
      <b>Why it helps · 効果</b><br>
      Fewer meshes to prepare and to draw in every frame, for the CPU and the GPU.<br>
      毎フレーム準備・描画するメッシュが減り、CPU と GPU の負荷が下がります。<br><br>
      <b>Stays safe · 安心</b><br>
      A mesh with its own toggle or animation stays separate, so every menu keeps working. See-through meshes are only merged when pictures before and after look the same.<br>
      個別に切り替えるメッシュやアニメーション付きのメッシュは結合しないため、メニューはそのまま使えます。半透明のメッシュは、前後の画像が同じに見える場合だけ結合します。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Merge accessories without bones too</b><br>
      ボーンのない小物も結合<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      Also joins accessories with a Mesh Renderer, such as a brooch or a buckle, with the clothes around them.<br>
      ブローチや留め具など、Mesh Renderer を使う小物も周りの衣装と結合します。<br><br>
      <b>Why it helps · 効果</b><br>
      One mesh less for every accessory.<br>
      小物1つにつきメッシュが1つ減ります。<br><br>
      <b>Stays safe · 安心</b><br>
      The accessory still follows the bone it is attached to. One with its own toggle stays separate.<br>
      小物は付いているボーンにそのまま追従します。個別に切り替える小物は結合しません。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Remove unused Blendshapes</b><br>
      未使用のブレンドシェイプを削除<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      Checks which Blendshapes a menu, an animation or a component uses. The others are removed, and the shape they have now becomes part of the mesh.<br>
      メニュー・アニメーション・コンポーネントが使うブレンドシェイプを調べ、使われていないものを削除します。現在の形はメッシュに反映されます。<br><br>
      <b>Why it helps · 効果</b><br>
      A smaller avatar file, less memory, and less work when the mesh moves.<br>
      アバターの容量とメモリが減り、メッシュを動かす負荷も下がります。<br><br>
      <b>Stays safe · 安心</b><br>
      Blendshapes for expressions, speech, blinking, face tracking and MMD dances stay.<br>
      表情・リップシンク・まばたき・フェイストラッキング・MMD に使うものは残ります。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Merge Blendshapes that move together</b><br>
      一緒に動くブレンドシェイプを統合<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      Blendshapes that every animation moves at the same time and in the same proportion become one.<br>
      すべてのアニメーションが常に同じ比率で一緒に動かすブレンドシェイプを1つにまとめます。<br><br>
      <b>Why it helps · 効果</b><br>
      The GPU has fewer Blendshapes to add up.<br>
      GPU が計算するブレンドシェイプが減ります。<br><br>
      <b>Stays safe · 安心</b><br>
      The movement is exactly the same.<br>
      動きはまったく変わりません。
    </td>
  </tr>
</table>

### Material · マテリアル

<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/how-material.png" width="100%" alt="Material: before and after">

<table>
  <tr>
    <td width="30%" valign="top">
      <b>Merge equal materials</b><br>
      同じ設定のマテリアルを統合<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      Compares all settings of the materials. Those that look the same become one, also when they have different names. Settings without a visible effect are ignored.<br>
      マテリアルの設定をすべて比べ、名前が違っても見た目が同じものを1つにまとめます。見た目に影響しない設定の違いは無視します。<br><br>
      <b>Why it helps · 効果</b><br>
      Slots with the same material can be merged afterwards.<br>
      その後に統合できるスロットが増えます。<br><br>
      <b>Stays safe · 安心</b><br>
      Materials that an animation swaps stay as they are.<br>
      アニメーションで差し替えるマテリアルは変更しません。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Merge equal material slots</b><br>
      同じマテリアルのスロットを統合<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-low.png" height="20" alt="Low"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      Slots of one mesh that use the same material become one slot.<br>
      1つのメッシュで同じマテリアルを使っているスロットを1つにまとめます。<br><br>
      <b>Why it helps · 効果</b><br>
      Every slot is drawn on its own, so each one less saves a draw call.<br>
      スロットごとに描画されるため、1つ減るたびにドローコールも減ります。<br><br>
      <b>Stays safe · 安心</b><br>
      Slots that a menu swaps stay. The order of see-through slots is kept where they cover each other.<br>
      メニューで差し替えるスロットは残ります。半透明のスロットが重なる部分では、描画順を保ちます。
    </td>
  </tr>
</table>

### Texture · テクスチャ

<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/how-texture.png" width="100%" alt="Texture: before and after">

<table>
  <tr>
    <td width="30%" valign="top">
      <b>Pack textures into an Atlas</b><br>
      テクスチャをアトラス化<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      Finds the parts of each texture that the mesh really uses, and places them close together on one shared texture. The UVs are moved to the new places, and the materials become one.<br>
      各テクスチャのうちメッシュが実際に使う部分だけを探し、1枚の共通テクスチャに詰めて並べます。UV も新しい位置に合わせ、マテリアルを1つにします。<br><br>
      <b>Why it helps · 効果</b><br>
      Fewer materials, slots and draw calls, and the empty areas of the old textures no longer fill the VRAM.<br>
      マテリアル・スロット・ドローコールが減り、元のテクスチャの空き部分が VRAM を使わなくなります。<br><br>
      <b>Stays safe · 安心</b><br>
      Parts that are only moved are copied without compressing them again, so they lose nothing. Parts have space around them, so neighbours do not shine through. An Atlas is only kept when it is worth it and looks the same, and it is never larger than 4096 pixels.<br>
      移動するだけの部分は再圧縮せずにコピーするため、劣化しません。周りに余白を取り、隣の色がにじまないようにします。効果があり、見た目が同じ場合だけ採用し、最大でも 4096 ピクセルです。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Shrink textures: High Quality</b><br>
      テクスチャを縮小：High Quality<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      Measures how large each texture appears on your avatar, makes smaller versions (such as 3/4, 1/2 or 1/4 of the width or height), and compares each one with the original. The smallest one that still looks the same from 30 cm away is used.<br>
      アバター上での大きさを測り、縦や横を 3/4・1/2・1/4 などに縮小した画像を作って元の画像と比べます。30 cm の距離から見て同じに見える中で、最も小さいものを使います。<br><br>
      <b>Why it helps · 効果</b><br>
      Half the width and height needs only a quarter of the VRAM. Many textures are larger than a small piece of clothing can show.<br>
      縦横を半分にすると VRAM は4分の1になります。衣装の大きさに対して、必要以上に大きいテクスチャは多くあります。<br><br>
      <b>Stays safe · 安心</b><br>
      Fine patterns and writing keep their size. Normal maps are compared by the light and shade they make.<br>
      細かい模様や文字は元のサイズを保ちます。ノーマルマップは、光と影の見え方で比べます。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Shrink textures: Compact</b><br>
      テクスチャを縮小：Compact<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-manual.png" height="20" alt="Off by default">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      Works like High Quality, but is measured from half a metre away, where people usually stand.<br>
      High Quality と同じ仕組みで、普段の会話の距離（50 cm ほど）を基準にします。<br><br>
      <b>Why it helps · 効果</b><br>
      Saves more VRAM.<br>
      VRAM をさらに減らせます。<br><br>
      <b>Good to know · 補足</b><br>
      From very close, fine patterns can look slightly softer. That is why no preset switches it on.<br>
      すぐ近くで見ると、細かい模様が少しぼやけて見えることがあります。そのため、どのプリセットでもオフです。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Use compact texture formats</b><br>
      無駄のないテクスチャ形式を使用<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-low.png" height="20" alt="Low"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      Checks which channels of a texture the shader really shows. When the alpha channel is never visible, for example, the texture is stored in a format without it.<br>
      シェーダーが実際に表示するチャンネルを調べます。たとえばアルファチャンネルが見えない場合は、アルファのない形式で保存します。<br><br>
      <b>Why it helps · 効果</b><br>
      Often half the VRAM for the same picture.<br>
      同じ画像のまま、VRAM が半分になることもよくあります。<br><br>
      <b>Stays safe · 安心</b><br>
      The size in pixels does not change.<br>
      ピクセル数は変わりません。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Remove textures of switched-off effects</b><br>
      オフの機能のテクスチャを外す<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-low.png" height="20" alt="Low"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      Takes textures out of effects that are off, for example an Emission map while Emission is off.<br>
      エミッションがオフのときのエミッションマップなど、オフになっている機能のテクスチャを外します。<br><br>
      <b>Why it helps · 効果</b><br>
      Nobody can see these textures, but they would still be uploaded and loaded.<br>
      見えないのにアップロードされ、読み込まれるテクスチャをなくせます。<br><br>
      <b>Stays safe · 安心</b><br>
      Only for effects that no animation switches on, and only on copies of the materials.<br>
      アニメーションでオンになる機能には触れず、マテリアルのコピーに対してだけ行います。
    </td>
  </tr>
</table>

### Bone · ボーン

<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/how-bone.png" width="100%" alt="Bone: before and after">

<table>
  <tr>
    <td width="30%" valign="top">
      <b>Remove unused bones</b><br>
      未使用のボーンを削除<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-low.png" height="20" alt="Low"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      Removes bones that move no mesh and that no component or animation uses.<br>
      メッシュを動かさず、コンポーネントやアニメーションにも使われていないボーンを削除します。<br><br>
      <b>Why it helps · 効果</b><br>
      Fewer objects to update in every frame.<br>
      毎フレーム更新するオブジェクトが減ります。<br><br>
      <b>Stays safe · 安心</b><br>
      Humanoid bones and the bones that Modular Avatar connects to stay.<br>
      Humanoid ボーンと、Modular Avatar が接続に使うボーンは残ります。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Replace _end bones</b><br>
      _end ボーンを置き換え<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-low.png" height="20" alt="Low"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      The extra <code>_end</code> bones at the tips of hair and ribbons are replaced with the <b>Endpoint Position</b> of the PhysBone.<br>
      髪やリボンの先端にある <code>_end</code> ボーンを、PhysBone の <b>Endpoint Position</b> に置き換えます。<br><br>
      <b>Why it helps · 効果</b><br>
      Fewer bones, and fewer PhysBone Transforms to calculate.<br>
      ボーンと、計算する PhysBone Transform が減ります。<br><br>
      <b>Stays safe · 安心</b><br>
      Only done where the tips keep their length, so everything swings as before.<br>
      先端の長さが変わらない場合だけ行うため、揺れ方はそのままです。
    </td>
  </tr>
</table>

### PhysBone · 揺れもの

<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/how-physbone.png" width="100%" alt="PhysBone: before and after">

<table>
  <tr>
    <td width="30%" valign="top">
      <b>Remove PhysBones that do nothing</b><br>
      効果のない PhysBone を削除<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-low.png" height="20" alt="Low"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      Removes PhysBones that move no mesh, and Colliders that no PhysBone uses.<br>
      メッシュを動かさない PhysBone と、どの PhysBone にも使われていないコライダーを削除します。<br><br>
      <b>Why it helps · 効果</b><br>
      They cost CPU time in every frame and count in the Performance Rank.<br>
      毎フレーム CPU を使い、Performance Rank にも数えられるため、減らすほど軽くなります。<br><br>
      <b>Stays safe · 安心</b><br>
      PhysBones that send parameters to the animator stay.<br>
      アニメーターにパラメーターを送る PhysBone は残ります。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Merge equal PhysBones</b><br>
      同じ設定の PhysBone を統合<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      PhysBones with the same settings on the same parent bone share one component.<br>
      同じ親ボーンに付いた、設定が同じ PhysBone を1つのコンポーネントにまとめます。<br><br>
      <b>Why it helps · 効果</b><br>
      Fewer PhysBone Components, which count in the Performance Rank.<br>
      Performance Rank に数えられる PhysBone Component が減ります。<br><br>
      <b>Stays safe · 安心</b><br>
      Every swinging bone is checked. When one would get other settings than before, the merge is undone. On Quest and phones, merging stops before the limit of 64 PhysBone transforms.<br>
      揺れるボーンを1本ずつ確認し、設定が変わってしまう場合は統合を取り消します。Quest とスマートフォンでは、PhysBone Transform が上限の 64 を超える前に統合を止めます。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Also merge PhysBones that can be grabbed</b><br>
      つかめる PhysBone も統合<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      Joins up to four neighbours on the same side of the body, for example the ribbons of a skirt.<br>
      スカートのリボンなど、体の同じ側にある隣どうしを最大4本まで統合します。<br><br>
      <b>Why it helps · 効果</b><br>
      Saves many more PhysBone Components.<br>
      PhysBone Component をさらに大きく減らせます。<br><br>
      <b>Good to know · 補足</b><br>
      Only one ribbon of each group can be grabbed at a time, and tips of almost the same length may swing very slightly differently.<br>
      同じグループでは同時に1本しかつかめません。先端の長さがほぼ同じものは、揺れ方がごくわずかに変わることがあります。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Stop PhysBones of hidden clothes</b><br>
      非表示の衣装の PhysBone を停止<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      PhysBones are switched off together with the clothes they move. Done during the upload.<br>
      衣装を非表示にすると、その衣装を動かす PhysBone も一緒に止まります。アップロード時に行います。<br><br>
      <b>Why it helps · 効果</b><br>
      The avatar only calculates what can be seen. This helps most on avatars with many outfits.<br>
      見えている部分だけを計算するため、衣装の多いアバターほど軽くなります。<br><br>
      <b>Stays safe · 安心</b><br>
      They start again as soon as the clothes are shown.<br>
      衣装を表示すると、すぐにまた動き始めます。
    </td>
  </tr>
</table>

### Animator · アニメーター

<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/how-animator.png" width="100%" alt="Animator: before and after">

Both are done during the upload, after Modular Avatar and VRCFury have added their own layers.<br>
どちらもアップロード時に、Modular Avatar と VRCFury がレイヤーを追加した後で行います。

<table>
  <tr>
    <td width="30%" valign="top">
      <b>Merge toggle layers</b><br>
      オン/オフのレイヤーを統合<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      Simple layers of the FX animator become parts of one layer with a <b>Direct Blend Tree</b>: on/off switches, and layers that pick one of several things, such as a nail color.<br>
      FX アニメーターの単純なレイヤーを、<b>Direct Blend Tree</b> を使った1つのレイヤーにまとめます。オン/オフの切り替えと、ネイルの色のように複数から1つを選ぶものが対象です。<br><br>
      <b>Why it helps · 効果</b><br>
      Every layer costs CPU time in every frame, even when nothing changes.<br>
      レイヤーは何も変わらなくても毎フレーム CPU を使います。<br><br>
      <b>Stays safe · 安心</b><br>
      Only layers that depend on nothing but the present value of their parameters are merged. With <b>Keep MMD dances working</b> on, the first three layers stay in place.<br>
      パラメーターの現在の値だけで結果が決まるレイヤーだけを統合します。<b>MMD ダンスに対応したままにする</b>がオンなら、最初の3つのレイヤーはそのままです。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Remove layers that do nothing</b><br>
      効果のないレイヤーを削除<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-low.png" height="20" alt="Low"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      Removes empty layers, layers that only animate things that are not on the avatar, and parameters that nothing reads.<br>
      空のレイヤー、アバターに存在しないものだけを動かすレイヤー、どこからも読まれないパラメーターを削除します。<br><br>
      <b>Why it helps · 効果</b><br>
      An empty layer costs CPU time as well.<br>
      空のレイヤーでも CPU を使うため、その分軽くなります。
    </td>
  </tr>
</table>

### Avatar · アバター

<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/how-avatar.png" width="100%" alt="Avatar: before and after">

<table>
  <tr>
    <td width="30%" valign="top">
      <b>Remove unused objects</b><br>
      未使用のオブジェクトを削除<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-low.png" height="20" alt="Low"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      <b>How · 仕組み</b><br>
      Removes switched-off objects that nothing on the avatar can switch on, renderers without a mesh, and empty objects.<br>
      オフのままでどこからもオンにできないオブジェクト、メッシュのないレンダラー、空のオブジェクトを削除します。<br><br>
      <b>Why it helps · 効果</b><br>
      A smaller avatar with fewer objects.<br>
      アバターの容量とオブジェクト数が減ります。<br><br>
      <b>Stays safe · 安心</b><br>
      Setup objects of other tools stay. Put anything you want to keep into <b>Excluded objects and textures</b>.<br>
      他のツールの設定用オブジェクトは残ります。残したいものは<b>除外するオブジェクトとテクスチャ</b>に入れてください。
    </td>
  </tr>
</table>

### Which preset uses what · プリセットごとの機能

| Function · 機能 | Low | Medium | High |
|---|:---:|:---:|:---:|
| Merge meshes<br>メッシュを結合 |  | ✓ | ✓ |
| Merge accessories without bones too<br>ボーンのない小物も結合 |  |  | ✓ |
| Remove unused Blendshapes<br>未使用のブレンドシェイプを削除 |  | ✓ | ✓ |
| Merge Blendshapes that move together<br>一緒に動くブレンドシェイプを統合 |  | ✓ | ✓ |
| Merge equal materials<br>同じ設定のマテリアルを統合 |  | ✓ | ✓ |
| Merge equal material slots<br>同じマテリアルのスロットを統合 | ✓ | ✓ | ✓ |
| Pack textures into an Atlas<br>テクスチャをアトラス化 |  | ✓ | ✓ |
| Shrink textures: High Quality<br>テクスチャを縮小：High Quality |  | ✓ | ✓ |
| Shrink textures: Compact<br>テクスチャを縮小：Compact |  |  |  |
| Use compact texture formats<br>無駄のないテクスチャ形式を使用 | ✓ | ✓ | ✓ |
| Remove textures of switched-off effects<br>オフの機能のテクスチャを外す | ✓ | ✓ | ✓ |
| Remove unused bones<br>未使用のボーンを削除 | ✓ | ✓ | ✓ |
| Replace _end bones<br>_end ボーンを置き換え | ✓ | ✓ | ✓ |
| Remove PhysBones that do nothing<br>効果のない PhysBone を削除 | ✓ | ✓ | ✓ |
| Merge equal PhysBones<br>同じ設定の PhysBone を統合 |  | ✓ | ✓ |
| Also merge PhysBones that can be grabbed<br>つかめる PhysBone も統合 |  |  | ✓ |
| Stop PhysBones of hidden clothes<br>非表示の衣装の PhysBone を停止 |  | ✓ | ✓ |
| Merge toggle layers<br>オン/オフのレイヤーを統合 |  | ✓ | ✓ |
| Remove layers that do nothing<br>効果のないレイヤーを削除 | ✓ | ✓ | ✓ |
| Remove unused objects<br>未使用のオブジェクトを削除 | ✓ | ✓ | ✓ |

<a name="with-other-optimizers"></a>

## With other optimizers · 他の最適化ツールと一緒に使う

Other optimizers can stay on the avatar. Poko Optimized Tool finds them by itself, leaves some steps to them, and does the rest. You do not have to set anything.<br>
他の最適化ツールは付けたままで大丈夫です。Poko Optimized Tool が自動で見つけ、一部の処理を任せて、残りを行います。設定は必要ありません。

<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/order.png" width="100%" alt="Order during the upload: Poko optimizes the outfits, then Modular Avatar and VRCFury, then Poko again for FX layers and the last mesh step, then Avatar Compressor, AAO and d4rkAvatarOptimizer">

With **Create Clone Avatar**, step 1 is already done when the clone is made. The other steps follow when you upload it.<br>
**Create Clone Avatar** では、1 はクローンを作るときに済んでいます。残りはアップロード時に行います。

| Step · 処理 | Poko alone<br>Poko だけ | + Avatar Compressor | + d4rkAvatarOptimizer | + AAO |
|---|:---:|:---:|:---:|:---:|
| Mesh, Material, Bone and PhysBone of the outfits<br>衣装のメッシュ・マテリアル・ボーン・PhysBone | Poko | Poko | Poko | Poko |
| Textures · テクスチャ | Poko | Poko, then Compressor for the rest<br>残りは Compressor | Poko | Poko |
| Merge and remove FX layers<br>FX レイヤーの統合と削除 | Poko | Poko | **d4rk** | **AAO** |
| Stop PhysBones of hidden clothes<br>非表示の衣装の PhysBone を停止 | Poko | Poko | **d4rk** | Poko |
| Last mesh step, with all outfits in place<br>全衣装がそろった後の最後のメッシュ処理 | Poko | Poko | **d4rk** | **AAO** |

The table shows who is in charge of a step. What the other tool really does depends on its own settings.<br>
表は、どのツールが担当するかを示します。実際に行う内容は、それぞれのツールの設定によって変わります。

<table>
  <tr>
    <td width="30%" valign="top">
      <b><a href="https://github.com/Limitex/avatar-compressor">Avatar Compressor</a></b><br><br>
      Textures · テクスチャ
    </td>
    <td valign="top">
      <b>Poko still does · Poko が行うこと</b><br>
      Everything. Textures that Poko has made or checked are put on the list of exceptions of Avatar Compressor for the upload, so they are not shrunk a second time.<br>
      すべての処理を行います。Poko が作成・確認したテクスチャは、アップロード時に Avatar Compressor の除外リストへ入るため、二重に縮小されません。<br><br>
      <b>Left to it · 任せること</b><br>
      All textures that are not optimized yet.<br>
      まだ最適化されていないテクスチャ。<br><br>
      <b>Good to know · 補足</b><br>
      The avatar can end up larger than with Avatar Compressor alone, because Poko keeps every texture as large as its visible detail needs. For a smaller avatar, turn off both <b>Shrink textures</b> options in Poko. Avatar Compressor then shrinks the textures that are not on an Atlas, but they can lose detail.<br>
      Poko は見える細部に必要な大きさを残すため、Avatar Compressor だけの場合より大きくなることがあります。もっと小さくしたいときは、Poko の<b>テクスチャを縮小</b>を2つともオフにしてください。アトラスに入っていないテクスチャを Avatar Compressor が縮小しますが、細部が失われることがあります。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b><a href="https://github.com/d4rkc0d3r/d4rkAvatarOptimizer">d4rkAvatarOptimizer</a></b><br><br>
      Mesh, Material, FX · メッシュ、マテリアル、FX
    </td>
    <td valign="top">
      <b>Poko still does · Poko が行うこと</b><br>
      Meshes, materials, textures, bones and PhysBones of the outfits, before d4rkAvatarOptimizer starts.<br>
      d4rkAvatarOptimizer が動く前に、衣装のメッシュ・マテリアル・テクスチャ・ボーン・PhysBone を処理します。<br><br>
      <b>Left to it · 任せること</b><br>
      FX layers, PhysBones of hidden clothes, and the last mesh step.<br>
      FX レイヤー、非表示の衣装の PhysBone、最後のメッシュ処理。<br><br>
      <b>Good to know · 補足</b><br>
      It only works in a real upload, so its effect is missing in the numbers of the window and in the Benchmark.<br>
      実際のアップロードでしか動かないため、その効果は画面の数値にも Benchmark にも含まれません。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b><a href="https://github.com/anatawa12/AvatarOptimizer">AAO: Avatar Optimizer</a></b><br><br>
      Mesh, PhysBone, FX · メッシュ、PhysBone、FX
    </td>
    <td valign="top">
      <b>Poko still does · Poko が行うこと</b><br>
      Meshes, materials, textures, bones and PhysBones of the outfits, and stopping PhysBones of hidden clothes.<br>
      衣装のメッシュ・マテリアル・テクスチャ・ボーン・PhysBone の処理と、非表示の衣装の PhysBone の停止。<br><br>
      <b>Left to it · 任せること</b><br>
      FX layers and the last mesh step, when <b>AAO Trace And Optimize</b> is on the avatar.<br>
      <b>AAO Trace And Optimize</b> が付いている場合、FX レイヤーと最後のメッシュ処理。<br><br>
      <b>Good to know · 補足</b><br>
      Its effect is missing in the numbers of the window, but the Benchmark includes it. AAO can also remove polygons that are hidden under clothes, which Poko does not do.<br>
      その効果は画面の数値には含まれませんが、Benchmark には含まれます。AAO は服の下に隠れたポリゴンも削除できます。これは Poko にはない機能です。
    </td>
  </tr>
</table>

- The **Advanced** view lists the optimizers it has found, and what is left to each of them.<br>**詳細**表示に、見つかったツールと、それぞれに任せる内容が表示されます。
- Remove the component of the other tool, and Poko does these steps itself again.<br>他のツールのコンポーネントを外すと、その処理は再び Poko が行います。
- Try all outfits and menus once after the upload, above all when several optimizers work together.<br>特に複数の最適化ツールを使うときは、アップロード後にすべての衣装とメニューを一度試してください。

<a name="requirements"></a>

## Requirements · 必要なもの

| | Version |
|---|---|
| Unity | 2022.3 or newer |
| VRChat SDK - Avatars | 3.7.0 or newer |
| [NDMF](https://github.com/bdunderscore/ndmf) (optional, recommended) | 1.8.0 or newer |
| [Modular Avatar](https://github.com/bdunderscore/modular-avatar) (optional, recommended) | A version that works with the NDMF above |

<a name="installation"></a>

## Installation · インストール

Back up your Unity project first, then choose **one** of the two ways.<br>先に Unity プロジェクトをバックアップし、2つの方法の**どちらか1つ**を選んでください。

<a name="vcc-recommended"></a>

### VCC (recommended) · VCC（おすすめ）

Repository link for the VRChat Creator Companion:<br>VRChat Creator Companion 用のリポジトリリンク：

```
https://pokomiko.github.io/Poko-Optimize-Tool/index.json
```

1. Open **[the VCC page of this tool](https://pokomiko.github.io/Poko-Optimize-Tool/)** and press **Add to VCC**. VCC opens and asks you to confirm.<br>[**このツールの VCC ページ**](https://pokomiko.github.io/Poko-Optimize-Tool/) を開き、**Add to VCC** を押します。VCC が開くので、確認して追加します。

   Or add it by hand: in VCC, open **Settings > Packages > Add Repository**, paste the link above, press **Add** and confirm.<br>手動の場合：VCC の **Settings > Packages > Add Repository** に上のリンクを貼り付け、**Add** を押して確認します。
2. In VCC, open **Projects** and press **Manage Project** on your avatar project.<br>VCC の **Projects** で、アバターのプロジェクトの **Manage Project** を押します。
3. Find **Poko Optimized Tool** in the list and press **+**.<br>一覧から **Poko Optimized Tool** を探し、**+** を押します。
4. Open the project and start the tool from **Tools > Poko Optimized Tool**.<br>プロジェクトを開き、**Tools > Poko Optimized Tool** から起動します。

ALCOM can use the same link.<br>ALCOM でも同じリンクを使えます。

**Update:** choose the newer version in **Manage Project**.<br>**更新：** **Manage Project** で新しいバージョンを選びます。

<a name="unity-package"></a>

### Unity package · Unity パッケージ

1. Download the latest `Poko Optimized Tool vX.X.X.unitypackage` from [Releases](../../releases/latest).<br>[Releases](../../releases/latest) から最新の `.unitypackage` をダウンロードします。
2. Open your avatar project in Unity and drag the file into the **Project** window.<br>Unity でアバターのプロジェクトを開き、ファイルを **Project** ウィンドウにドラッグします。
3. Press **Import**, then open the tool from **Tools > Poko Optimized Tool**.<br>**Import** を押し、**Tools > Poko Optimized Tool** から開きます。

**Update:** import the newer `.unitypackage` over the old version. Your clones in `Generated` stay. The tool also stays in the folder it is in now.<br>**更新：** 新しい `.unitypackage` を上書きでインポートします。`Generated` 内のクローンは残ります。ツールも今のフォルダーに残ります。

The window tells you when there is a newer version. While it is open, it reads the public version list of this tool on GitHub at most once a day. Nothing about you, your project or your avatar is sent.<br>新しいバージョンが出ると画面に表示されます。画面を開いている間、GitHub の公開バージョン一覧を1日に1回まで読み込みます。あなたやプロジェクト、アバターの情報は送信しません。

<a name="changing-from-the-unity-package-to-vcc"></a>

### Changing from the Unity package to VCC · Unity パッケージから VCC への切り替え

Do not keep both in one project, or Unity shows errors. Close Unity and delete everything in `Assets/pokomiko/Poko Optimized Tool` (up to 1.2.1: `Assets/Poko Optimized Tool`) **except** the folder `Generated` and `Generated.meta`, then add the tool in VCC. `Generated` holds the meshes and textures of your clones.<br>1つのプロジェクトに両方を入れると、Unity でエラーが出ます。Unity を閉じ、`Generated` フォルダーと `Generated.meta` **以外**の `Assets/pokomiko/Poko Optimized Tool`（1.2.1 以前は `Assets/Poko Optimized Tool`）の中身をすべて削除してから、VCC で追加してください。`Generated` にはクローンのメッシュとテクスチャが入っています。

<a name="manual-installation"></a>

## Manual Installation · 手動インストール

Use this if you want to install from the source code.<br>ソースコードからインストールする場合の方法です。

1. Press **Code > Download ZIP** on this page and unpack it, or clone the repository.<br>このページの **Code > Download ZIP** を押して展開するか、リポジトリをクローンします。
2. Create the folder `Assets/pokomiko/Poko Optimized Tool` in your Unity project.<br>Unity プロジェクトに `Assets/pokomiko/Poko Optimized Tool` フォルダーを作ります。
3. Copy everything into it, including the `.meta` files, so that `package.json` is at `Assets/pokomiko/Poko Optimized Tool/package.json`.<br>`.meta` ファイルも含めてすべてコピーし、`package.json` が `Assets/pokomiko/Poko Optimized Tool/package.json` にあるようにします。
4. Go back to Unity and wait until it has compiled.<br>Unity に戻り、コンパイルが終わるまで待ちます。

Keep exactly this folder name and place. The tool stores the files of your clones in `Assets/pokomiko/Poko Optimized Tool/Generated`, also when it was installed with VCC. Clones made with 1.2.1 or older keep their files in `Assets/Poko Optimized Tool/Generated` and still work.<br>フォルダーの名前と場所は変えないでください。VCC でインストールした場合も、クローンのファイルは `Assets/pokomiko/Poko Optimized Tool/Generated` に保存されます。1.2.1 以前で作ったクローンのファイルは `Assets/Poko Optimized Tool/Generated` に残り、そのまま使えます。

**Uninstall:** first press **Revert** on every avatar and outfit that uses the tool. Then remove the package in VCC, if you installed it there, and delete the folder `Assets/pokomiko/Poko Optimized Tool`, and `Assets/Poko Optimized Tool` if you have it. Clones and outfit copies lose their meshes and textures when `Generated` is deleted.<br>**アンインストール：** 先に、このツールを使ったすべてのアバターと衣装で **Revert** を押します。次に、VCC で入れた場合は VCC でパッケージを削除し、`Assets/pokomiko/Poko Optimized Tool` フォルダーと、あれば `Assets/Poko Optimized Tool` フォルダーを削除します。`Generated` を削除すると、クローンと衣装のコピーはメッシュとテクスチャを失います。

<a name="usage"></a>

## Usage · 使い方

<a name="optimize-an-avatar"></a>

### Optimize an avatar · アバターを最適化

1. Open **Tools > Poko Optimized Tool** and drag your avatar from the scene into the **Avatar** field.<br>**Tools > Poko Optimized Tool** を開き、シーンのアバターを**アバター**欄にドラッグします。
2. Choose a **Preset**.<br>**プリセット**を選びます。
3. The simple view creates a clone. For Apply on Upload, switch to **Advanced** and choose it in **How to use it**.<br>シンプル表示ではクローンを作ります。Apply on Upload を使うときは**詳細**に切り替え、**使い方を選ぶ**で選択します。
4. Press **Create Clone Avatar**. Apply on Upload is active as soon as you choose it; there, **Preview** is optional and shows beforehand what the upload will do.<br>**Create Clone Avatar** を押します。Apply on Upload は選ぶだけで有効になります。その場合の **Preview** は任意で、アップロード時の結果を先に確認できます。
5. Look at the **Result**, drag the line in **Compare the look**, and try all outfits and menus once.<br>**結果**を見て、**見た目を比べる**の線を動かし、すべての衣装とメニューを一度試します。
6. Upload with the VRChat SDK as usual:<br>いつもどおり VRChat SDK でアップロードします。
   - With **Create Clone Avatar**, upload the clone. It becomes a new avatar unless you turn on **Keep the avatar ID on the clone**.<br>**Create Clone Avatar** ではクローンをアップロードします。**クローンにアバター ID を引き継ぐ**をオンにしない限り、新しいアバターになります。
   - With **Apply on Upload**, upload the original. The preview clone does not have to be uploaded.<br>**Apply on Upload** では元のアバターをアップロードします。プレビュー用のクローンをアップロードする必要はありません。

<a name="optimize-a-single-outfit"></a>

### Optimize a single outfit · 衣装だけを最適化

1. In the **Outfit** card, press **Choose** or drag in an outfit from the avatar or a `.prefab` file.<br>**衣装**カードで**選ぶ**を押すか、アバター内の衣装または `.prefab` ファイルをドラッグします。
2. Choose the preset for outfits in the same card.<br>同じカードで衣装用のプリセットを選びます。
3. Press **Optimize this outfit**. The copy `Name (Optimized)` appears next to the original.<br>**この衣装を最適化**を押すと、元の衣装の隣に `名前 (Optimized)` というコピーができます。
4. To wear the copy, delete the old outfit and give the copy its name, so that menus and animations find it. Keep a backup.<br>コピーを着せるには、元の衣装を削除し、コピーに同じ名前を付けます。メニューとアニメーションがそのまま使えます。バックアップを残してください。

<a name="compare-two-avatars"></a>

### Compare two avatars · 2つのアバターを比較

1. In the **Benchmark** card, put the avatar before optimizing into **Before** and the optimized one into **After**.<br>**Benchmark** カードの**最適化前**に元のアバター、**最適化後**に最適化したアバターを入れます。
2. Press **Start Benchmark**. Green needs less than before, red needs more.<br>**Benchmark を開始**を押します。緑は以前より少なく、赤は多いことを示します。

When **After** is empty, a hidden copy is optimized just for the benchmark. The times come from your computer in the Unity Editor and are only for comparing.<br>**最適化後**が空なら、ベンチマークのためだけに見えないコピーを最適化します。時間は自分のパソコンの Unity エディターで測ったもので、比較用の目安です。

<a name="when-something-looks-wrong"></a>

### When something looks wrong · 見た目がおかしいとき

- Put the object into **Excluded objects and textures**, or choose a lower preset, and create the clone again.<br>そのオブジェクトを**除外するオブジェクトとテクスチャ**に入れるか、低いプリセットを選び、クローンを作り直します。
- Press **Debug**, then **Copy**, and add the text to your [issue](../../issues).<br>**Debug**、**Copy** の順に押し、その内容を [Issue](../../issues) に貼り付けてください。

<a name="recommended"></a>

## Recommended · おすすめ

- **Start with Medium.** Choose High when the avatar has many ribbons and skirts, or is close to the limit of 256 PhysBones.<br>**まずは Medium から。** リボンやスカートが多いときや、PhysBone の上限 256 に近いときは High を選びます。
- **Set up outfits with Modular Avatar**, so the tool can see which parts belong together.<br>**衣装は Modular Avatar で設定。** どのパーツが同じ衣装か、ツールが判断できます。
- **Unlock Poiyomi materials** before optimizing, so their textures can be packed.<br>**Poiyomi のマテリアルは最適化の前にロック解除。** テクスチャをまとめられるようになります。
- **Use Apply on Upload for avatars you change often.** The VRChat SDK then counts the PhysBones that are left after optimizing.<br>**よく変更するアバターには Apply on Upload。** VRChat SDK も、最適化後に残る PhysBone の数で数えます。
- **Keep the `Generated` folder** as long as you use a clone. Folders that are not used any more are shown with a **Clean up** button.<br>クローンを使っている間は **`Generated` フォルダーを残してください。** 使われなくなったフォルダーには**削除**ボタンが表示されます。
- **Other optimizers can stay on the avatar.** Avatar Compressor leaves the textures alone that this tool has taken care of. If d4rkAvatarOptimizer or AAO: Avatar Optimizer is on the avatar, FX layers and the last mesh step are left to it. The window lists them, because the numbers it shows do not include their work. More in [With other optimizers](#with-other-optimizers).<br>**他の最適化ツールは付けたままで大丈夫。** Avatar Compressor は、このツールが処理したテクスチャを変更しません。d4rkAvatarOptimizer や AAO: Avatar Optimizer が付いている場合、FX レイヤーと最後のメッシュ処理はそちらに任せます。表示する数値にはそれらの処理が含まれないため、画面に一覧を表示します。詳しくは[他の最適化ツールと一緒に使う](#with-other-optimizers)をご覧ください。

<a name="license"></a>

## License · ライセンス

[MIT License](LICENSE.txt), Copyright (c) 2026 pokomiko.

The fonts in `Editor/UI/Fonts` have their own license, the SIL Open Font License 1.1. See [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).<br>`Editor/UI/Fonts` のフォントには、別のライセンス（SIL Open Font License 1.1）が適用されます。[THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt) をご覧ください。

<a name="author"></a>

## Author · 作者

**pokomiko**

<a name="credits"></a>

## Credits · クレジット

This tool has learned from these projects, all under the MIT License. Thank you!<br>このツールは、次のプロジェクト（すべて MIT License）から学びました。ありがとうございます！

| Project | Author | What it taught |
|---|---|---|
| [Avatar Compressor](https://github.com/Limitex/avatar-compressor) | Limitex | Sizes that follow the detail of a texture, the preset High Quality |
| [d4rkAvatarOptimizer](https://github.com/d4rkc0d3r/d4rkAvatarOptimizer) | d4rkpl4y3r | Optimizing on upload, merging toggle layers |
| [AAO: Avatar Optimizer](https://github.com/anatawa12/AvatarOptimizer) | anatawa12 | Merging PhysBones, the PhysBone count of the VRChat SDK |
| [NDMF](https://github.com/bdunderscore/ndmf) and [Modular Avatar](https://github.com/bdunderscore/modular-avatar) | bd_ | Changing an avatar without touching the original |
| [lilToon](https://github.com/lilxyzw/lilToon) | lilxyzw | What every texture slot does |

Fonts: [Mitr](https://github.com/cadsondemak/mitr), [M PLUS Rounded 1c](https://fonts.google.com/specimen/M+PLUS+Rounded+1c), [Jua](https://fonts.google.com/specimen/Jua) and [ZCOOL KuaiLe](https://github.com/googlefonts/zcool-kuaile).

None of these authors are involved in this tool or responsible for it. Poko Optimized Tool is not affiliated with VRChat Inc.<br>これらの作者はこのツールに関与しておらず、責任も負いません。Poko Optimized Tool は VRChat Inc. とは関係ありません。
