namespace PokoOptimizedTool
{
    internal static partial class PokoText
    {
        static void AddOptions()
        {
            // ---------------------------------------------------------------- mesh

            Add("opt.MergeMeshes", "Merge meshes", "メッシュを結合", "รวม Mesh ในชุดเดียวกัน", "Mesh 합치기", "合并 Mesh");
            Add("tip.MergeMeshes",
                "Joins the meshes of one outfit that are always shown together.\n\nWhy: fewer draw calls, so CPU and GPU have less to do in every frame.\n\nGood to know: meshes with their own toggle or animation stay separate, so all menus keep working.",
                "常に一緒に表示される衣装のメッシュを1つにまとめます。\n\n効果：ドローコールが減り、毎フレームの CPU と GPU の負荷が下がります。\n\n補足：個別に切り替えるメッシュやアニメーションが付いたメッシュは結合しないため、メニューはそのまま使えます。",
                "รวม Mesh ในชุดเดียวกัน ที่แสดงพร้อมกันตลอด ให้เหลือชิ้นเดียว\n\nช่วยอะไร: Draw Call น้อยลง CPU และ GPU ทำงานเบาลงทุกเฟรม\n\nควรรู้: Mesh ที่มีปุ่มเปิดปิด หรือมี Animation ของตัวเอง จะแยกไว้เหมือนเดิม เมนูจึงใช้ได้ครบ",
                "항상 함께 보이는 같은 의상의 Mesh를 하나로 합칩니다.\n\n효과: Draw Call이 줄어 매 프레임 CPU와 GPU의 부담이 줄어듭니다.\n\n참고: 따로 켜고 끄거나 Animation이 있는 Mesh는 그대로 두므로 메뉴는 모두 정상 작동합니다.",
                "把同一套服装中始终一起显示的 Mesh 合并为一个。\n\n作用：减少 Draw Call，每一帧的 CPU 和 GPU 负担都会变小。\n\n说明：有单独开关或 Animation 的 Mesh 会保持分开，所有菜单照常可用。");

            Add("opt.MergeStaticMeshes", "Merge accessories without bones too", "ボーンのない小物も結合", "รวมของประดับที่ไม่มี Bone ด้วย", "Bone이 없는 액세서리도 합치기", "同时合并没有 Bone 的饰品");
            Add("tip.MergeStaticMeshes",
                "Also joins accessories that use a Mesh Renderer, such as a brooch or a buckle, with the clothes around them.\n\nWhy: saves one more draw call for every accessory.\n\nGood to know: the accessory still follows the bone it is attached to. Accessories with their own toggle stay separate.",
                "ブローチや留め具など、Mesh Renderer を使う小物も周りの衣装と結合します。\n\n効果：小物1つにつきドローコールがさらに減ります。\n\n補足：小物は付いているボーンにそのまま追従します。個別に切り替える小物は結合しません。",
                "รวมของประดับที่ใช้ Mesh Renderer เช่น เข็มกลัด หรือหัวเข็มขัด เข้ากับชุดที่อยู่รอบๆ\n\nช่วยอะไร: ลด Draw Call เพิ่มได้อีก ตามจำนวนของประดับ\n\nควรรู้: ของประดับยังขยับตาม Bone เดิม ส่วนชิ้นที่มีปุ่มเปิดปิดของตัวเองจะไม่ถูกรวม",
                "브로치나 버클처럼 Mesh Renderer를 쓰는 액세서리도 주변 의상과 합칩니다.\n\n효과: 액세서리마다 Draw Call이 하나씩 더 줄어듭니다.\n\n참고: 액세서리는 원래 붙어 있던 Bone을 그대로 따라 움직입니다. 따로 켜고 끄는 액세서리는 합치지 않습니다.",
                "把使用 Mesh Renderer 的饰品（如胸针、扣子）也与周围的服装合并。\n\n作用：每个饰品都能再减少一次 Draw Call。\n\n说明：饰品仍然跟随原来的 Bone 移动。有单独开关的饰品不会合并。");

            Add("opt.RemoveBlendShapes", "Remove unused Blendshapes", "未使用のブレンドシェイプを削除", "ลบ Blendshape ที่ไม่ได้ใช้", "쓰지 않는 Blendshape 제거", "移除未使用的 Blendshape");
            Add("tip.RemoveBlendShapes",
                "Removes Blendshapes of clothes that no menu, animation or component uses. The current shape stays.\n\nWhy: a smaller avatar file, less memory and less work whenever the mesh moves.\n\nGood to know: Blendshapes for expressions, speech, blinking, face tracking and MMD dances stay. The face is cleaned during the upload. On the result, the removed sliders can no longer be moved by hand.",
                "メニュー・アニメーション・コンポーネントのどれにも使われていない、衣装のブレンドシェイプを削除します。現在の形は維持されます。\n\n効果：アバターの容量とメモリが減り、メッシュを動かす負荷も下がります。\n\n補足：表情・リップシンク・まばたき・フェイストラッキング・MMD に使うものは残ります。顔はアップロード時に処理します。最適化後のアバターでは、削除したスライダーを手で動かせません。",
                "ลบ Blendshape ของชุด ที่ไม่มีเมนู Animation หรือ Component ไหนใช้ โดยคงรูปทรงตอนนี้ไว้\n\nช่วยอะไร: ไฟล์อวตารเล็กลง ใช้หน่วยความจำน้อยลง และเบาลงเวลาขยับ\n\nควรรู้: ตัวที่ใช้กับสีหน้า ขยับปาก กระพริบตา Face Tracking และท่าเต้น MMD ยังอยู่ครบ ส่วนใบหน้าจะทำตอนอัปโหลด ตัวที่ลบไปจะเลื่อนปรับเองบนตัวที่ Optimized แล้วไม่ได้",
                "메뉴, Animation, Component 어디에서도 쓰지 않는 의상의 Blendshape를 제거합니다. 현재 모양은 유지됩니다.\n\n효과: 아바타 용량과 메모리가 줄고, Mesh를 움직이는 부담도 줄어듭니다.\n\n참고: 표정, 립싱크, 눈 깜빡임, Face Tracking, MMD에 쓰는 Blendshape는 남습니다. 얼굴은 업로드할 때 처리합니다. 결과 아바타에서는 제거된 슬라이더를 직접 움직일 수 없습니다.",
                "移除服装上没有被任何菜单、Animation 或组件使用的 Blendshape，并保留当前的形状。\n\n作用：模型文件更小，占用内存更少，Mesh 变形时的负担也更小。\n\n说明：用于表情、口型、眨眼、Face Tracking 和 MMD 舞蹈的 Blendshape 会保留。面部在上传时处理。在优化后的模型上，已移除的滑条不能再手动调整。");

            Add("opt.MergeSameShapes", "Merge Blendshapes that move together", "一緒に動くブレンドシェイプを統合", "รวม Blendshape ที่ขยับพร้อมกัน", "함께 움직이는 Blendshape 합치기", "合并同步变化的 Blendshape");
            Add("tip.MergeSameShapes",
                "Blendshapes that every animation moves together, always in the same proportion, become one.\n\nWhy: the GPU has fewer Blendshapes to add up.\n\nGood to know: the movement stays exactly the same.",
                "すべてのアニメーションが常に同じ比率で一緒に動かすブレンドシェイプを1つにまとめます。\n\n効果：GPU が計算するブレンドシェイプが減ります。\n\n補足：動きはまったく変わりません。",
                "รวม Blendshape ที่ทุก Animation สั่งให้ขยับพร้อมกันในสัดส่วนเดียวกันเสมอ\n\nช่วยอะไร: GPU คำนวณ Blendshape น้อยลง\n\nควรรู้: การขยับเหมือนเดิมทุกอย่าง",
                "모든 Animation이 항상 같은 비율로 함께 움직이는 Blendshape를 하나로 합칩니다.\n\n효과: GPU가 계산할 Blendshape가 줄어듭니다.\n\n참고: 움직임은 완전히 똑같습니다.",
                "如果所有 Animation 总是以相同的比例同时驱动某些 Blendshape，就把它们合并为一个。\n\n作用：GPU 需要计算的 Blendshape 更少。\n\n说明：动作完全不变。");

            // ---------------------------------------------------------------- material

            Add("opt.RemoveHiddenPolygons", "Remove skin hidden under clothes", "服の下に隠れた肌を削除", "ลบผิวที่ซ่อนอยู่ใต้ชุด", "옷 아래 숨은 피부 제거", "移除服装下隐藏的皮肤");
            Add("tip.RemoveHiddenPolygons",
                "Removes the polygons of the body that a Shrink Blendshape has pulled together below the clothes.\n\nWhy: fewer polygons, a smaller file and less work whenever the body moves.\n\nGood to know: only for Blendshapes with Shrink in their name that are always on. Skin that a menu can show again stays. Needs Remove unused Blendshapes.",
                "シュリンク用のブレンドシェイプで服の下に縮めた、体のポリゴンを削除します。\n\n効果：ポリゴンと容量が減り、体を動かす負荷も下がります。\n\n補足：名前に Shrink または シュリンク を含み、常にオンのブレンドシェイプだけが対象です。メニューで再び表示できる肌は残ります。「未使用のブレンドシェイプを削除」が必要です。",
                "ลบ Polygon ของตัวที่ Blendshape แบบ Shrink หดไว้ใต้ชุด\n\nช่วยอะไร: Polygon น้อยลง ไฟล์เล็กลง และเบาลงเวลาขยับ\n\nควรรู้: ทำเฉพาะ Blendshape ที่มีคำว่า Shrink ในชื่อและเปิดอยู่ตลอด ผิวที่เมนูเปิดให้เห็นได้อีกจะยังอยู่ ต้องเปิด ลบ Blendshape ที่ไม่ได้ใช้ ด้วย",
                "Shrink Blendshape로 옷 아래에 줄여 둔 몸의 Polygon을 제거합니다.\n\n효과: Polygon과 용량이 줄고, 몸을 움직이는 부담도 줄어듭니다.\n\n참고: 이름에 Shrink가 있고 항상 켜져 있는 Blendshape만 해당합니다. 메뉴로 다시 보일 수 있는 피부는 남습니다. 쓰지 않는 Blendshape 제거가 필요합니다.",
                "移除身体上被 Shrink Blendshape 收缩到服装下面的 Polygon。\n\n作用：Polygon 更少，文件更小，身体移动时的负担也更小。\n\n说明：只处理名称中有 Shrink 并且始终开启的 Blendshape。菜单可以重新显示的皮肤会保留。需要开启“移除未使用的 Blendshape”。");

            Add("opt.MergeSlots", "Merge equal material slots", "同じマテリアルのスロットを統合", "รวม Material Slot ที่ซ้ำกัน", "같은 Material Slot 합치기", "合并相同的 Material Slot");
            Add("tip.MergeSlots",
                "Slots of one mesh that use the same material become one slot.\n\nWhy: every slot is drawn on its own, so fewer slots mean fewer draw calls.\n\nGood to know: slots that a menu swaps stay as they are.",
                "1つのメッシュで同じマテリアルを使っているスロットを1つにまとめます。\n\n効果：スロットごとに描画されるため、減らすほどドローコールが減ります。\n\n補足：メニューで差し替えるスロットは変更しません。",
                "รวมช่องที่ใช้ Material เดียวกันใน Mesh เดียวกัน ให้เหลือช่องเดียว\n\nช่วยอะไร: แต่ละช่องต้องวาดแยกกัน ช่องน้อยลง Draw Call ก็น้อยลง\n\nควรรู้: ช่องที่เมนูใช้สลับ Material จะไม่ถูกแตะ",
                "한 Mesh 안에서 같은 Material을 쓰는 Slot을 하나로 합칩니다.\n\n효과: Slot마다 따로 그려지므로 Slot이 줄면 Draw Call도 줄어듭니다.\n\n참고: 메뉴로 교체하는 Slot은 그대로 둡니다.",
                "同一个 Mesh 上使用相同 Material 的 Slot 会合并为一个。\n\n作用：每个 Slot 都要单独绘制，Slot 越少，Draw Call 就越少。\n\n说明：菜单会切换的 Slot 保持不变。");

            Add("opt.MergeMaterials", "Merge equal materials", "同じ設定のマテリアルを統合", "รวม Material ที่ตั้งค่าเหมือนกัน", "설정이 같은 Material 합치기", "合并设置相同的 Material");
            Add("tip.MergeMaterials",
                "Materials with different names but the same look become one. Settings without any visible effect are ignored.\n\nWhy: more slots can be merged afterwards, and less memory is used.\n\nGood to know: materials that an animation swaps stay as they are.",
                "名前が違っても見た目が同じマテリアルを1つにまとめます。見た目に影響しない設定の違いは無視します。\n\n効果：統合できるスロットが増え、メモリも減ります。\n\n補足：アニメーションで差し替えるマテリアルは変更しません。",
                "รวม Material ที่ชื่อต่างกัน แต่หน้าตาเหมือนกัน ให้เหลือตัวเดียว โดยไม่นับค่าที่ไม่มีผลกับภาพ\n\nช่วยอะไร: รวมช่องได้มากขึ้น และใช้หน่วยความจำน้อยลง\n\nควรรู้: Material ที่ Animation ใช้สลับ จะไม่ถูกแตะ",
                "이름은 달라도 똑같이 보이는 Material을 하나로 합칩니다. 화면에 영향이 없는 설정 차이는 무시합니다.\n\n효과: 합칠 수 있는 Slot이 늘어나고 메모리도 줄어듭니다.\n\n참고: Animation이 교체하는 Material은 그대로 둡니다.",
                "名称不同但外观相同的 Material 会合并为一个，对画面没有影响的设置会被忽略。\n\n作用：之后可以合并更多 Slot，内存占用也更少。\n\n说明：Animation 会切换的 Material 保持不变。");

            // ---------------------------------------------------------------- texture

            Add("opt.PackTextures", "Pack textures into an Atlas", "テクスチャをアトラス化", "รวม Texture เป็น Atlas", "Texture를 Atlas로 묶기", "把 Texture 合并为 Atlas");
            Add("tip.PackTextures",
                "Puts the textures of several materials on one shared sheet (Atlas), so the materials can become one.\n\nWhy: fewer slots and draw calls, and the empty areas of the old textures no longer fill the VRAM.\n\nGood to know: works with lilToon, Poiyomi, NonToon, UTS2, Standard, VRChat Mobile and Unlit. The textures keep their sharpness, and an Atlas is only made when it is worth it.",
                "複数のマテリアルのテクスチャを1枚のシート（アトラス）にまとめ、マテリアルも1つにします。\n\n効果：スロットとドローコールが減り、元のテクスチャの空き部分が VRAM を使わなくなります。\n\n補足：lilToon・Poiyomi・NonToon・UTS2・Standard・VRChat Mobile・Unlit に対応しています。テクスチャの鮮明さは変わらず、効果がある場合だけ作成します。",
                "รวม Texture ของหลาย Material ไว้ในแผ่นเดียว (Atlas) เพื่อให้ Material เหลืออันเดียว\n\nช่วยอะไร: ช่อง Material และ Draw Call น้อยลง และพื้นที่ว่างใน Texture เดิมไม่กิน VRAM อีก\n\nควรรู้: ใช้ได้กับ lilToon, Poiyomi, NonToon, UTS2, Standard, VRChat Mobile และ Unlit ความคมชัดเท่าเดิม และจะทำเฉพาะตอนที่คุ้ม",
                "여러 Material의 Texture를 한 장(Atlas)에 모아 Material도 하나로 만듭니다.\n\n효과: Slot과 Draw Call이 줄고, 원래 Texture의 빈 공간이 더 이상 VRAM을 차지하지 않습니다.\n\n참고: lilToon, Poiyomi, NonToon, UTS2, Standard, VRChat Mobile, Unlit에서 작동합니다. 선명도는 그대로이며, 효과가 있을 때만 만듭니다.",
                "把多个 Material 的 Texture 放到同一张图（Atlas）上，让这些 Material 合并为一个。\n\n作用：减少 Slot 和 Draw Call，原 Texture 的空白区域也不再占用 VRAM。\n\n说明：支持 lilToon、Poiyomi、NonToon、UTS2、Standard、VRChat Mobile 和 Unlit。清晰度不变，而且只在划算时才会制作。");

            Add("opt.FitTextures", "Shrink textures: High Quality", "テクスチャを縮小：High Quality", "ย่อ Texture แบบ High Quality", "Texture 축소: High Quality", "缩小 Texture：High Quality");
            Add("tip.FitTextures",
                "Makes textures smaller as far as nobody can see a difference, even from 30 cm away.\n\nWhy: textures are the largest part of VRAM and download size, and many are larger than the piece of clothing can show.\n\nGood to know: the tool makes several smaller versions, compares each of them with the original where it lies on your avatar, and takes the smallest one that still looks the same. Fine patterns and writing keep their size, even when they are only one part of a texture. Avatar Compressor then leaves these textures alone.",
                "30 cm の距離から見ても違いが分からない範囲で、テクスチャを小さくします。\n\n効果：VRAM とダウンロード容量の大部分はテクスチャで、衣装の大きさに対して必要以上に大きいものが多くあります。\n\n補足：小さくした画像をいくつか作り、アバター上で見える部分を元の画像と比べて、同じに見える中で最も小さいものを使います。細かい模様や文字は、テクスチャの一部分だけでも元のサイズを保ちます。Avatar Compressor は、これらのテクスチャをもう一度縮小しません。",
                "ย่อ Texture เท่าที่มองไม่เห็นความต่าง แม้มองใกล้แค่ 30 ซม.\n\nช่วยอะไร: Texture กิน VRAM และขนาดดาวน์โหลดมากที่สุด และหลายอันใหญ่เกินกว่าที่ชิ้นชุดจะแสดงได้\n\nควรรู้: เครื่องมือจะลองย่อหลายขนาด เทียบกับของเดิมตรงส่วนที่เห็นบนอวตารจริง แล้วใช้ขนาดเล็กที่สุดที่ยังดูเหมือนเดิม ลายละเอียดและตัวหนังสือจะคงขนาดไว้ แม้เป็นแค่บางส่วนของ Texture และ Avatar Compressor จะไม่ย่อ Texture พวกนี้ซ้ำ",
                "30cm 거리에서 봐도 차이를 알 수 없는 만큼만 Texture를 줄입니다.\n\n효과: VRAM과 다운로드 용량의 대부분은 Texture이며, 의상 크기에 비해 필요 이상으로 큰 것이 많습니다.\n\n참고: 여러 크기로 줄여 보고 아바타에서 보이는 부분을 원본과 비교한 뒤, 똑같이 보이는 것 중 가장 작은 것을 씁니다. 세밀한 무늬와 글자는 Texture의 일부분이라도 원래 크기를 유지합니다. Avatar Compressor는 이 Texture들을 다시 줄이지 않습니다.",
                "只缩小到从 30 厘米处看也看不出差别的程度。\n\n作用：Texture 占了 VRAM 和下载大小的大部分，而且很多都比服装实际需要的大。\n\n说明：工具会试做几种较小的版本，与原图在模型上看得到的部分逐一对比，然后采用看起来相同的最小版本。精细的图案和文字会保持原尺寸，即使只是 Texture 的一部分。之后 Avatar Compressor 不会再缩小这些 Texture。");

            Add("opt.CompactFormats", "Use compact texture formats", "無駄のないテクスチャ形式を使用", "ใช้ Format ของ Texture ที่ประหยัดกว่า", "더 작은 Texture 포맷 사용", "使用更省空间的 Texture 格式");
            Add("tip.CompactFormats",
                "Stores a texture in a smaller format when the shader never uses the rest, for example an alpha channel that is not visible.\n\nWhy: often half the VRAM for the same picture.\n\nGood to know: the size in pixels stays the same.",
                "表示されないアルファチャンネルなど、シェーダーが使わない部分がある場合に、より小さい形式で保存します。\n\n効果：同じ画像のまま、VRAM が半分になることもよくあります。\n\n補足：ピクセル数は変わりません。",
                "เก็บ Texture เป็น Format ที่เล็กกว่า ถ้า Shader ไม่ได้ใช้ข้อมูลส่วนที่เหลือ เช่น Alpha ที่มองไม่เห็น\n\nช่วยอะไร: มักลด VRAM ได้ครึ่งหนึ่ง โดยภาพเหมือนเดิม\n\nควรรู้: จำนวนพิกเซลเท่าเดิม",
                "보이지 않는 알파 채널처럼 Shader가 쓰지 않는 정보가 있으면 더 작은 포맷으로 저장합니다.\n\n효과: 같은 그림인데도 VRAM이 절반으로 줄어드는 경우가 많습니다.\n\n참고: 픽셀 크기는 그대로입니다.",
                "如果 Shader 用不到 Texture 的某些数据（例如看不见的 Alpha 通道），就改用更小的格式保存。\n\n作用：画面相同，VRAM 往往只要一半。\n\n说明：像素尺寸不变。");

            Add("opt.RemoveUnusedTextures", "Remove textures of switched-off effects", "オフの機能のテクスチャを外す", "เอา Texture ของเอฟเฟกต์ที่ปิดอยู่ออก", "꺼진 효과의 Texture 빼기", "移除已关闭效果的 Texture");
            Add("tip.RemoveUnusedTextures",
                "Takes textures out of material settings that are switched off, for example an Emission map while Emission is off.\n\nWhy: such textures are uploaded and loaded although nobody can see them.\n\nGood to know: this happens on copies of the materials, and only for effects that no animation switches on.",
                "エミッションがオフのときのエミッションマップなど、オフになっている機能のテクスチャをマテリアルから外します。\n\n効果：見えないのにアップロードされ、読み込まれているテクスチャをなくせます。\n\n補足：マテリアルのコピーに対して行い、アニメーションでオンになる機能には触れません。",
                "เอา Texture ออกจากช่องของเอฟเฟกต์ที่ปิดอยู่ เช่น Emission Map ตอนที่ Emission ปิด\n\nช่วยอะไร: Texture พวกนี้ถูกอัปโหลดและโหลดเข้าเครื่อง ทั้งที่ไม่มีใครเห็น\n\nควรรู้: ทำบนสำเนาของ Material เท่านั้น และไม่แตะเอฟเฟกต์ที่ Animation เปิดได้",
                "Emission이 꺼져 있을 때의 Emission Map처럼, 꺼진 효과에 들어 있는 Texture를 Material에서 뺍니다.\n\n효과: 아무도 볼 수 없는데도 업로드되고 로드되던 Texture가 사라집니다.\n\n참고: Material의 복사본에서만 작업하며, Animation이 켜는 효과는 건드리지 않습니다.",
                "从已关闭的效果中取出 Texture，例如 Emission 关闭时的 Emission Map。\n\n作用：这些 Texture 谁也看不到，却仍会被上传和加载。\n\n说明：只在 Material 的副本上进行，Animation 会打开的效果不受影响。");

            Add("opt.ShrinkTextures", "Shrink textures: Compact", "テクスチャを縮小：Compact", "ย่อ Texture แบบ Compact", "Texture 축소: Compact", "缩小 Texture：Compact");
            Add("tip.ShrinkTextures",
                "Works like High Quality, but allows a little more: nothing can be seen from half a metre away, where people usually stand.\n\nWhy: saves more VRAM. How much depends on the textures.\n\nGood to know: from very close, fine patterns can look slightly softer. This includes everything High Quality does.",
                "High Quality と同じ仕組みで、もう少しだけ小さくします。普段の会話の距離（50 cm ほど）では違いが分かりません。\n\n効果：VRAM をさらに減らせます。減る量はテクスチャによって変わります。\n\n補足：すぐ近くで見ると、細かい模様が少しぼやけて見えることがあります。High Quality の内容も含みます。",
                "ทำงานเหมือน High Quality แต่ย่อได้มากกว่านิดหน่อย มองจากระยะคุยกันปกติ (ราวครึ่งเมตร) จะไม่เห็นความต่าง\n\nช่วยอะไร: ลด VRAM ได้มากขึ้น จะได้เท่าไหร่ขึ้นอยู่กับ Texture\n\nควรรู้: ถ้ามองใกล้มากๆ ลายละเอียดอาจนุ่มลงเล็กน้อย ตัวเลือกนี้รวมสิ่งที่ High Quality ทำไว้แล้ว",
                "High Quality와 같은 방식이지만 조금 더 줄입니다. 보통 대화하는 거리(약 50cm)에서는 차이가 보이지 않습니다.\n\n효과: VRAM을 더 줄입니다. 줄어드는 양은 Texture에 따라 다릅니다.\n\n참고: 아주 가까이서 보면 세밀한 무늬가 조금 흐릿할 수 있습니다. High Quality의 내용도 포함합니다.",
                "原理与 High Quality 相同，但允许再小一点：在平时交谈的距离（约半米）看不出差别。\n\n作用：进一步减少 VRAM，减少多少取决于 Texture。\n\n说明：离得非常近时，精细的图案可能略显柔和。此选项已包含 High Quality 的全部内容。");

            // ---------------------------------------------------------------- bone

            Add("opt.RemoveBones", "Remove unused bones", "未使用のボーンを削除", "ลบ Bone ที่ไม่ได้ใช้", "쓰지 않는 Bone 제거", "移除未使用的 Bone");
            Add("tip.RemoveBones",
                "Removes bones that move no mesh and that no component or animation uses.\n\nWhy: fewer objects have to be updated in every frame.\n\nGood to know: Humanoid bones and the bones that Modular Avatar connects to stay.",
                "メッシュを動かさず、コンポーネントやアニメーションにも使われていないボーンを削除します。\n\n効果：毎フレーム更新するオブジェクトが減ります。\n\n補足：Humanoid ボーンと、Modular Avatar が接続に使うボーンは残ります。",
                "ลบ Bone ที่ไม่ได้ขยับ Mesh ไหน และไม่มี Component หรือ Animation ใช้\n\nช่วยอะไร: จำนวน Object ที่ต้องคำนวณทุกเฟรมน้อยลง\n\nควรรู้: Bone ของ Humanoid และ Bone ที่ Modular Avatar ใช้เชื่อมชุดยังอยู่ครบ",
                "어떤 Mesh도 움직이지 않고 Component나 Animation도 쓰지 않는 Bone을 제거합니다.\n\n효과: 매 프레임 갱신해야 하는 오브젝트가 줄어듭니다.\n\n참고: Humanoid Bone과 Modular Avatar가 연결에 쓰는 Bone은 남습니다.",
                "移除不影响任何 Mesh，也没有组件或 Animation 使用的 Bone。\n\n作用：每一帧需要更新的物体更少。\n\n说明：Humanoid Bone 和 Modular Avatar 连接时要用的 Bone 会保留。");

            Add("opt.RemoveEndBones", "Replace _end bones", "_end ボーンを置き換え", "แทนที่ Bone ที่ลงท้าย _end", "_end Bone 대체하기", "替换 _end Bone");
            Add("tip.RemoveEndBones",
                "Replaces the extra _end bones at the tips of hair and ribbons with the Endpoint Position of the PhysBone.\n\nWhy: fewer bones and fewer PhysBone Transforms to calculate.\n\nGood to know: only done where the tips keep their length, so everything swings as before.",
                "髪やリボンの先端にある _end ボーンを、PhysBone の Endpoint Position に置き換えます。\n\n効果：ボーンと、計算する PhysBone Transform が減ります。\n\n補足：先端の長さが変わらない場合だけ行うため、揺れ方はそのままです。",
                "แทนที่ Bone _end ที่ปลายผมและริบบิ้น ด้วยค่า Endpoint Position ของ PhysBone\n\nช่วยอะไร: Bone และ PhysBone Transform ที่ต้องคำนวณน้อยลง\n\nควรรู้: ทำเฉพาะตรงที่ความยาวปลายเท่าเดิม จึงแกว่งเหมือนเดิม",
                "머리카락과 리본 끝에 있는 _end Bone을 PhysBone의 Endpoint Position으로 대체합니다.\n\n효과: Bone과 계산할 PhysBone Transform이 줄어듭니다.\n\n참고: 끝부분 길이가 그대로인 곳에서만 하므로 흔들림은 이전과 같습니다.",
                "用 PhysBone 的 Endpoint Position 代替头发和缎带末端多余的 _end Bone。\n\n作用：Bone 更少，需要计算的 PhysBone Transform 也更少。\n\n说明：只在末端长度不变的地方进行，摆动与之前相同。");

            // ---------------------------------------------------------------- physbone

            Add("opt.RemoveUnusedPhysBones", "Remove PhysBones that do nothing", "効果のない PhysBone を削除", "ลบ PhysBone ที่ไม่มีผล", "효과 없는 PhysBone 제거", "移除无效的 PhysBone");
            Add("tip.RemoveUnusedPhysBones",
                "Removes PhysBones that move no mesh, and PhysBone Colliders that no PhysBone uses.\n\nWhy: they cost CPU time in every frame and count in the Performance Rank.\n\nGood to know: PhysBones that send parameters to the animator stay.",
                "メッシュを動かさない PhysBone と、どの PhysBone にも使われていないコライダーを削除します。\n\n効果：毎フレーム CPU を使い、Performance Rank にも数えられるため、減らすほど軽くなります。\n\n補足：アニメーターにパラメーターを送る PhysBone は残ります。",
                "ลบ PhysBone ที่ไม่ได้ขยับ Mesh ไหน และ Collider ที่ไม่มี PhysBone ใช้\n\nช่วยอะไร: ของพวกนี้กิน CPU ทุกเฟรม และถูกนับใน Performance Rank\n\nควรรู้: PhysBone ที่ส่งค่าให้ Animator ยังอยู่",
                "어떤 Mesh도 움직이지 않는 PhysBone과, 어떤 PhysBone도 쓰지 않는 Collider를 제거합니다.\n\n효과: 매 프레임 CPU를 쓰고 Performance Rank에도 포함되던 것들이 사라집니다.\n\n참고: Animator에 파라미터를 보내는 PhysBone은 남습니다.",
                "移除不影响任何 Mesh 的 PhysBone，以及没有 PhysBone 使用的 Collider。\n\n作用：它们每一帧都会占用 CPU，也会计入 Performance Rank。\n\n说明：向 Animator 发送参数的 PhysBone 会保留。");

            Add("opt.MergePhysBones", "Merge equal PhysBones", "同じ設定の PhysBone を統合", "รวม PhysBone ที่ตั้งค่าเหมือนกัน", "설정이 같은 PhysBone 합치기", "合并设置相同的 PhysBone");
            Add("tip.MergePhysBones",
                "PhysBones with the same settings on the same parent bone share one component.\n\nWhy: fewer PhysBone Components, which count in the Performance Rank.\n\nGood to know: everything swings as before. PhysBones that can be grabbed are left to the next option.",
                "同じ親ボーンに付いた、設定が同じ PhysBone を1つのコンポーネントにまとめます。\n\n効果：Performance Rank に数えられる PhysBone Component が減ります。\n\n補足：揺れ方は変わりません。つかめる PhysBone は次の項目で扱います。",
                "รวม PhysBone ที่ตั้งค่าเหมือนกันและอยู่ใต้ Bone เดียวกัน ให้ใช้ Component เดียว\n\nช่วยอะไร: จำนวน PhysBone Component ที่นับใน Performance Rank น้อยลง\n\nควรรู้: แกว่งเหมือนเดิม ส่วน PhysBone ที่จับเล่นได้ อยู่ในตัวเลือกถัดไป",
                "같은 부모 Bone에 붙어 있고 설정이 같은 PhysBone을 하나의 Component로 합칩니다.\n\n효과: Performance Rank에 포함되는 PhysBone Component가 줄어듭니다.\n\n참고: 흔들림은 이전과 같습니다. 잡을 수 있는 PhysBone은 다음 옵션에서 다룹니다.",
                "位于同一个父 Bone 下、设置相同的 PhysBone 会合并为一个组件。\n\n作用：减少会计入 Performance Rank 的 PhysBone Component。\n\n说明：摆动与之前相同。可以抓取的 PhysBone 由下一个选项处理。");

            Add("opt.MergeGrabbable", "Also merge PhysBones that can be grabbed", "つかめる PhysBone も統合", "รวม PhysBone ที่จับเล่นได้ด้วย", "잡을 수 있는 PhysBone도 합치기", "同时合并可以抓取的 PhysBone");
            Add("tip.MergeGrabbable",
                "Also merges PhysBones that can be grabbed with their neighbours on the same side of the body.\n\nWhy: saves many more PhysBone Components, above all on skirts and ribbons.\n\nGood to know: only one ribbon of each group can be grabbed at a time. Tips of almost the same length share one length, so they may swing very slightly differently.",
                "つかめる PhysBone も、体の同じ側にある隣どうしで統合します。\n\n効果：特にスカートやリボンで、PhysBone Component をさらに大きく減らせます。\n\n補足：同じグループでは同時に1本しかつかめません。先端の長さがほぼ同じものは長さを共通にするため、揺れ方がごくわずかに変わることがあります。",
                "รวม PhysBone ที่จับเล่นได้ กับเส้นข้างๆ ที่อยู่ฝั่งเดียวกันของตัว\n\nช่วยอะไร: ลด PhysBone Component ได้อีกมาก โดยเฉพาะกระโปรงและริบบิ้น\n\nควรรู้: ในกลุ่มเดียวกันจะจับได้ทีละเส้น และปลายที่ยาวเกือบเท่ากันจะใช้ความยาวเดียวกัน จึงอาจแกว่งต่างจากเดิมนิดเดียว",
                "잡을 수 있는 PhysBone도 몸의 같은 쪽에 있는 옆 가닥과 합칩니다.\n\n효과: 특히 스커트와 리본에서 PhysBone Component를 훨씬 더 줄일 수 있습니다.\n\n참고: 같은 그룹에서는 한 번에 한 가닥만 잡을 수 있습니다. 끝 길이가 거의 같은 가닥은 길이를 함께 쓰므로 흔들림이 아주 조금 달라질 수 있습니다.",
                "把可以抓取的 PhysBone 也与身体同一侧的相邻部分合并。\n\n作用：能再减少许多 PhysBone Component，裙子和缎带尤其明显。\n\n说明：同一组中一次只能抓住一条。末端长度几乎相同的会共用一个长度，摆动可能有极细微的差别。");

            Add("opt.StopHiddenPhysBones", "Stop PhysBones of hidden clothes", "非表示の衣装の PhysBone を停止", "หยุด PhysBone ของชุดที่ซ่อนอยู่", "숨긴 의상의 PhysBone 멈추기", "停用隐藏服装的 PhysBone");
            Add("tip.StopHiddenPhysBones",
                "Switches PhysBones off together with the clothes they move.\n\nWhy: the avatar only calculates what can be seen, which helps a lot with many outfits.\n\nGood to know: done during the upload. They start again as soon as the clothes are shown.",
                "衣装を非表示にしたとき、その衣装を動かす PhysBone も一緒に止めます。\n\n効果：見えている部分だけを計算するため、衣装の多いアバターほど軽くなります。\n\n補足：アップロード時に行います。衣装を表示すると、すぐにまた動き始めます。",
                "ปิด PhysBone ไปพร้อมกับชุดที่มันขยับ\n\nช่วยอะไร: คำนวณเฉพาะส่วนที่มองเห็น ยิ่งมีหลายชุดยิ่งช่วยได้มาก\n\nควรรู้: ทำตอนอัปโหลด และจะทำงานต่อทันทีเมื่อเปิดชุดนั้น",
                "의상을 숨기면 그 의상을 움직이는 PhysBone도 함께 끕니다.\n\n효과: 보이는 부분만 계산하므로 의상이 많은 아바타일수록 가벼워집니다.\n\n참고: 업로드할 때 처리합니다. 의상을 다시 켜면 바로 작동합니다.",
                "隐藏服装时，同时关闭驱动它的 PhysBone。\n\n作用：只计算看得见的部分，服装越多效果越明显。\n\n说明：在上传时处理。重新显示服装后会立即恢复。");

            // ---------------------------------------------------------------- animator

            Add("opt.MergeToggleLayers", "Merge toggle layers", "オン/オフのレイヤーを統合", "รวม Layer ของปุ่มเปิดปิด", "켜기/끄기 Layer 합치기", "合并开关 Layer");
            Add("tip.MergeToggleLayers",
                "Joins simple layers of the FX animator into one layer with a Direct Blend Tree: on/off switches, and layers that pick one of several things, such as a nail color.\n\nWhy: every layer costs CPU time in every frame, so avatars with many toggles become much lighter.\n\nGood to know: done during the upload, after Modular Avatar and VRCFury. Left to d4rkAvatarOptimizer or AAO: Avatar Optimizer when one of them is on the avatar.",
                "FX アニメーターの単純なレイヤーを、Direct Blend Tree を使った1つのレイヤーにまとめます。オン/オフの切り替えと、ネイルの色のように複数から1つを選ぶものが対象です。\n\n効果：レイヤーは毎フレーム CPU を使うため、切り替えの多いアバターほど軽くなります。\n\n補足：アップロード時に、Modular Avatar と VRCFury の後で行います。d4rkAvatarOptimizer や AAO: Avatar Optimizer が付いている場合は、そちらに任せます。",
                "รวม Layer แบบง่ายใน FX Animator ให้เหลือ Layer เดียว ด้วย Direct Blend Tree ทั้งแบบเปิดปิด และแบบเลือกหนึ่งอย่างจากหลายอย่าง เช่น สีเล็บ\n\nช่วยอะไร: ทุก Layer กิน CPU ทุกเฟรม ยิ่งมีปุ่มเปิดปิดเยอะยิ่งเบาลงมาก\n\nควรรู้: ทำตอนอัปโหลด หลังจาก Modular Avatar และ VRCFury ถ้าอวตารมี d4rkAvatarOptimizer หรือ AAO: Avatar Optimizer อยู่ จะปล่อยให้ตัวนั้นทำแทน",
                "FX Animator의 단순한 Layer를 Direct Blend Tree를 쓰는 하나의 Layer로 합칩니다. 켜기/끄기와, 네일 색처럼 여러 개 중 하나를 고르는 Layer가 대상입니다.\n\n효과: Layer마다 매 프레임 CPU를 쓰므로 토글이 많은 아바타일수록 훨씬 가벼워집니다.\n\n참고: 업로드할 때 Modular Avatar와 VRCFury 다음에 처리합니다. 아바타에 d4rkAvatarOptimizer나 AAO: Avatar Optimizer가 있으면 그쪽에 맡깁니다.",
                "用 Direct Blend Tree 把 FX Animator 中简单的 Layer 合并为一个 Layer，包括开关，以及像指甲颜色这样多选一的 Layer。\n\n作用：每个 Layer 每一帧都会占用 CPU，开关越多的模型效果越明显。\n\n说明：在上传时、Modular Avatar 和 VRCFury 之后处理。如果模型上有 d4rkAvatarOptimizer 或 AAO: Avatar Optimizer，就交给它们处理。");

            Add("opt.RemoveUselessLayers", "Remove layers that do nothing", "効果のないレイヤーを削除", "ลบ Layer ที่ไม่มีผล", "효과 없는 Layer 제거", "移除无效的 Layer");
            Add("tip.RemoveUselessLayers",
                "Removes FX layers without any effect: empty ones, and ones that only animate things that are not on the avatar. Animations for missing things and parameters that nothing reads go as well.\n\nWhy: every layer costs CPU time in every frame, even an empty one.\n\nGood to know: done during the upload.",
                "空のレイヤーや、アバターに存在しないものだけを動かす、効果のない FX レイヤーを削除します。存在しないものへのアニメーションや、どこからも読まれないパラメーターも削除します。\n\n効果：空のレイヤーでも毎フレーム CPU を使うため、その分軽くなります。\n\n補足：アップロード時に行います。",
                "ลบ FX Layer ที่ไม่มีผล เช่น Layer ว่าง หรือ Layer ที่สั่งของที่ไม่มีอยู่บนอวตาร รวมถึง Animation ของสิ่งที่ไม่มีแล้ว และ Parameter ที่ไม่มีอะไรอ่าน\n\nช่วยอะไร: ทุก Layer กิน CPU ทุกเฟรม แม้จะว่างเปล่า\n\nควรรู้: ทำตอนอัปโหลด",
                "비어 있거나 아바타에 없는 것만 움직이는, 효과 없는 FX Layer를 제거합니다. 없는 대상을 움직이는 Animation과 아무 데서도 읽지 않는 Parameter도 제거합니다.\n\n효과: 빈 Layer도 매 프레임 CPU를 쓰므로 그만큼 가벼워집니다.\n\n참고: 업로드할 때 처리합니다.",
                "移除没有任何效果的 FX Layer，例如空的 Layer，或只控制模型上不存在的物体的 Layer。针对不存在物体的 Animation，以及没有任何地方读取的 Parameter 也会一并移除。\n\n作用：即使是空的 Layer，每一帧也会占用 CPU。\n\n说明：在上传时处理。");

            // ---------------------------------------------------------------- avatar

            Add("opt.RemoveUnusedObjects", "Remove unused objects", "未使用のオブジェクトを削除", "ลบ Object ที่ไม่ได้ใช้", "쓰지 않는 오브젝트 제거", "移除未使用的物体");
            Add("tip.RemoveUnusedObjects",
                "Removes switched-off objects that nothing on the avatar can switch on, renderers without a mesh, and empty objects.\n\nWhy: a smaller avatar with fewer objects.\n\nGood to know: setup objects of other tools stay. Use the exclude list below for anything you want to keep.",
                "オフのままでどこからもオンにできないオブジェクト、メッシュのないレンダラー、空のオブジェクトを削除します。\n\n効果：アバターの容量とオブジェクト数が減ります。\n\n補足：他のツールの設定用オブジェクトは残ります。残したいものは下の除外リストに入れてください。",
                "ลบ Object ที่ปิดอยู่และไม่มีอะไรเปิดได้ Renderer ที่ไม่มี Mesh และ Object ว่าง\n\nช่วยอะไร: อวตารเล็กลง และมี Object น้อยลง\n\nควรรู้: Object ตั้งค่าของเครื่องมืออื่นยังอยู่ ถ้ามีชิ้นไหนอยากเก็บไว้ ให้ใส่ในรายการยกเว้นด้านล่าง",
                "꺼져 있고 어디에서도 켤 수 없는 오브젝트, Mesh가 없는 Renderer, 빈 오브젝트를 제거합니다.\n\n효과: 아바타 용량과 오브젝트 수가 줄어듭니다.\n\n참고: 다른 도구의 설정용 오브젝트는 남습니다. 남기고 싶은 것은 아래 제외 목록에 넣어 주세요.",
                "移除已关闭且无法被任何东西打开的物体、没有 Mesh 的 Renderer，以及空物体。\n\n作用：模型更小，物体更少。\n\n说明：其他工具的设置用物体会保留。想保留的物体请放进下方的排除列表。");

            // ---------------------------------------------------------------- safety

            Add("opt.CheckLook", "Compare pictures before and after", "前後の画像を比較して確認", "เทียบภาพก่อนและหลัง", "전후 이미지를 비교해 확인", "对比优化前后的画面");
            Add("tip.CheckLook",
                "Looks at every changed piece of clothing from several sides, before and after, and takes a merge back when it looks different.\n\nWhy: keeps the look as it was, also with unusual shaders.\n\nGood to know: takes a few seconds more. The pictures are only compared in memory and never saved.",
                "変更した部分を複数の方向から前後で見比べ、見た目が違うときはその統合を取り消します。\n\n効果：特殊なシェーダーでも見た目を保てます。\n\n補足：数秒長くかかります。画像はメモリ内で比較するだけで、保存しません。",
                "ดูชิ้นที่เปลี่ยนจากหลายมุม เทียบก่อนกับหลัง ถ้าภาพต่างกันจะยกเลิกการรวมชิ้นนั้น\n\nช่วยอะไร: หน้าตาเหมือนเดิม แม้ใช้ Shader แปลกๆ\n\nควรรู้: ใช้เวลาเพิ่มไม่กี่วินาที ภาพใช้เทียบในหน่วยความจำเท่านั้น ไม่มีการบันทึก",
                "바뀐 부분을 여러 방향에서 전후로 비교하고, 다르게 보이면 그 합치기를 취소합니다.\n\n효과: 특이한 Shader를 써도 겉모습이 유지됩니다.\n\n참고: 몇 초 더 걸립니다. 이미지는 메모리에서만 비교하며 저장하지 않습니다.",
                "从多个角度对比每个被修改部分的前后画面，如果看起来不同，就撤销这次合并。\n\n作用：即使使用特殊的 Shader，也能保持外观不变。\n\n说明：会多花几秒钟。画面只在内存中比较，不会保存。");

            Add("opt.KeepMmd", "Keep MMD dances working", "MMD ダンスに対応したままにする", "ให้ท่าเต้น MMD ใช้ได้เหมือนเดิม", "MMD 댄스 계속 지원", "保持 MMD 舞蹈可用");
            Add("tip.KeepMmd",
                "Leaves the first three FX layers in their place, because MMD worlds switch some of them off to move the face.\n\nTurn this off only if you never visit MMD worlds. Then a few more layers can be merged.",
                "MMD ワールドは表情を動かすために最初のほうの FX レイヤーをオフにするため、最初の3つのレイヤーをそのままにします。\n\nMMD ワールドに行かない場合だけオフにしてください。統合できるレイヤーが少し増えます。",
                "คง FX Layer สามอันแรกไว้ที่เดิม เพราะโลก MMD จะปิดบาง Layer ในกลุ่มนี้เพื่อขยับใบหน้า\n\nปิดตัวเลือกนี้เฉพาะเมื่อไม่เคยเข้าโลก MMD แล้วจะรวม Layer ได้เพิ่มอีกเล็กน้อย",
                "MMD 월드는 표정을 움직이려고 앞쪽 FX Layer 일부를 끄기 때문에, 처음 세 Layer를 제자리에 둡니다.\n\nMMD 월드에 가지 않을 때만 끄세요. 합칠 수 있는 Layer가 조금 늘어납니다.",
                "MMD 世界会关闭前几个 FX Layer 来控制表情，因此前三个 Layer 保持原位。\n\n只有从不去 MMD 世界时才关闭此项，这样可以再多合并几个 Layer。");

            Add("opt.ReplaceOthers", "Replace other optimizers", "他の最適化ツールの代わりに処理", "ทำงานแทนเครื่องมือ Optimize อื่น", "다른 최적화 도구를 대신하기", "代替其他优化工具");
            Add("tip.ReplaceOthers",
                "On: d4rkAvatarOptimizer, AAO Trace And Optimize and Avatar Compressor are switched off on the copy that is uploaded, and their steps are done here.\nOff: they keep their part of the work.\n\nGood to know: the avatar in the scene is not changed. What you excluded in those tools is left alone here too. Other AAO components keep working. Needs Merge meshes and Merge toggle layers, and for Avatar Compressor one of the Shrink textures options.",
                "オン：アップロードされるコピーで d4rkAvatarOptimizer、AAO Trace And Optimize、Avatar Compressor をオフにし、その処理をこのツールで行います。\nオフ：それぞれのツールが担当する処理を続けます。\n\n補足：シーンのアバターは変更しません。それらのツールで除外したものは、ここでも変更しません。AAO の他のコンポーネントはそのまま動きます。「メッシュを結合」と「オン/オフのレイヤーを統合」が必要です。Avatar Compressor には「テクスチャを縮小」のどちらかが必要です。",
                "เปิด: ปิด d4rkAvatarOptimizer, AAO Trace And Optimize และ Avatar Compressor บนตัวสำเนาที่อัปโหลด แล้วทำงานส่วนนั้นที่นี่แทน\nปิด: เครื่องมือเหล่านั้นยังทำงานส่วนของตัวเอง\n\nควรรู้: อวตารใน Scene ไม่ถูกแก้ สิ่งที่ยกเว้นไว้ในเครื่องมือเหล่านั้นจะไม่ถูกแก้ที่นี่ด้วย Component อื่นของ AAO ยังทำงาน ต้องเปิดการรวม Mesh และการรวม Layer เปิดปิด ส่วน Avatar Compressor ต้องเปิดการย่อ Texture อย่างใดอย่างหนึ่ง",
                "켜기: 업로드되는 복사본에서 d4rkAvatarOptimizer, AAO Trace And Optimize, Avatar Compressor를 끄고 그 작업을 여기서 합니다.\n끄기: 각 도구가 맡은 작업을 계속합니다.\n\n참고: 씬의 아바타는 바뀌지 않습니다. 그 도구에서 제외한 것은 여기서도 그대로 둡니다. AAO의 다른 Component는 계속 작동합니다. Mesh 합치기와 켜기/끄기 Layer 합치기가 필요하고, Avatar Compressor에는 Texture 축소 옵션 중 하나가 필요합니다.",
                "开启：在上传用的副本上关闭 d4rkAvatarOptimizer、AAO Trace And Optimize 和 Avatar Compressor，它们的步骤由本工具完成。\n关闭：它们继续处理各自的部分。\n\n说明：场景中的模型不会改变。在那些工具中排除的内容，这里也保持不变。AAO 的其他组件照常运行。需要开启合并 Mesh 和合并开关 Layer；对于 Avatar Compressor，需要开启其中一个缩小 Texture 选项。");

            Add("opt.InPlayMode", "Also optimize in Play Mode", "再生モードでも最適化", "Optimized ตอนกด Play ด้วย", "Play Mode에서도 최적화", "在 Play Mode 中也优化");
            Add("tip.InPlayMode",
                "On: when you press Play, you test the avatar exactly as it will be uploaded.\nOff: Play Mode starts quickly and shows the avatar without the changes of this tool.\n\nGood to know: with many outfits, Play Mode starts about half a minute later. Works with NDMF \"Apply on Play\" and only for Apply on Upload.",
                "オン：再生ボタンを押すと、アップロードされるものと同じ状態でテストできます。\nオフ：再生モードがすぐに始まり、このツールで変更する前のアバターが表示されます。\n\n補足：衣装が多いと、再生モードの開始が30秒ほど遅くなります。NDMF の「Apply on Play」と連携し、Apply on Upload の場合だけ有効です。",
                "เปิด: กด Play แล้วได้ลองอวตารแบบเดียวกับที่จะอัปโหลด\nปิด: เข้า Play Mode ได้เร็ว และเห็นอวตารแบบที่เครื่องมือนี้ยังไม่แก้\n\nควรรู้: ถ้ามีหลายชุด จะเข้า Play Mode ช้าลงราวครึ่งนาที ทำงานร่วมกับ \"Apply on Play\" ของ NDMF และใช้ได้เฉพาะแบบ Apply on Upload",
                "켜기: Play를 누르면 업로드될 모습 그대로 테스트할 수 있습니다.\n끄기: Play Mode가 빨리 시작되고, 이 도구가 바꾸기 전의 아바타가 보입니다.\n\n참고: 의상이 많으면 Play Mode가 30초 정도 늦게 시작됩니다. NDMF의 \"Apply on Play\"와 함께 작동하며 Apply on Upload에서만 쓸 수 있습니다.",
                "开启：按下 Play 后，可以按上传后的样子测试模型。\n关闭：Play Mode 启动更快，显示的是本工具修改之前的模型。\n\n说明：服装较多时，Play Mode 会晚约半分钟启动。与 NDMF 的“Apply on Play”配合使用，只对 Apply on Upload 有效。");

            Add("opt.KeepAvatarId", "Keep the avatar ID on the clone", "クローンにアバター ID を引き継ぐ", "ให้โคลนใช้ Avatar ID เดิม", "클론에 아바타 ID 유지", "克隆体保留 Avatar ID");
            Add("tip.KeepAvatarId",
                "On: uploading the clone replaces the avatar you uploaded before.\nOff: uploading the clone makes a new avatar, and the old one stays.\n\nOnly matters for Create Clone Avatar. Apply on Upload always keeps the ID.",
                "オン：クローンをアップロードすると、アップロード済みのアバターが置き換わります。\nオフ：新しいアバターとしてアップロードされ、前のアバターは残ります。\n\nCreate Clone Avatar の場合だけ関係します。Apply on Upload では常に同じ ID を使います。",
                "เปิด: อัปโหลดโคลนแล้ว จะทับอวตารตัวที่เคยอัปโหลดไว้\nปิด: อัปโหลดโคลนแล้ว จะได้อวตารตัวใหม่ ตัวเดิมยังอยู่\n\nมีผลเฉพาะแบบ Create Clone Avatar ส่วน Apply on Upload ใช้ ID เดิมเสมอ",
                "켜기: 클론을 업로드하면 이전에 올린 아바타를 덮어씁니다.\n끄기: 클론을 업로드하면 새 아바타가 만들어지고 이전 아바타는 남습니다.\n\nCreate Clone Avatar에서만 의미가 있습니다. Apply on Upload는 항상 같은 ID를 씁니다.",
                "开启：上传克隆体会替换之前上传的模型。\n关闭：上传克隆体会创建新的模型，原来的保留。\n\n只对 Create Clone Avatar 有效。Apply on Upload 始终使用原来的 ID。");
        }
    }
}
