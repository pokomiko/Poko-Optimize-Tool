<p align="center">
  <img src="Icon.png" width="128" alt="Poko Optimized Tool icon">
</p>

<h1 align="center">Poko Optimized Tool</h1>

<p align="center">
  <b>Let's tidy up your avatar's closet</b><br>
  So many outfits, such a heavy avatar. Poko folds everything neatly,<br>
  so it looks the same and weighs less. Your original stays just as you left it.
</p>

<p align="center">
  <b>アバターのクローゼット、お片づけしよう</b><br>
  衣装が増えて重くなったアバターを、見た目はそのままで軽くします。<br>
  元のアバターはそのまま残ります。
</p>

<p align="center">
  <a href="https://pokomiko.github.io/Poko-Optimize-Tool/video/promo.mp4"><picture><source type="image/avif" srcset="https://pokomiko.github.io/Poko-Optimize-Tool/images/promo.avif"><img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/promo.webp" width="720" alt="Promo video: an avatar with many outfits becomes lighter and looks the same"></picture></a><br>
  <a href="https://pokomiko.github.io/Poko-Optimize-Tool/video/promo.mp4">Watch with sound, 45 seconds · 音声付きで見る（45秒）</a>
</p>

<p align="center">
  <b><a href="https://pokomiko.github.io/Poko-Optimize-Tool/">Add to VCC · VCC に追加</a></b> &nbsp;|&nbsp;
  <b><a href="../../releases/latest">Download · ダウンロード</a></b><br><br>
  <a href="#installation">Install インストール</a> ·
  <a href="#usage">How to use 使い方</a> ·
  <a href="#how-each-function-works">How it works 仕組み</a> ·
  <a href="#quest-support">Quest</a> ·
  <a href="#with-other-optimizers">Other tools 他ツール</a> ·
  <a href="CHANGELOG.md">What's new 履歴</a>
</p>

<p align="center">
  <a href="LICENSE.txt"><img src="https://img.shields.io/badge/License-MIT-A9D8F5?style=flat&amp;labelColor=5B6B8C" alt="License: MIT"></a>
  <a href="../../releases/latest"><img src="https://img.shields.io/github/v/release/pokomiko/Poko-Optimize-Tool?label=release&amp;color=CDB9F2&amp;style=flat&amp;labelColor=5B6B8C" alt="Latest release"></a>
  <a href="../../releases/latest"><img src="https://img.shields.io/github/downloads/pokomiko/Poko-Optimize-Tool/latest/total?label=downloads%40latest&amp;color=F9C2DA&amp;style=flat&amp;labelColor=5B6B8C" alt="Downloads of the latest release"></a>
  <a href="../../releases"><img src="https://img.shields.io/github/downloads/pokomiko/Poko-Optimize-Tool/total?label=downloads%40total&amp;color=A9D8F5&amp;style=flat&amp;labelColor=5B6B8C" alt="Downloads of all releases"></a>
  <a href="#requirements"><img src="https://img.shields.io/badge/Unity-2022.3%2B-CDB9F2?style=flat&amp;labelColor=5B6B8C" alt="Unity 2022.3 or newer"></a>
  <a href="https://pokomiko.github.io/Poko-Optimize-Tool/"><img src="https://img.shields.io/badge/VCC-Add-F9C2DA?style=flat&amp;labelColor=5B6B8C" alt="Add to VCC"></a>
</p>

<a name="languages"></a>

<p align="center">
  Poko speaks six languages · Poko が話せる6つのことば<br>
  <b>English · 日本語 · 한국어 · 简体中文 · 繁體中文 · Thai</b>
</p>

<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/divider.png" width="100%" alt="">

<a name="concept"></a>

VRChat avatars collect clothes. Every dress brings its own meshes, materials, textures and PhysBones, and it all piles up. Poko is a Unity tool that puts it in order: it joins what belongs together, shrinks textures that are larger than anyone can see, and takes out what nothing uses.<br>VRChat のアバターには、いつの間にか服が増えていきます。服ごとにメッシュ、マテリアル、テクスチャ、PhysBone が付いてきて、どんどん積み重なっていきます。Poko は、その片づけを引き受ける Unity のツールです。一緒にできるものはまとめ、誰にも見えないほど大きいテクスチャは小さくし、使われていないものは取り除きます。

It has one rule: your avatar should still look and move like your avatar. No preset reduces polygons, and if a merge makes something look different, Poko puts it back.<br>ルールはひとつ。見た目も動きも、あなたのアバターのままであること。どのプリセットもポリゴンは減らしません。まとめて見た目が変わったところは、元に戻します。

<a name="before-and-after"></a>

## <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/tag-dress.svg" height="44" align="absmiddle" alt=""> Before and after · くらべてみよう

An example avatar with two outfits, tidied up with the preset **High**. 30 meshes became 12, and the GPU has 61 % less to do. Green is less than before, red is more.<br>衣装が2つあるサンプルアバターを、プリセット **High** で片づけた結果です。メッシュは 30 から 12 に、GPU の負荷は 61 % 減りました。緑は減ったところ、赤は増えたところです。

<p align="center">
  <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/benchmark.png" alt="Benchmark of the example avatar before and after: CPU 18 % less, GPU 61 % less, texture memory 38 % less, 30 meshes became 12, triangles are the same">
</p>

<sub>Measured in the Unity Editor with an NVIDIA GeForce RTX 4090. Your numbers depend on your avatar and your computer.<br>NVIDIA GeForce RTX 4090 を使い、Unity エディターで測定しました。数値はアバターとパソコンによって変わります。</sub>

<a name="installation"></a>

## <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/tag-hanger.svg" height="44" align="absmiddle" alt=""> Install · インストール

<a name="requirements"></a>

You need Unity 2022.3 or newer and VRChat SDK - Avatars 3.7.0 or newer. [NDMF](https://github.com/bdunderscore/ndmf) 1.8.0 or newer and a [Modular Avatar](https://github.com/bdunderscore/modular-avatar) that fits it are optional, but Poko works best with them. Back up your project first.<br>Unity 2022.3 以降と、VRChat SDK - Avatars 3.7.0 以降が必要です。[NDMF](https://github.com/bdunderscore/ndmf) 1.8.0 以降と、それに対応した [Modular Avatar](https://github.com/bdunderscore/modular-avatar) はなくても動きますが、あると一番よく働きます。先にプロジェクトをバックアップしてください。

<a name="vcc-recommended"></a>

### With VCC (recommended) · VCC で入れる（おすすめ）

1. Open [the VCC page of Poko](https://pokomiko.github.io/Poko-Optimize-Tool/) and press **Add to VCC**. VCC opens and asks you to confirm.<br>[Poko の VCC ページ](https://pokomiko.github.io/Poko-Optimize-Tool/)を開いて **Add to VCC** を押します。VCC が開くので、確認して追加します。
2. In VCC, go to **Projects** and press **Manage Project** on your avatar project.<br>VCC の **Projects** で、アバターのプロジェクトの **Manage Project** を押します。
3. Find **Poko Optimized Tool** in the list and press **+**.<br>一覧から **Poko Optimized Tool** を探して **+** を押します。
4. Open the project. Poko is waiting in **Tools > Poko Optimized Tool**.<br>プロジェクトを開くと、**Tools > Poko Optimized Tool** で待っています。

Is the button shy? Add this link by hand in **Settings > Packages > Add Repository**. ALCOM takes the same link.<br>ボタンが動かないときは、**Settings > Packages > Add Repository** にこのリンクを貼り付けてください。ALCOM でも同じリンクを使えます。

```
https://pokomiko.github.io/Poko-Optimize-Tool/index.json
```

To update, choose the newer version in **Manage Project**.<br>更新するときは、**Manage Project** で新しいバージョンを選びます。

<a name="unity-package"></a>

<details>
<summary><b>With a Unity package · Unity パッケージで入れる</b></summary>
<br>

1. Download the newest `.unitypackage` from [Releases](../../releases/latest).<br>[Releases](../../releases/latest) から最新の `.unitypackage` をダウンロードします。
2. Open your avatar project and drag the file into the **Project** window.<br>アバターのプロジェクトを開き、ファイルを **Project** ウィンドウにドラッグします。
3. Press **Import**, then open **Tools > Poko Optimized Tool**.<br>**Import** を押し、**Tools > Poko Optimized Tool** を開きます。

To update, import the newer package over the old version. Your clones in `Generated` stay, and the tool stays in the folder it is in now.<br>更新するときは、新しいパッケージを上からインポートします。`Generated` 内のクローンは残り、ツールも今のフォルダーに残ります。

</details>

<a name="changing-from-the-unity-package-to-vcc"></a>

<details>
<summary><b>Moving from the Unity package to VCC · Unity パッケージから VCC に切り替える</b></summary>
<br>

Two copies of Poko in one project make Unity show errors, so the old one has to move out first. Close Unity and delete everything in `Assets/pokomiko/Poko Optimized Tool` (up to 1.2.1: `Assets/Poko Optimized Tool`) **except** the folder `Generated` and `Generated.meta`. Then add Poko in VCC. `Generated` holds the meshes and textures of your clones.<br>1つのプロジェクトに Poko が2つあると、Unity でエラーが出ます。先に古い方を片づけましょう。Unity を閉じ、`Assets/pokomiko/Poko Optimized Tool`（1.2.1 以前は `Assets/Poko Optimized Tool`）の中身を、`Generated` フォルダーと `Generated.meta` **以外**すべて削除してから、VCC で追加してください。`Generated` にはクローンのメッシュとテクスチャが入っています。

</details>

<a name="manual-installation"></a>

<details>
<summary><b>From the source code · ソースコードから入れる</b></summary>
<br>

1. Press **Code > Download ZIP** on this page and unpack it, or clone the repository.<br>このページの **Code > Download ZIP** を押して展開するか、リポジトリをクローンします。
2. Create the folder `Assets/pokomiko/Poko Optimized Tool` in your Unity project.<br>Unity プロジェクトに `Assets/pokomiko/Poko Optimized Tool` フォルダーを作ります。
3. Copy everything into it, including the `.meta` files, so that `package.json` is at `Assets/pokomiko/Poko Optimized Tool/package.json`.<br>`.meta` ファイルも含めてすべてコピーし、`package.json` が `Assets/pokomiko/Poko Optimized Tool/package.json` にあるようにします。
4. Go back to Unity and let it compile.<br>Unity に戻り、コンパイルが終わるまで待ちます。

</details>

<details>
<summary><b>Where the files live, and how to uninstall · ファイルの場所とアンインストール</b></summary>
<br>

Please keep the folder name and place. The files of your clones are in `Assets/pokomiko/Poko Optimized Tool/Generated`, also with VCC. Clones from 1.2.1 or older keep theirs in `Assets/Poko Optimized Tool/Generated` and still work.<br>フォルダーの名前と場所は変えないでください。クローンのファイルは、VCC で入れた場合も `Assets/pokomiko/Poko Optimized Tool/Generated` にあります。1.2.1 以前で作ったクローンのファイルは `Assets/Poko Optimized Tool/Generated` に残り、そのまま使えます。

To uninstall, first press **Revert** on every avatar and outfit that uses Poko. Then remove the package in VCC, if you installed it there, and delete `Assets/pokomiko/Poko Optimized Tool`, and `Assets/Poko Optimized Tool` if you have it. Clones and outfit copies lose their meshes and textures when `Generated` is deleted.<br>アンインストールするときは、先に Poko を使ったすべてのアバターと衣装で **Revert** を押します。次に、VCC で入れた場合は VCC でパッケージを削除し、`Assets/pokomiko/Poko Optimized Tool` と、あれば `Assets/Poko Optimized Tool` を削除します。`Generated` を削除すると、クローンと衣装のコピーはメッシュとテクスチャを失います。

While the window is open, it looks at the public version list of Poko on GitHub at most once a day, so it can tell you about a newer version. Nothing about you, your project or your avatar is sent.<br>画面を開いている間、新しいバージョンをお知らせするために、GitHub の公開バージョン一覧を1日に1回まで読み込みます。あなたやプロジェクト、アバターの情報は送信しません。

</details>

<a name="usage"></a>

## <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/tag-bow.svg" height="44" align="absmiddle" alt=""> Your first tidy-up · はじめてのお片づけ

<a name="optimize-an-avatar"></a>

1. Open **Tools > Poko Optimized Tool** and drag your avatar from the scene into the **Avatar** field.<br>**Tools > Poko Optimized Tool** を開き、シーンのアバターを**アバター**欄にドラッグします。
2. Pick a **Preset**. Not sure? Medium.<br>**プリセット**を選びます。迷ったら Medium で。
3. Press **Create Clone Avatar**. A lighter copy appears next to the original.<br>**Create Clone Avatar** を押すと、元のアバターの隣に軽くなったコピーができます。
4. Look at the **Result** and drag the line in **Compare the look**. Then try on all outfits and menus once.<br>**結果**を見て、**見た目を比べる**の線を動かしてみましょう。そのあと、すべての衣装とメニューを一度試します。
5. Upload the clone with the VRChat SDK as usual. It becomes a new avatar, unless you turn on **Keep the avatar ID on the clone**.<br>いつもどおり VRChat SDK でクローンをアップロードします。**クローンにアバター ID を引き継ぐ**をオンにしない限り、新しいアバターになります。

<a name="compare-the-look"></a>

### Spot the difference · まちがい探し

Poko photographs your avatar before and after tidying up, from the same place and in the same light. Drag the line across the picture and look for what changed. Ideally you find nothing. The buttons above the picture switch between the whole avatar from the front, a closer look at the face, the clothes on the body, and the back.<br>Poko は片づけの前と後に、同じ位置、同じ光でアバターを撮影します。画像の上で線を左右に動かして、変わったところを探してみてください。何も見つからなければ大成功です。画像の上のボタンで、正面、顔のアップ、体の服、背面を切り替えられます。

<p align="center">
  <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/compare-look.png" width="420" alt="Compare the look: the face of an avatar with a line between before and after, and below it the numbers: 116 meshes became 48, 173 material slots became 105, texture memory went from 452.5 to 318 MB">
</p>

Below the picture you see what the tidying brought. This is Ciel with the preset **Medium**: 116 meshes became 48, and the textures need 318 MB instead of 452.5. FX layers say **on upload**, because Poko only sorts those while the avatar is being uploaded.<br>画像の下には、片づけの成果が並びます。これはプリセット **Medium** で片づけた Ciel です。メッシュは 116 から 48 に、テクスチャは 452.5 MB から 318 MB になりました。FX レイヤーの**アップロード時**は、アップロード中に整理されるという意味です。

The pictures show what was switched on in the scene. To check another outfit, put it on both avatars and press the round arrow to take new ones.<br>写るのは、そのときシーンで表示していたものです。ほかの衣装を確かめるときは、両方のアバターに着せてから、丸い矢印で撮り直してください。

<a name="two-ways-to-use-it"></a>

### No clone, please · クローンを作りたくないとき

If you change your avatar often, use **Apply on Upload** instead. Switch to **Advanced** and choose it in **How to use it**. Poko then tidies up by itself during every upload, and your scene stays as it is. You upload the original. **Preview** shows beforehand what will happen, and that preview does not have to be uploaded.<br>アバターをよく変更するなら、**Apply on Upload** が便利です。**詳細**に切り替えて、**使い方を選ぶ**で選択します。アップロードのたびに Poko が自動で片づけ、シーンはそのままです。アップロードするのは元のアバター。**Preview** で結果を先に見られます。プレビューをアップロードする必要はありません。

Changed your mind? **Revert** removes the clone and its files, or the component.<br>やっぱりやめたいときは **Revert**。クローンとそのファイル、またはコンポーネントを取り除きます。

<a name="optimize-a-single-outfit"></a>

<details>
<summary><b>Just one outfit · 衣装1つだけ</b></summary>
<br>

1. In the **Outfit** card, press **Choose**, or drag in an outfit from the avatar or a `.prefab` file.<br>**衣装**カードで**選ぶ**を押すか、アバター内の衣装または `.prefab` ファイルをドラッグします。
2. Pick the preset for outfits in the same card.<br>同じカードで衣装用のプリセットを選びます。
3. Press **Optimize this outfit**. The copy `Name (Optimized)` appears next to the original.<br>**この衣装を最適化**を押すと、元の衣装の隣に `名前 (Optimized)` というコピーができます。
4. To wear the copy, delete the old outfit and give the copy its name, so menus and animations find it. Keep a backup.<br>コピーを着せるには、元の衣装を削除し、コピーに同じ名前を付けます。メニューとアニメーションがそのまま使えます。バックアップを残してください。

</details>

<a name="compare-two-avatars"></a>

<details>
<summary><b>Put two avatars on the scale · 2つのアバターを比べる</b></summary>
<br>

In the **Benchmark** card, put the avatar before optimizing into **Before**, the optimized one into **After**, and press **Start Benchmark**. Poko compares CPU, GPU and texture memory. Green needs less than before, red needs more.<br>**Benchmark** カードの**最適化前**に元のアバター、**最適化後**に最適化したアバターを入れ、**Benchmark を開始**を押します。CPU・GPU・テクスチャメモリを比べます。緑は以前より少なく、赤は多いことを示します。

When **After** is empty, a hidden copy is optimized just for the benchmark. The times come from your computer in the Unity Editor and are only for comparing.<br>**最適化後**が空なら、ベンチマークのためだけに見えないコピーを最適化します。時間は自分のパソコンの Unity エディターで測ったもので、比較用の目安です。

</details>

<a name="features"></a><a name="presets"></a>

## <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/tag-button.svg" height="44" align="absmiddle" alt=""> How tidy do you want it? · どこまで片づける？

| Preset · プリセット | What you get · 内容 |
|---|---|
| **Low** | A quick dusting. Only cleans up, meshes and different materials stay separate<br>軽くお掃除。整理だけして、メッシュと異なるマテリアルは分かれたまま |
| **Medium** | Also folds meshes, materials, textures, PhysBones and toggle layers together. Recommended for most avatars<br>メッシュ・マテリアル・テクスチャ・PhysBone・切り替えレイヤーもまとめます。ほとんどのアバターにおすすめ |
| **High** | Also takes accessories without bones and PhysBones that can be grabbed. Only one ribbon of each merged group can be grabbed at a time<br>ボーンのない小物と、つかめる PhysBone もまとめます。同じグループでは同時に1本だけつかめます |

Textures stay as sharp in High as in Medium. Every single option also has its own switch.<br>テクスチャの鮮明さは High でも Medium と同じです。項目ごとに切り替えることもできます。

<a name="simple-and-advanced"></a>

### Simple or Advanced · シンプルと詳細

A switch at the top of the window decides how much you see. New users start with Simple. What you set in Advanced stays active in Simple, and anything that can stop an upload is always shown.<br>画面上部のスイッチで、表示する量を選べます。初めて使うときはシンプルから。詳細で変えた設定はシンプルでも有効で、アップロードを止める可能性のあるものはいつでも表示します。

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

<a name="preview"></a>

<details>
<summary><b>More pictures of the window · 画面をもっと見る</b></summary>
<br>

Version 1.1.0 with an example avatar that has two outfits, before optimizing.<br>バージョン 1.1.0 の画面です。衣装が2つあるサンプルアバターの、最適化前の状態です。

<table>
  <tr>
    <td width="50%" valign="top">
      <b>Avatar, Preset and How to use it</b><br>
      The Performance Rank, three presets, and clone or upload.<br>
      Performance Rank、3つのプリセット、クローンかアップロードかの選択。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/overview.png" alt="Main window with the Performance Rank, the presets Low, Medium and High, and the two ways to use the tool">
    </td>
    <td width="50%" valign="top">
      <b>Outfit</b><br>
      One outfit, with its own preset.<br>
      衣装1つだけを、専用のプリセットで。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/outfit.png" alt="Outfit card with the chosen outfit, its preset and its numbers"><br><br>
      <b>Warnings</b><br>
      Objects that can stop the upload, and what is left to other optimizers. Only there when it has something to say.<br>
      アップロードを止める可能性のあるものと、他の最適化ツールに任せる内容。該当するときだけ出てきます。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/warnings.png" alt="Red box with two VRCFury objects that miss a file, and yellow box with Avatar Compressor and d4rkAvatarOptimizer">
    </td>
  </tr>
  <tr>
    <td valign="top">
      <b>What to optimize</b><br>
      A switch and a short explanation for every option.<br>
      項目ごとにスイッチと短い説明があります。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/options.png" alt="Switches for meshes and materials">
    </td>
    <td valign="top">
      <b>Texture</b><br>
      Atlas, smaller sizes and smaller formats.<br>
      アトラス化、縮小、小さい形式。<br><br>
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
      Poko does not touch anything you put here.<br>
      ここに入れたものには触りません。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/excluded.png" alt="Fields for objects and textures that are left alone">
    </td>
  </tr>
</table>

</details>

<a name="what-makes-the-avatar-heavy"></a>

## <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/tag-drawers.svg" height="44" align="absmiddle" alt=""> What takes up all the space? · 場所をとっているのは？

Before you tidy up, have a look inside. The **Avatar** card in **Advanced** shows the file size and the heaviest parts, without uploading anything.<br>片づける前に、まず中をのぞいてみましょう。**詳細**の**アバター**カードで、ファイルの大きさと重いパーツをアップロード前に確認できます。

<a name="heaviest-parts"></a>

### Heaviest parts · 重いパーツ

Every outfit and every other mesh, the heaviest first. Sort them by **Texture (MB)** or by **Triangles**.<br>すべての衣装とその他のメッシュを、重い順に並べます。**テクスチャ (MB)** か**三角形の数**で並べ替えられます。

<table>
  <tr>
    <td width="50%" valign="top">
      <b>By textures</b> · テクスチャ順<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/heaviest-textures.png" alt="Heaviest parts sorted by textures: EclatAndCrumb with 60.8 MB is first, 13 % of the avatar">
    </td>
    <td width="50%" valign="top">
      <b>By triangles</b> · ポリゴン順<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/heaviest-triangles.png" alt="Heaviest parts sorted by triangles: KirakiraShootingStar with 151,946 is first, 19 % of the avatar">
    </td>
  </tr>
</table>

Click a line to select the part in the scene. An outfit also lands in the **Outfit** card, ready to be optimized by itself. Untick parts to see how light the avatar would be without them. Nothing is deleted.<br>行をクリックすると、シーンでそのパーツを選択します。衣装は**衣装**カードにも入り、そのまま単体で最適化できます。チェックを外すと、そのパーツがない場合の軽さが分かります。何も削除されません。

<a name="file-size"></a>

### File size · ファイルサイズ

VRChat takes up to 200 MB to download and 500 MB uncompressed on the PC, and 10 MB and 40 MB on Quest and phones. Poko shows where your avatar stands.<br>VRChat の上限は、PC がダウンロード 200 MB・展開後 500 MB、Quest とスマートフォンが 10 MB・40 MB です。あなたのアバターがどのあたりか、並べて表示します。

<p align="center">
  <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/file-size.png" alt="File size of the avatar: about 134 of 200 MB to download and about 324 of 500 MB uncompressed, marked as an estimate">
</p>

The numbers come from the last build with the VRChat SDK. Before the first one, they are marked as **Estimate**. **Simple** only mentions the size when the file is too large.<br>数値は VRChat SDK での最後のビルドのものです。最初のビルドまでは**概算**と表示されます。**シンプル**では、大きすぎるときだけ表示します。

<sub>The pictures show version 1.2.1 with Ciel for the PC and many outfits.<br>画像はバージョン 1.2.1 と、衣装をたくさん入れた PC 版の Ciel です。</sub>

<a name="how-each-function-works"></a>

## <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/tag-spool.svg" height="44" align="absmiddle" alt=""> How Poko tidies up · お片づけの中身

Seven drawers, one after the other. Poko works on a clone or during the upload, never on your original files. Each drawer below opens if you want to know exactly what happens in it.<br>引き出しは7つ、順番に片づけます。作業するのはクローンの上か、アップロードのとき。元のファイルには触りません。何をしているのか詳しく知りたい引き出しは、下で開いてみてください。

<p align="center">
  <a href="https://pokomiko.github.io/Poko-Optimize-Tool/video/how-it-works.mp4"><picture><source type="image/avif" srcset="https://pokomiko.github.io/Poko-Optimize-Tool/images/how-it-works.avif?v=2"><img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/how-it-works.webp?v=2" width="720" alt="Video: how the tool makes an avatar lighter in seven steps, for PC and Quest avatars"></picture></a><br>
  <a href="https://pokomiko.github.io/Poko-Optimize-Tool/video/how-it-works.mp4">Watch with sound, 86 seconds · 音声付きで見る（86秒）</a>
</p>

The little labels show which presets use a function · ラベルは、その機能を使うプリセットです：
<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-low.png" height="20" alt="Low"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-manual.png" height="20" alt="Off by default">

<details>
<summary><b>Four words that help · 知っておくと便利な4つの言葉</b></summary>
<br>

| Word · 用語 | What it means · 意味 |
|---|---|
| **Draw call**<br>ドローコール | One order from the CPU to the GPU to draw something. Every material slot of every mesh needs at least one.<br>CPU から GPU への描画の命令。メッシュのマテリアルスロットごとに、少なくとも1回必要です。 |
| **VRAM** | The memory of the graphics card. Textures take most of it, for everyone who sees your avatar.<br>グラフィックボードのメモリ。大部分はテクスチャが使い、あなたのアバターを見る人全員に影響します。 |
| **Material slot**<br>マテリアルスロット | A part of a mesh with its own material.<br>メッシュの中で、1つのマテリアルを使う部分。 |
| **Atlas**<br>アトラス | One large texture that holds the textures of several materials.<br>複数のマテリアルのテクスチャをまとめた1枚のテクスチャ。 |

</details>

<a name="mesh"></a>

### Mesh · メッシュ

A dress made of eight pieces that always appear together can just as well be one piece.<br>いつも一緒に表示される8つのパーツでできた服なら、1つにしても同じです。

<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/how-mesh.png" width="100%" alt="Mesh: before and after">

<details>
<summary><b>Open the Mesh drawer · メッシュの引き出しを開ける</b></summary>
<br>

<table>
  <tr>
    <td width="30%" valign="top">
      <b>Merge meshes</b><br>
      メッシュを結合<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      Finds the meshes of one outfit that are always shown together and builds one mesh out of them, with all their bones and Blendshapes. The CPU and the GPU then have fewer meshes to handle in every frame. Anything with its own toggle or animation stays separate, so your menus keep working. See-through meshes are only merged when pictures before and after look the same.<br><br>
      同じ衣装の中で常に一緒に表示されるメッシュを、ボーンとブレンドシェイプを保ったまま1つにまとめます。毎フレーム扱うメッシュが減り、CPU も GPU も楽になります。個別に切り替えるものやアニメーション付きのものは結合しないので、メニューはそのまま使えます。半透明のメッシュは、前後の画像が同じに見える場合だけ結合します。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Merge accessories without bones too</b><br>
      ボーンのない小物も結合<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      Sews brooches, buckles and other accessories with a Mesh Renderer onto the clothes around them, one mesh less for each. They still follow the bone they are attached to. One with its own toggle stays separate.<br><br>
      ブローチや留め具など、Mesh Renderer を使う小物を周りの衣装に縫い付けます。小物1つにつきメッシュが1つ減ります。付いているボーンにはそのまま追従し、個別に切り替える小物は結合しません。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Remove unused Blendshapes</b><br>
      未使用のブレンドシェイプを削除<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      Blendshapes that no menu, animation or component uses are removed, and the shape they have now becomes part of the mesh. That makes the file smaller and saves memory and work when the mesh moves. Everything for expressions, speech, blinking, face tracking and MMD dances stays.<br><br>
      メニュー・アニメーション・コンポーネントのどれにも使われていないブレンドシェイプを削除し、現在の形をメッシュに反映します。容量とメモリが減り、メッシュを動かす負荷も下がります。表情・リップシンク・まばたき・フェイストラッキング・MMD に使うものは残ります。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Merge Blendshapes that move together</b><br>
      一緒に動くブレンドシェイプを統合<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      When every animation moves a few Blendshapes at the same time and in the same proportion, they become one, and the GPU has fewer to add up. The movement is exactly the same.<br><br>
      すべてのアニメーションが常に同じ比率で一緒に動かすブレンドシェイプを1つにまとめます。GPU の計算が減り、動きはまったく変わりません。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Remove skin hidden under clothes</b><br>
      服の下に隠れた肌を削除<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-manual.png" height="20" alt="Off by default">
    </td>
    <td valign="top">
      Many bodies have Shrink Blendshapes that pull the skin together below a sleeve or a boot. When such a shape is always on, the polygons it has pulled together are removed. Skin that a menu can show again stays, and so does a shape that only makes the body a little slimmer. Needs <b>Remove unused Blendshapes</b>.<br><br>
      多くの素体には、袖やブーツの下の肌を縮めるシュリンク用のブレンドシェイプがあります。常にオンのとき、縮められたポリゴンを削除します。メニューで再び表示できる肌や、体を少し細くするだけのものは残ります。<b>未使用のブレンドシェイプを削除</b>が必要です。
    </td>
  </tr>
</table>

</details>

<a name="material"></a>

### Material · マテリアル

Five copies of the same black fabric only need one label.<br>同じ黒い布が5枚あっても、ラベルは1枚で足ります。

<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/how-material.png" width="100%" alt="Material: before and after">

<details>
<summary><b>Open the Material drawer · マテリアルの引き出しを開ける</b></summary>
<br>

<table>
  <tr>
    <td width="30%" valign="top">
      <b>Merge equal materials</b><br>
      同じ設定のマテリアルを統合<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      Compares all settings of the materials. Those that look the same become one, even when they have different names, and then their slots can be merged too. Differences that nobody can see are ignored. Materials that an animation swaps are not merged. When two outfits bring their own copy of the same texture, both use one of them.<br><br>
      マテリアルの設定をすべて比べ、名前が違っても見た目が同じものを1つにします。そのあと、スロットもまとめられるようになります。見た目に影響しない違いは無視し、アニメーションで差し替えるマテリアルは統合しません。2つの衣装に同じテクスチャが別々に入っているときは、1枚を共有します。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Merge equal material slots</b><br>
      同じマテリアルのスロットを統合<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-low.png" height="20" alt="Low"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      Slots of one mesh that use the same material become one slot. Every slot is drawn on its own, so each one less saves a draw call. Slots that a menu swaps stay, and see-through slots keep their order where they cover each other.<br><br>
      1つのメッシュで同じマテリアルを使っているスロットを1つにまとめます。スロットごとに描画されるため、1つ減るたびにドローコールも減ります。メニューで差し替えるスロットは残り、半透明のスロットが重なる部分では描画順を保ちます。
    </td>
  </tr>
</table>

</details>

<a name="texture"></a>

### Texture · テクスチャ

Usually the fullest drawer. A button does not need a poster-sized picture.<br>たいてい、ここがいちばんぎゅうぎゅうです。ボタンひとつにポスターサイズの絵はいりません。

<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/how-texture.png" width="100%" alt="Texture: before and after">

<details>
<summary><b>Open the Texture drawer · テクスチャの引き出しを開ける</b></summary>
<br>

<table>
  <tr>
    <td width="30%" valign="top">
      <b>Pack textures into an Atlas</b><br>
      テクスチャをアトラス化<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      Cuts out the parts of each texture that the mesh really uses and lays them close together on one shared texture, like patterns on fabric. The materials become one, draw calls go down, and empty areas no longer fill the VRAM.<br><br>Parts that only move are copied without compressing them again, so they lose nothing, and they have space around them so neighbours do not shine through. An Atlas is only kept when it is worth it and looks the same. It is never larger than 4096 pixels.<br><br>
      各テクスチャのうちメッシュが実際に使う部分だけを切り出し、型紙のように1枚の共通テクスチャへ詰めて並べます。マテリアルが1つになってドローコールが減り、空き部分が VRAM を使わなくなります。<br><br>移動するだけの部分は再圧縮せずにコピーするため、劣化しません。周りに余白を取り、隣の色がにじまないようにします。効果があり、見た目が同じ場合だけ採用し、最大でも 4096 ピクセルです。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Shrink textures: High Quality</b><br>
      テクスチャを縮小：High Quality<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      Measures how large each texture appears on your avatar, tries smaller versions (such as 3/4, 1/2 or 1/4 of the width or height) and compares each one with the original. The smallest one that still looks the same from 30 cm away wins. Half the width and height needs only a quarter of the VRAM.<br><br>Fine patterns and writing keep their size. Normal maps are compared by the light and shade they make.<br><br>
      アバター上での大きさを測り、縦や横を 3/4・1/2・1/4 などに縮小した画像を元の画像と比べます。30 cm の距離から見て同じに見える中で、最も小さいものを使います。縦横を半分にすると、VRAM は4分の1です。<br><br>細かい模様や文字は元のサイズを保ちます。ノーマルマップは、光と影の見え方で比べます。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Shrink textures: Compact</b><br>
      テクスチャを縮小：Compact<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-manual.png" height="20" alt="Off by default">
    </td>
    <td valign="top">
      The same, but measured from half a metre away, where people usually stand. It saves more VRAM. From very close, fine patterns can look slightly softer, so no preset switches it on.<br><br>
      同じ仕組みで、普段の会話の距離（50 cm ほど）を基準にします。VRAM をさらに減らせます。すぐ近くで見ると細かい模様が少しぼやけて見えることがあるため、どのプリセットでもオフです。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Use compact texture formats</b><br>
      無駄のないテクスチャ形式を使用<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-low.png" height="20" alt="Low"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      Checks which channels of a texture the shader really shows. When the alpha channel is never visible, for example, the texture is stored without it. Often that is half the VRAM for the same picture, with the same number of pixels.<br><br>The colors of a menu, which an animation swaps, get their sizes and formats during the upload, when it is certain where each of them is shown.<br><br>
      シェーダーが実際に表示するチャンネルを調べます。たとえばアルファチャンネルが見えない場合は、アルファのない形式で保存します。同じ画像、同じピクセル数のまま、VRAM が半分になることもよくあります。<br><br>メニューの色替えでアニメーションが差し替えるマテリアルは、どこに表示されるかが確定するアップロード時に、サイズと形式を決めます。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Remove textures of switched-off effects</b><br>
      オフの機能のテクスチャを外す<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-low.png" height="20" alt="Low"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      An Emission map while Emission is off is a texture nobody can see, but it would still be uploaded and loaded. Poko takes it out of its copy of the material, as long as no animation switches the effect on. During the upload, textures that are left from an earlier shader go as well.<br><br>
      エミッションがオフのときのエミッションマップは、誰にも見えないのにアップロードされ、読み込まれます。アニメーションでオンにならない機能に限り、マテリアルのコピーから外します。アップロード時には、以前のシェーダーの残りのテクスチャも外します。
    </td>
  </tr>
</table>

</details>

<a name="bone"></a>

### Bone · ボーン

Bones that hold up nothing can go.<br>何も支えていないボーンは、片づけてしまいましょう。

<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/how-bone.png" width="100%" alt="Bone: before and after">

<details>
<summary><b>Open the Bone drawer · ボーンの引き出しを開ける</b></summary>
<br>

<table>
  <tr>
    <td width="30%" valign="top">
      <b>Remove unused bones</b><br>
      未使用のボーンを削除<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-low.png" height="20" alt="Low"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      Removes bones that move no mesh and that no component or animation uses, so there is less to update in every frame. Humanoid bones and the bones that Modular Avatar connects to stay.<br><br>
      メッシュを動かさず、コンポーネントやアニメーションにも使われていないボーンを削除します。毎フレーム更新するものが減ります。Humanoid ボーンと、Modular Avatar が接続に使うボーンは残ります。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Replace _end bones</b><br>
      _end ボーンを置き換え<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-low.png" height="20" alt="Low"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      The extra <code>_end</code> bones at the tips of hair and ribbons are replaced with the <b>Endpoint Position</b> of the PhysBone. That means fewer bones and fewer PhysBone Transforms to calculate. It is only done where the tips keep their length, so everything swings as before.<br><br>
      髪やリボンの先端にある <code>_end</code> ボーンを、PhysBone の <b>Endpoint Position</b> に置き換えます。ボーンと、計算する PhysBone Transform が減ります。先端の長さが変わらない場合だけ行うため、揺れ方はそのままです。
    </td>
  </tr>
</table>

</details>

<a name="physbone"></a>

### PhysBone · 揺れもの

Ribbons, skirts, hair and tails. They still sway, with fewer components behind them.<br>リボン、スカート、髪、しっぽ。揺れはそのまま、裏側のコンポーネントを減らします。

<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/how-physbone.png" width="100%" alt="PhysBone: before and after">

<details>
<summary><b>Open the PhysBone drawer · 揺れものの引き出しを開ける</b></summary>
<br>

<table>
  <tr>
    <td width="30%" valign="top">
      <b>Remove PhysBones that do nothing</b><br>
      効果のない PhysBone を削除<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-low.png" height="20" alt="Low"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      PhysBones that move no mesh, and Colliders that no PhysBone uses, still cost CPU time in every frame and count in the Performance Rank. Poko removes them. Those that send parameters to the animator stay.<br><br>
      メッシュを動かさない PhysBone と、どの PhysBone にも使われていないコライダーは、毎フレーム CPU を使い、Performance Rank にも数えられます。これを削除します。アニメーターにパラメーターを送る PhysBone は残ります。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Merge equal PhysBones</b><br>
      同じ設定の PhysBone を統合<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      PhysBones with the same settings on the same parent bone share one component, which lowers the number that counts in the Performance Rank. Every swinging bone is checked, and when one would get other settings than before, the merge is undone. On Quest and phones, merging stops before the limit of 64 PhysBone transforms.<br><br>
      同じ親ボーンに付いた、設定が同じ PhysBone を1つのコンポーネントにまとめ、Performance Rank に数えられる数を減らします。揺れるボーンを1本ずつ確認し、設定が変わってしまう場合は取り消します。Quest とスマートフォンでは、PhysBone Transform が上限の 64 を超える前に統合を止めます。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Also merge PhysBones that can be grabbed</b><br>
      つかめる PhysBone も統合<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      Joins up to four neighbours on the same side of the body, such as the ribbons of a skirt, and saves many more components. The price: only one ribbon of each group can be grabbed at a time, and tips of almost the same length may swing very slightly differently.<br><br>
      スカートのリボンなど、体の同じ側にある隣どうしを最大4本までまとめ、コンポーネントをさらに大きく減らします。その代わり、同じグループでは同時に1本しかつかめません。先端の長さがほぼ同じものは、揺れ方がごくわずかに変わることがあります。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Stop PhysBones of hidden clothes</b><br>
      非表示の衣装の PhysBone を停止<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      Clothes that are put away do not need to sway. Their PhysBones are switched off together with them and start again as soon as the clothes are shown. This helps most on avatars with many outfits, and is done during the upload.<br><br>
      しまってある服は、揺れなくて大丈夫。衣装を非表示にすると PhysBone も一緒に止まり、表示するとすぐにまた動き始めます。衣装の多いアバターほど効果があります。アップロード時に行います。
    </td>
  </tr>
</table>

</details>

<a name="animator"></a>

### Animator · アニメーター

Every toggle adds a layer, and every layer costs a little CPU time, even when nothing changes.<br>切り替えを増やすたびにレイヤーが増えます。レイヤーは、何も変わらなくても毎フレーム少しずつ CPU を使います。

<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/how-animator.png" width="100%" alt="Animator: before and after">

<details>
<summary><b>Open the Animator drawer · アニメーターの引き出しを開ける</b></summary>
<br>

Both are done during the upload, after Modular Avatar and VRCFury have added their own layers.<br>どちらもアップロード時に、Modular Avatar と VRCFury がレイヤーを追加した後で行います。

<table>
  <tr>
    <td width="30%" valign="top">
      <b>Merge toggle layers</b><br>
      オン/オフのレイヤーを統合<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      Simple layers of the FX animator become one layer with a <b>Direct Blend Tree</b>: on/off switches, and layers that pick one of several things, such as a nail color. Only layers that depend on nothing but the present value of their parameters are merged. Object toggles of Modular Avatar count as well. With <b>Keep MMD dances working</b> on, the first three layers stay in place.<br><br>
      FX アニメーターの単純なレイヤーを、<b>Direct Blend Tree</b> を使った1つのレイヤーにまとめます。オン/オフの切り替えと、ネイルの色のように複数から1つを選ぶものが対象です。パラメーターの現在の値だけで結果が決まるレイヤーだけを統合します。Modular Avatar の Object Toggle も対象です。<b>MMD ダンスに対応したままにする</b>がオンなら、最初の3つのレイヤーはそのままです。
    </td>
  </tr>
  <tr>
    <td width="30%" valign="top">
      <b>Remove layers that do nothing</b><br>
      効果のないレイヤーを削除<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-low.png" height="20" alt="Low"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      Removes empty layers, layers that only animate things that are not on the avatar, and parameters that nothing reads.<br><br>
      空のレイヤー、アバターに存在しないものだけを動かすレイヤー、どこからも読まれないパラメーターを削除します。
    </td>
  </tr>
</table>

</details>

<a name="avatar"></a>

### Avatar · アバター

Last, a look for things that were left lying around.<br>最後に、置きっぱなしのものがないか見て回ります。

<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/how-avatar.png" width="100%" alt="Avatar: before and after">

<details>
<summary><b>Open the Avatar drawer · アバターの引き出しを開ける</b></summary>
<br>

<table>
  <tr>
    <td width="30%" valign="top">
      <b>Remove unused objects</b><br>
      未使用のオブジェクトを削除<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-low.png" height="20" alt="Low"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-medium.png" height="20" alt="Medium"> <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/preset-high.png" height="20" alt="High">
    </td>
    <td valign="top">
      Removes switched-off objects that nothing on the avatar can switch on, renderers without a mesh, and empty objects. Setup objects of other tools stay. If you want to keep something, put it into <b>Excluded objects and textures</b>.<br><br>
      オフのままでどこからもオンにできないオブジェクト、メッシュのないレンダラー、空のオブジェクトを削除します。他のツールの設定用オブジェクトは残ります。残したいものは<b>除外するオブジェクトとテクスチャ</b>に入れてください。
    </td>
  </tr>
</table>

</details>

<a name="what-it-optimizes"></a><a name="which-preset-uses-what"></a>

<details>
<summary><b>All functions and presets in one table · 機能とプリセットの一覧表</b></summary>
<br>

| Function · 機能 | Low | Medium | High |
|---|:---:|:---:|:---:|
| Merge meshes<br>メッシュを結合 |  | ✓ | ✓ |
| Merge accessories without bones too<br>ボーンのない小物も結合 |  |  | ✓ |
| Remove unused Blendshapes<br>未使用のブレンドシェイプを削除 |  | ✓ | ✓ |
| Merge Blendshapes that move together<br>一緒に動くブレンドシェイプを統合 |  | ✓ | ✓ |
| Remove skin hidden under clothes<br>服の下に隠れた肌を削除 |  |  |  |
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

</details>

<a name="outfits-results-and-benchmark"></a><a name="checks-the-quality"></a>

### How Poko checks its own work · 仕上がりの確認

Merged pieces are compared with pictures from before, and a merge that looks different is taken back. Smaller textures are compared with the original where they lie on your avatar. If a step fails, the avatar goes back to how it was before that step and the rest goes on without it. The **Result** lists everything that was done, and what was left alone and why.<br>まとめた部分は前の画像と比べ、見た目が変わるなら取り消します。小さくしたテクスチャは、アバター上で見える部分を元の画像と比べます。失敗した処理があれば、アバターをその処理の前に戻し、残りを続けます。**結果**には、行ったことと、変更しなかったものとその理由が並びます。

<a name="supported-shaders"></a>

Atlases work with **lilToon**, **Poiyomi** (unlocked materials), **NonToon**, **UTS2**, **Standard**, **VRChat Mobile** and **Unlit**. Other shaders keep their own textures, and their equal materials are still merged.<br>アトラス化は **lilToon**・**Poiyomi**（ロック解除済み）・**NonToon**・**UTS2**・**Standard**・**VRChat Mobile**・**Unlit** に対応しています。その他のシェーダーはテクスチャをそのまま残し、同じマテリアルの統合だけを行います。

<a name="quest-support"></a>

## <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/tag-sock.svg" height="44" align="absmiddle" alt=""> Quest and phones · Quest とスマートフォン

A much smaller closet, with strict rules. Poko recognizes a Quest avatar by itself, uses the right limits, and tells you what VRChat would switch off there before you upload.<br>クローゼットはずっと小さく、決まりも厳しめ。Poko は Quest 用のアバターを自動で見分け、正しい上限で評価し、VRChat で無効になるものをアップロード前に知らせます。

<table>
  <tr>
    <td width="50%" valign="top">
      <b>The right limits</b><br>
      Performance Rank and recommended values for Quest and phones.<br>
      Quest とスマートフォン用の Performance Rank と推奨値。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/quest-ciel.png" alt="Avatar card of a Quest avatar with the purple label Quest, its Performance Rank and the recommended values for Quest">
    </td>
    <td width="50%" valign="top">
      <b>What does not work there</b><br>
      One line for each problem. Click to select the object, hover to see what to do.<br>
      問題を1行ずつ表示。クリックで対象を選択、マウスを重ねると対処方法が出ます。<br><br>
      <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/quest-ciel-issues.png" alt="List of six problems: two objects with a shader that is not allowed, two PhysBone numbers over the limit, a light and a camera">
    </td>
  </tr>
</table>

<sub>The pictures show version 1.2.0 with the Quest version of Ciel. For the list, problems were added to a copy of it on purpose.<br>画像はバージョン 1.2.0 と Quest 版の Ciel です。一覧の問題は、説明のためにコピーへわざと追加したものです。</sub>

<a name="how-to-use-it-for-quest"></a>

1. Prepare the Quest version of your avatar with shaders from `VRChat/Mobile`. Poko does not change shaders, so it can not turn an avatar for the PC into one for Quest.<br>`VRChat/Mobile` のシェーダーを使った Quest 版アバターを用意します。Poko はシェーダーを変えないため、PC 用アバターを Quest 用に変換することはできません。
2. Switch Unity to **Android** in the VRChat SDK window or in **Build Settings**, so the textures get the right format at once.<br>VRChat SDK の画面か **Build Settings** で Unity を **Android** に切り替えると、最初から正しい形式のテクスチャになります。
3. Choose the avatar in Poko and check that **Quest** is shown beside it.<br>Poko でアバターを選び、横に **Quest** と表示されるか確認します。
4. Go through the list of problems, if there is one, then tidy up as usual.<br>問題の一覧が出ていれば順に対処し、あとはいつもどおり片づけます。

<a name="what-it-does-for-quest"></a>

<details>
<summary><b>The limits, and what Poko checks · 上限と、Poko が確認すること</b></summary>
<br>

| Limit · 上限 | Most · 最大 |
|---|---|
| PhysBones | 8 |
| PhysBone transforms | 64 |
| PhysBone colliders | 16 |
| PhysBone collision checks | 64 |
| Contacts | 16 |

With only one PhysBone or Contact too many, VRChat switches off all of them, not just the extra ones. **Medium** and **High** merge PhysBones with the same settings, which helps to stay below the limit.<br>PhysBone や Contact が上限を1つでも超えると、超えた分だけでなくすべてが無効になります。**Medium** と **High** は同じ設定の PhysBone を統合するため、上限に収めやすくなります。

- An avatar counts as one for Quest when more than half of its materials use a shader that VRChat allows there, such as `VRChat/Mobile/Toon Standard`. The label **Quest** or **PC** shows which limits are used.<br>半分を超えるマテリアルが `VRChat/Mobile/Toon Standard` など VRChat の許可するシェーダーを使っていれば、Quest 用と判断します。**Quest** か **PC** のラベルで、どちらの上限を使っているか分かります。
- Objects with a shader that is not allowed, such as lilToon, are listed by name. The VRChat SDK does not build an avatar for Quest with them.<br>lilToon など使えないシェーダーのオブジェクトを名前で表示します。残っていると、VRChat SDK は Quest 用アバターをビルドしません。
- Lights, cameras, audio sources, cloth, physics and Unity constraints do not run on avatars there.<br>ライト・カメラ・オーディオソース・クロス・物理演算・Unity のコンストレイントは、Quest のアバターでは動きません。
- Atlases also work with the `VRChat/Mobile` shaders. A clone or outfit copy that was made while Unity was set to the other platform gets its textures converted during the upload.<br>アトラスは `VRChat/Mobile` のシェーダーでも使えます。別のプラットフォームの設定で作ったクローンや衣装のコピーは、アップロード時にテクスチャを変換します。

</details>

<a name="with-other-optimizers"></a>

## <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/tag-heart.svg" height="44" align="absmiddle" alt=""> Sharing the closet · 他のツールと仲良く

Already using another optimizer? Leave it on the avatar. Poko finds it by itself, hands over some of the work and does the rest. There is nothing to set.<br>もう他の最適化ツールを使っていますか？ 付けたままで大丈夫です。Poko が自動で見つけ、一部の仕事を任せて、残りを行います。設定は必要ありません。

<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/order.png" width="100%" alt="Order during the upload: Poko optimizes the outfits, then Modular Avatar and VRCFury, then Poko again for FX layers and the last mesh step, then Avatar Compressor, AAO and d4rkAvatarOptimizer">

With **Create Clone Avatar**, step 1 is already done when the clone is made. The other steps follow when you upload it.<br>**Create Clone Avatar** では、1 はクローンを作るときに済んでいます。残りはアップロード時に行います。

<table>
  <tr>
    <td width="30%" valign="top"><b><a href="https://github.com/Limitex/avatar-compressor">Avatar Compressor</a></b></td>
    <td valign="top">
      It takes the textures that are not optimized yet. Those that Poko has made or checked are put on its list of exceptions for the upload, so nothing is shrunk twice.<br><br>
      まだ最適化されていないテクスチャを担当します。Poko が作成・確認したものは、アップロード時に除外リストへ入るため、二重に縮小されません。<br><br>
      The avatar can end up larger than with Avatar Compressor alone, because Poko keeps every texture as large as its visible detail needs. For a smaller avatar, turn off both <b>Shrink textures</b> options in Poko. Avatar Compressor then shrinks the textures that are not on an Atlas, but they can lose detail.<br><br>
      Poko は見える細部に必要な大きさを残すため、Avatar Compressor だけの場合より大きくなることがあります。もっと小さくしたいときは、Poko の<b>テクスチャを縮小</b>を2つともオフにしてください。アトラスに入っていないテクスチャを Avatar Compressor が縮小しますが、細部が失われることがあります。
    </td>
  </tr>
  <tr>
    <td valign="top"><b><a href="https://github.com/d4rkc0d3r/d4rkAvatarOptimizer">d4rkAvatarOptimizer</a></b></td>
    <td valign="top">
      It takes the FX layers, the PhysBones of hidden clothes and the last mesh step. Poko does the outfits before it starts. Because it only works in a real upload, its effect is missing in the numbers of the window and in the Benchmark.<br><br>
      FX レイヤー、非表示の衣装の PhysBone、最後のメッシュ処理を担当します。衣装の処理は、その前に Poko が済ませます。実際のアップロードでしか動かないため、その効果は画面の数値にも Benchmark にも含まれません。
    </td>
  </tr>
  <tr>
    <td valign="top"><b><a href="https://github.com/anatawa12/AvatarOptimizer">AAO: Avatar Optimizer</a></b></td>
    <td valign="top">
      With <b>AAO Trace And Optimize</b> on the avatar, it takes the FX layers and the last mesh step. It can also remove polygons in areas that you choose yourself, which Poko does not do. Its effect is missing in the numbers of the window, but the Benchmark includes it.<br><br>
      <b>AAO Trace And Optimize</b> が付いている場合、FX レイヤーと最後のメッシュ処理を担当します。自分で指定した範囲のポリゴンも削除できます。これは Poko にはない機能です。その効果は画面の数値には含まれませんが、Benchmark には含まれます。
    </td>
  </tr>
</table>

<details>
<summary><b>Who does what, step by step · 処理ごとの担当</b></summary>
<br>

| Step · 処理 | Poko alone<br>Poko だけ | + Avatar Compressor | + d4rkAvatarOptimizer | + AAO |
|---|:---:|:---:|:---:|:---:|
| Mesh, Material, Bone and PhysBone of the outfits<br>衣装のメッシュ・マテリアル・ボーン・PhysBone | Poko | Poko | Poko | Poko |
| Textures · テクスチャ | Poko | Poko, then Compressor for the rest<br>残りは Compressor | Poko | Poko |
| Merge and remove FX layers<br>FX レイヤーの統合と削除 | Poko | Poko | **d4rk** | **AAO** |
| Stop PhysBones of hidden clothes<br>非表示の衣装の PhysBone を停止 | Poko | Poko | **d4rk** | Poko |
| Last mesh step, with all outfits in place<br>全衣装がそろった後の最後のメッシュ処理 | Poko | Poko | **d4rk** | **AAO** |

**Replace other optimizers**, in the safety settings, lets Poko do all of these steps itself. d4rkAvatarOptimizer, AAO Trace And Optimize and Avatar Compressor are then switched off on the copy that is uploaded, and the avatar in the scene stays as it is. What you excluded in those tools is left alone by Poko too, and other AAO components keep working. It is off by default, and needs **Merge meshes** and **Merge toggle layers**; for Avatar Compressor it needs one of the **Shrink textures** options.<br>安全設定の**他の最適化ツールの代わりに処理**をオンにすると、これらの処理をすべて Poko が行います。アップロードされるコピーで d4rkAvatarOptimizer、AAO Trace And Optimize、Avatar Compressor をオフにし、シーンのアバターは変更しません。それらのツールで除外したものは Poko も変更せず、AAO の他のコンポーネントはそのまま動きます。初期設定はオフです。**メッシュを結合**と**オン/オフのレイヤーを統合**が必要で、Avatar Compressor には**テクスチャを縮小**のどちらかが必要です。

What the other tool really does depends on its own settings. The **Advanced** view lists the optimizers it has found and what is left to each of them. Remove the component of the other tool, and Poko does these steps itself again.<br>実際に行う内容は、それぞれのツールの設定によって変わります。**詳細**表示に、見つかったツールと任せる内容が表示されます。他のツールのコンポーネントを外すと、その処理は再び Poko が行います。

</details>

Try all outfits and menus once after the upload, above all when several optimizers work together.<br>特に複数の最適化ツールを使うときは、アップロード後にすべての衣装とメニューを一度試してください。

<a name="recommended"></a>

## <img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/tag-star.svg" height="44" align="absmiddle" alt=""> Little tips · ちょっとしたコツ

- Start with Medium. Go to High when the avatar has many ribbons and skirts, or is close to the limit of 256 PhysBones.<br>まずは Medium から。リボンやスカートが多いときや、PhysBone の上限 256 に近いときは High を選びます。
- Put on outfits with Modular Avatar. Then Poko can see which parts belong together.<br>衣装は Modular Avatar で着せましょう。どのパーツが同じ衣装か、Poko にも分かります。
- Unlock Poiyomi materials first, or their textures can not be packed.<br>Poiyomi のマテリアルは先にロック解除を。ロックされたままだと、テクスチャをまとめられません。
- Close to the PhysBone limit? With Apply on Upload, the VRChat SDK counts the PhysBones that are left after optimizing.<br>PhysBone の上限が近いときは Apply on Upload が便利です。VRChat SDK も、最適化後に残る数で数えます。
- Keep the `Generated` folder as long as you use a clone. Folders that are not used any more get a **Clean up** button.<br>クローンを使っている間は `Generated` フォルダーを残してください。使われなくなったフォルダーには**削除**ボタンが表示されます。

<a name="when-something-looks-wrong"></a><a name="when-something-goes-wrong"></a>

### Found a wrinkle? · シワを見つけたら

Put the object into **Excluded objects and textures**, or choose a lower preset, and create the clone again. Poko also points out problems of the avatar itself, such as objects with the same name that an animation can not reach, meshes whose bones are missing, and mixed **Write Defaults**.<br>そのオブジェクトを**除外するオブジェクトとテクスチャ**に入れるか、低いプリセットを選んで、クローンを作り直してみてください。同じ名前のためアニメーションが届かないオブジェクト、ボーンがなくなったメッシュ、**Write Defaults** の混在など、アバター自体の問題もお知らせします。

Still there? Press **Debug**, then **Copy**, and paste the text into an [issue](../../issues).<br>それでも直らないときは、**Debug**、**Copy** の順に押し、その内容を [Issue](../../issues) に貼り付けてください。

<img src="https://pokomiko.github.io/Poko-Optimize-Tool/images/divider.png" width="100%" alt="">

<a name="author"></a><a name="credits"></a>

## Made by pokomiko · 作った人

Poko learned a lot from these projects, all under the MIT License. Thank you to everyone who made them.<br>Poko は、次のプロジェクト（すべて MIT License）からたくさん学びました。作者のみなさん、ありがとうございます。

| Project | Author | What it taught |
|---|---|---|
| [Avatar Compressor](https://github.com/Limitex/avatar-compressor) | Limitex | Sizes that follow the detail of a texture, the preset High Quality |
| [d4rkAvatarOptimizer](https://github.com/d4rkc0d3r/d4rkAvatarOptimizer) | d4rkpl4y3r | Optimizing on upload, merging toggle layers |
| [AAO: Avatar Optimizer](https://github.com/anatawa12/AvatarOptimizer) | anatawa12 | Merging PhysBones, the PhysBone count of the VRChat SDK |
| [NDMF](https://github.com/bdunderscore/ndmf) and [Modular Avatar](https://github.com/bdunderscore/modular-avatar) | bd_ | Changing an avatar without touching the original |
| [lilToon](https://github.com/lilxyzw/lilToon) | lilxyzw | What every texture slot does |

Fonts: [Mitr](https://github.com/cadsondemak/mitr), [M PLUS Rounded 1c](https://fonts.google.com/specimen/M+PLUS+Rounded+1c), [Jua](https://fonts.google.com/specimen/Jua) and [ZCOOL KuaiLe](https://github.com/googlefonts/zcool-kuaile).

None of these authors are involved in this tool or responsible for it. Poko Optimized Tool is not affiliated with VRChat Inc.<br>これらの作者はこのツールに関与しておらず、責任も負いません。Poko Optimized Tool は VRChat Inc. とは関係ありません。

Two people helped with Poko itself. Thank you to [overgodev](https://github.com/overgodev), who found many places where an avatar could still get lighter and wrote tests for them, and to [awakenginexe](https://github.com/awakenginexe), who put the Thai tone marks in their place and made the automatic tests and releases.<br>Poko 本体の開発を手伝ってくれた方もいます。アバターをさらに軽くできるところをたくさん見つけてテストも書いてくれた [overgodev](https://github.com/overgodev) さん、タイ語の声調記号の位置を直し、自動テストと自動リリースを作ってくれた [awakenginexe](https://github.com/awakenginexe) さん、ありがとうございます。

<a name="license"></a>

Poko itself is under the [MIT License](LICENSE.txt), Copyright (c) 2027 pokomiko. The fonts in `Editor/UI/Fonts` have their own license, the SIL Open Font License 1.1, see [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).<br>Poko 本体は [MIT License](LICENSE.txt) です。`Editor/UI/Fonts` のフォントには SIL Open Font License 1.1 が適用されます。[THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt) をご覧ください。
