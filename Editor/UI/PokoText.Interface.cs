namespace PokoOptimizedTool
{
    internal static partial class PokoText
    {
        static void AddInterface()
        {
            Add("ui.tagline", "Makes avatars lighter. The original is never changed.", "アバターを軽くします。元のアバターは変更しません。", "ทำให้อวตารเบาลง โดยไม่แตะตัวต้นฉบับ", "아바타를 가볍게 만듭니다. 원본은 바꾸지 않습니다.", "让模型更轻，不改动原模型。");
            Add("tip.language", "Language of this tool", "このツールの表示言語", "ภาษาของเครื่องมือนี้", "이 도구의 언어", "此工具的语言");
            Add("tip.version", "Version of this tool. All changes are listed in CHANGELOG.md.", "このツールのバージョンです。変更点は CHANGELOG.md にあります。", "เวอร์ชันของเครื่องมือนี้ ดูรายการที่เปลี่ยนได้ใน CHANGELOG.md", "이 도구의 버전입니다. 변경 내용은 CHANGELOG.md에 있습니다.", "此工具的版本。更新内容见 CHANGELOG.md。");
            Add("ui.update", "Version {0} is available. You have {1}.", "バージョン {0} が公開されています。今お使いのものは {1} です。", "มีเวอร์ชันใหม่ {0} แล้ว ตอนนี้ใช้ {1} อยู่", "새 버전 {0}이(가) 나왔습니다. 지금 버전은 {1}입니다.", "新版本 {0} 已发布，当前使用的是 {1}。");
            Add("ui.update.vcc", "Update it in VCC: Manage Project > Poko Optimized Tool.", "VCC の Manage Project > Poko Optimized Tool で更新できます。", "อัปเดตใน VCC ที่ Manage Project > Poko Optimized Tool", "VCC의 Manage Project > Poko Optimized Tool에서 업데이트하세요.", "请在 VCC 的 Manage Project > Poko Optimized Tool 中更新。");
            Add("ui.update.package", "Download the new .unitypackage and import it over this version.", "新しい .unitypackage をダウンロードし、このまま上書きでインポートしてください。", "ดาวน์โหลด .unitypackage ตัวใหม่ แล้ว Import ทับได้เลย", "새 .unitypackage를 받아 그대로 덮어서 임포트하세요.", "请下载新的 .unitypackage，直接覆盖导入即可。");
            Add("ui.update.open", "See the new version", "新しいバージョンを見る", "ดูเวอร์ชันใหม่", "새 버전 보기", "查看新版本");
            Add("ui.update.hide", "Hide this one", "今回は表示しない", "ไม่ต้องเตือนรุ่นนี้", "이 버전은 숨기기", "不再提示此版本");
            Add("tip.update.open", "Opens the page of this version on GitHub, with everything that is new and the files to download.", "このバージョンの GitHub のページを開きます。変更点とダウンロードファイルがあります。", "เปิดหน้าของเวอร์ชันนี้บน GitHub มีรายการสิ่งที่เปลี่ยนและไฟล์ให้ดาวน์โหลด", "GitHub에서 이 버전의 페이지를 엽니다. 바뀐 점과 받을 파일이 있습니다.", "打开此版本的 GitHub 页面，可查看更新内容并下载文件。");
            Add("tip.update.hide", "Hides this message until there is a version newer than this one.", "これより新しいバージョンが出るまで、このメッセージを表示しません。", "ซ่อนข้อความนี้ไว้ จนกว่าจะมีรุ่นที่ใหม่กว่านี้อีก", "이보다 더 새로운 버전이 나올 때까지 이 메시지를 숨깁니다.", "隐藏此提示，直到有比它更新的版本。");

            // ---------------------------------------------------------------- avatar

            Add("ui.avatar", "Avatar", "アバター", "อวตาร", "아바타", "模型");
            Add("tip.avatar", "The avatar from the scene that you want to make lighter. It needs a VRC Avatar Descriptor.", "軽くしたいシーン上のアバターです。VRC Avatar Descriptor が必要です。", "อวตารในฉากที่อยากทำให้เบาลง ต้องมี VRC Avatar Descriptor", "가볍게 만들 씬의 아바타입니다. VRC Avatar Descriptor가 필요합니다.", "场景中想要减轻负担的模型，需要带有 VRC Avatar Descriptor。");
            Add("ui.noAvatar", "Drag an avatar from the scene into this field. It needs a VRC Avatar Descriptor.", "シーンのアバターをこの欄にドラッグしてください。VRC Avatar Descriptor が必要です。", "ลากอวตารจากในฉากมาใส่ช่องนี้ ต้องมี VRC Avatar Descriptor", "씬의 아바타를 이 칸에 끌어다 놓으세요. VRC Avatar Descriptor가 필요합니다.", "请把场景中的模型拖到这里，需要带有 VRC Avatar Descriptor。");
            Add("ui.notRoot", "This component has to be on the avatar root, next to the VRC Avatar Descriptor.", "このコンポーネントは、VRC Avatar Descriptor が付いたアバターのルートに付けてください。", "ต้องใส่ Component นี้ที่ตัวหลักของอวตาร ตรงที่มี VRC Avatar Descriptor", "이 Component는 VRC Avatar Descriptor가 있는 아바타 루트에 붙여야 합니다.", "此组件必须放在带有 VRC Avatar Descriptor 的模型根物体上。");
            Add("ui.playMode", "Leave Play Mode first.", "先に再生モードを終了してください。", "ออกจาก Play Mode ก่อน", "먼저 Play Mode를 종료하세요.", "请先退出 Play Mode。");
            Add("ui.prefabMode", "Close Prefab Mode first. The copy is placed next to the original, and there is no room for it here.", "先に Prefab Mode を閉じてください。コピーは元の隣に置かれますが、ここには置けません。", "ออกจาก Prefab Mode ก่อน เพราะสำเนาจะถูกวางไว้ข้างตัวเดิม ซึ่งในนี้วางไม่ได้", "먼저 Prefab Mode를 닫으세요. 복사본은 원본 옆에 놓이는데 여기에는 놓을 수 없습니다.", "请先退出 Prefab Mode。副本会放在原物体旁边，而这里无法放置。");
            Add("ui.leftover", "Unused folders: {0} ({1} MB)", "未使用のフォルダー：{0} 個 ({1} MB)", "โฟลเดอร์ที่ไม่ใช้แล้ว: {0} ({1} MB)", "쓰지 않는 폴더: {0}개 ({1} MB)", "未使用的文件夹：{0} 个 ({1} MB)");
            Add("ui.leftover.clean", "Clean up", "削除", "ลบทิ้ง", "정리", "清理");
            Add("tip.leftover",
                "Files of optimized copies that were deleted by hand or taken back with Undo. No scene, no prefab and no other file of this project uses them.\n\nThey go into the recycle bin, and you are asked first.",
                "手で削除した、または元に戻す (Undo) で消した最適化済みコピーのファイルです。このプロジェクトのシーン、Prefab、その他のファイルでは使われていません。\n\n確認のあと、ごみ箱に移動します。",
                "ไฟล์ของสำเนาที่ถูกลบเอง หรือถูก Undo ไปแล้ว ไม่มีฉาก Prefab หรือไฟล์อื่นในโปรเจกต์นี้ใช้อยู่\n\nจะถามก่อน แล้วย้ายไปถังขยะ",
                "직접 지웠거나 Undo로 되돌린 최적화 복사본의 파일입니다. 이 프로젝트의 씬, Prefab, 다른 파일에서 쓰지 않습니다.\n\n먼저 확인한 뒤 휴지통으로 옮깁니다.",
                "手动删除或用 Undo 撤销的优化副本留下的文件。本项目的场景、Prefab 和其他文件都没有使用它们。\n\n确认后会移到回收站。");
            Add("ui.leftover.ask", "Move these unused folders to the recycle bin?\n\n{0}\n\nAfter that, Undo and Redo can not bring their copies back.", "これらの未使用フォルダーをごみ箱に移動しますか？\n\n{0}\n\n移動後は、Undo や Redo でコピーを元に戻せません。", "ย้ายโฟลเดอร์ที่ไม่ใช้แล้วเหล่านี้ไปถังขยะไหม\n\n{0}\n\nหลังจากนี้ Undo และ Redo จะเรียกสำเนาของโฟลเดอร์เหล่านี้กลับมาไม่ได้", "쓰지 않는 이 폴더들을 휴지통으로 옮길까요?\n\n{0}\n\n옮긴 뒤에는 Undo와 Redo로 복사본을 되살릴 수 없습니다.", "要把这些未使用的文件夹移到回收站吗？\n\n{0}\n\n之后无法再用 Undo 或 Redo 恢复对应的副本。");
            Add("log.filesKept", "The files in {0} are kept because something else still uses them, for example a prefab or another copy.", "{0} のファイルは、Prefab や別のコピーなどがまだ使っているため残しました。", "เก็บไฟล์ใน {0} ไว้ เพราะยังมีอย่างอื่นใช้อยู่ เช่น Prefab หรือสำเนาตัวอื่น", "{0}의 파일은 Prefab이나 다른 복사본 등이 아직 쓰고 있어 남겨 두었습니다.", "{0} 中的文件仍被其他内容使用（例如 Prefab 或另一个副本），因此已保留。");
            Add("ui.isClone", "This is the optimized clone of \"{0}\".", "これは「{0}」の最適化済みクローンです。", "ตัวนี้คือโคลนของ \"{0}\" ที่ Optimized แล้ว", "\"{0}\"의 최적화된 클론입니다.", "这是“{0}”优化后的克隆体。");
            Add("ui.isLostClone", "This is an optimized clone. Its original is no longer in the scene.", "これは最適化済みクローンです。元のアバターはシーンにありません。", "ตัวนี้คือโคลนที่ Optimized แล้ว แต่ไม่พบต้นฉบับในฉาก", "최적화된 클론입니다. 원본은 씬에 없습니다.", "这是优化后的克隆体，但场景中已找不到原模型。");
            Add("ui.toOriginal", "Go to the original", "元のアバターへ", "ไปที่ตัวต้นฉบับ", "원본으로 이동", "转到原模型");
            Add("tip.toOriginal", "Selects the original avatar. Settings are changed there, and the clone is made again from it.", "元のアバターを選択します。設定は元のアバターで変更し、クローンはそこから作り直します。", "เลือกอวตารต้นฉบับ ให้ปรับการตั้งค่าที่ตัวนั้น แล้วสร้างโคลนใหม่", "원본 아바타를 선택합니다. 설정은 원본에서 바꾸고 클론을 다시 만드세요.", "选中原模型。请在原模型上修改设置，然后重新创建克隆体。");
            Add("ui.state.none", "No avatar", "未選択", "ยังไม่ได้เลือก", "선택 안 됨", "未选择");
            Add("ui.state.ready", "Ready", "準備完了", "พร้อม", "준비됨", "就绪");
            Add("ui.state.clone", "Clone ready", "クローンあり", "มีโคลนแล้ว", "클론 있음", "已有克隆体");
            Add("ui.state.upload", "Apply on Upload is ON", "Apply on Upload がオン", "Apply on Upload เปิดอยู่", "Apply on Upload 켜짐", "Apply on Upload 已开启");
            Add("ui.state.off", "Not on upload", "アップロード時はオフ", "ไม่ทำตอนอัปโหลด", "업로드 시 꺼짐", "上传时不处理");

            // ---------------------------------------------------------------- mode

            Add("ui.mode", "How to use it", "使い方を選ぶ", "เลือกวิธีใช้", "사용 방법", "使用方式");
            Add("mode.CreateClone", "Create Clone Avatar");
            Add("mode.CreateClone.sub", "Makes a separate optimized avatar in the scene", "シーンに最適化済みアバターを別に作成", "สร้างอวตารที่ Optimized แล้วแยกอีกตัวในฉาก", "씬에 최적화된 아바타를 따로 만들기", "在场景中另外创建优化后的模型");
            Add("tip.mode.CreateClone",
                "Makes a second avatar named \"… (Optimized)\" next to the original. You can look at it, test it and upload it like any other avatar.\n\nGood for: checking everything yourself before the upload.\n\nGood to know: the original stays as it is. After changing the original, create the clone again.",
                "元のアバターの隣に「… (Optimized)」という名前のアバターを作成します。確認・テストして、普通のアバターと同じようにアップロードできます。\n\nおすすめ：アップロード前に自分で確認したい場合。\n\n補足：元のアバターは変わりません。元を変更したら、クローンを作り直してください。",
                "สร้างอวตารอีกตัวชื่อ \"… (Optimized)\" ข้างตัวต้นฉบับ ดู ทดสอบ และอัปโหลดได้เหมือนอวตารทั่วไป\n\nเหมาะกับ: คนที่อยากตรวจทุกอย่างเองก่อนอัปโหลด\n\nควรรู้: ตัวต้นฉบับไม่เปลี่ยน ถ้าแก้ตัวต้นฉบับทีหลัง ให้สร้างโคลนใหม่",
                "원본 옆에 \"… (Optimized)\"라는 아바타를 하나 더 만듭니다. 살펴보고 테스트한 뒤 일반 아바타처럼 업로드할 수 있습니다.\n\n추천: 업로드하기 전에 직접 모두 확인하고 싶을 때.\n\n참고: 원본은 그대로입니다. 원본을 바꾸면 클론을 다시 만드세요.",
                "在原模型旁边创建一个名为“… (Optimized)”的模型。可以像普通模型一样查看、测试和上传。\n\n适合：想在上传前亲自检查一切的人。\n\n说明：原模型保持不变。修改原模型后，请重新创建克隆体。");
            Add("mode.ApplyOnUpload", "Apply on Upload");
            Add("mode.ApplyOnUpload.sub", "Optimizes automatically during every upload", "アップロードのたびに自動で最適化", "Optimized ให้อัตโนมัติทุกครั้งที่อัปโหลด", "업로드할 때마다 자동으로 최적화", "每次上传时自动优化");
            Add("tip.mode.ApplyOnUpload",
                "Adds the component \"Poko Optimized Tool\" to the avatar. For every upload VRChat makes a temporary copy, and only this copy is optimized.\n\nGood for: avatars you still change often, because there is nothing to create again.\n\nGood to know: the avatar in the scene stays as it is. Press Preview to see the result beforehand.",
                "アバターに「Poko Optimized Tool」コンポーネントを追加します。アップロードのたびに VRChat が作る一時的なコピーだけを最適化します。\n\nおすすめ：よく改変するアバター。毎回作り直す必要がありません。\n\n補足：シーンのアバターは変わりません。Preview を押すと、事前に結果を確認できます。",
                "ใส่ Component \"Poko Optimized Tool\" ให้อวตาร ทุกครั้งที่อัปโหลด VRChat จะทำสำเนาชั่วคราว แล้วเครื่องมือจะ Optimized เฉพาะสำเนานั้น\n\nเหมาะกับ: อวตารที่ยังแก้บ่อย เพราะไม่ต้องสร้างโคลนใหม่ทุกครั้ง\n\nควรรู้: อวตารในฉากไม่เปลี่ยน กด Preview เพื่อดูผลก่อนได้",
                "아바타에 \"Poko Optimized Tool\" Component를 추가합니다. 업로드할 때마다 VRChat이 만드는 임시 복사본만 최적화합니다.\n\n추천: 자주 수정하는 아바타. 매번 다시 만들 필요가 없습니다.\n\n참고: 씬의 아바타는 그대로입니다. Preview를 누르면 결과를 미리 볼 수 있습니다.",
                "给模型添加“Poko Optimized Tool”组件。每次上传时 VRChat 会创建临时副本，只有这个副本会被优化。\n\n适合：经常修改的模型，不需要每次重新创建。\n\n说明：场景中的模型保持不变。按 Preview 可以提前查看结果。");

            // ---------------------------------------------------------------- presets

            Add("ui.preset", "Preset", "プリセット", "Preset แนะนำ", "프리셋", "预设");
            Add("preset.Low", "Low"); Add("preset.Medium", "Medium"); Add("preset.High", "High"); Add("preset.Custom", "Custom");
            Add("preset.Low.sub", "Only cleans up", "整理だけ", "แค่เก็บกวาดของที่ไม่ใช้", "정리만 하기", "只做清理");
            Add("preset.Medium.sub", "Same look and movement", "見た目も揺れ方もそのまま", "หน้าตาและการแกว่ง เหมือนเดิม", "모습과 흔들림 그대로", "外观和摆动不变");
            Add("preset.High.sub", "Same look, fewest PhysBones", "見た目そのまま、PhysBone 最少", "หน้าตาเดิม PhysBone น้อยสุด", "모습 그대로, PhysBone 최소", "外观不变，PhysBone 最少");
            Add("tip.preset.Low",
                "Only removes what nobody can see or notice: equal slots, unused bones, PhysBones, objects, layers and textures. Meshes and materials stay separate.\n\nGood for: avatars with unusual shaders or gimmicks, or when something did not work with Medium.",
                "見た目にも動作にも関係しないものだけを取り除きます：同じスロット、未使用のボーン・PhysBone・オブジェクト・レイヤー・テクスチャ。メッシュとマテリアルはそのままです。\n\nおすすめ：特殊なシェーダーやギミックのあるアバター、または Medium で問題が出た場合。",
                "ลบเฉพาะของที่ไม่มีใครเห็นหรือรู้สึกได้ เช่น ช่องที่ซ้ำ Bone, PhysBone, Object, Layer และ Texture ที่ไม่ได้ใช้ ส่วน Mesh กับ Material แยกไว้เหมือนเดิม\n\nเหมาะกับ: อวตารที่ใช้ Shader หรือลูกเล่นแปลกๆ หรือเมื่อใช้ Medium แล้วมีปัญหา",
                "아무도 보거나 느낄 수 없는 것만 제거합니다: 같은 Slot, 쓰지 않는 Bone, PhysBone, 오브젝트, Layer, Texture. Mesh와 Material은 그대로 둡니다.\n\n추천: 특이한 Shader나 기믹이 있는 아바타, 또는 Medium에서 문제가 생겼을 때.",
                "只移除看不到也感觉不到的东西：相同的 Slot，以及未使用的 Bone、PhysBone、物体、Layer 和 Texture。Mesh 和 Material 保持分开。\n\n适合：使用特殊 Shader 或机关的模型，或者 Medium 出现问题时。");
            Add("tip.preset.Medium",
                "Everything from Low, and also merges meshes, materials, textures, PhysBones and toggle layers, and makes textures smaller where nobody can see it.\n\nGood for: almost every avatar. The look, the swinging and the menus are meant to stay the same, and changed pieces are compared before and after.",
                "Low の内容に加えて、メッシュ・マテリアル・テクスチャ・PhysBone・切り替え用レイヤーを統合し、見た目が変わらない範囲でテクスチャを小さくします。\n\nおすすめ：ほとんどのアバター。見た目・揺れ方・メニューを変えない設定で、変更した部分は前後で見比べます。",
                "ทำทุกอย่างของ Low และรวม Mesh, Material, Texture, PhysBone กับ Layer ของปุ่มเปิดปิดเพิ่ม พร้อมย่อ Texture เท่าที่มองไม่เห็นความต่าง\n\nเหมาะกับ: อวตารเกือบทุกตัว ตั้งไว้ให้หน้าตา การแกว่ง และเมนูเหมือนเดิม และเทียบภาพก่อนกับหลังของชิ้นที่เปลี่ยน",
                "Low의 내용에 더해 Mesh, Material, Texture, PhysBone, 토글 Layer를 합치고, 차이가 보이지 않는 만큼 Texture를 줄입니다.\n\n추천: 거의 모든 아바타. 겉모습, 흔들림, 메뉴가 그대로이도록 맞춘 설정이며, 바뀐 부분은 전후로 비교합니다.",
                "在 Low 的基础上，再合并 Mesh、Material、Texture、PhysBone 和开关 Layer，并在看不出差别的范围内缩小 Texture。\n\n适合：几乎所有模型。此设置力求外观、摆动和菜单不变，并会对比被修改部分的前后画面。");
            Add("tip.preset.High",
                "Everything from Medium, and also merges PhysBones that can be grabbed and accessories without bones. Textures stay as sharp as in Medium.\n\nGood for: avatars with many ribbons and skirts, or close to the limit of 256 PhysBones.\n\nKeep in mind: only one ribbon of a group can be grabbed at a time.",
                "Medium の内容に加えて、つかめる PhysBone とボーンのない小物も統合します。テクスチャの鮮明さは Medium と同じです。\n\nおすすめ：リボンやスカートの多いアバター、PhysBone が上限の 256 個に近いアバター。\n\n注意：同じグループのリボンは同時に1本しかつかめません。",
                "ทำทุกอย่างของ Medium และรวม PhysBone ที่จับเล่นได้ กับของประดับที่ไม่มี Bone เพิ่ม ส่วน Texture คมเท่ากับ Medium\n\nเหมาะกับ: อวตารที่มีริบบิ้นกับกระโปรงเยอะ หรือมี PhysBone ใกล้เต็ม 256\n\nข้อแลก: ริบบิ้นในกลุ่มเดียวกันจับได้ทีละเส้น",
                "Medium의 내용에 더해 잡을 수 있는 PhysBone과 Bone이 없는 액세서리를 합칩니다. Texture의 선명함은 Medium과 같습니다.\n\n추천: 리본과 스커트가 많은 아바타, PhysBone이 한도인 256개에 가까운 아바타.\n\n주의: 같은 그룹의 리본은 한 번에 하나만 잡을 수 있습니다.",
                "在 Medium 的基础上，再合并可以抓取的 PhysBone 和没有 Bone 的饰品。Texture 的清晰度与 Medium 相同。\n\n适合：缎带和裙子很多的模型，或者 PhysBone 接近 256 个上限的模型。\n\n注意：同一组缎带一次只能抓住一条。");
            Add("tip.preset.Custom",
                "You changed single settings below, so this is your own mix. Choose Low, Medium or High to go back to a preset.",
                "下の設定を個別に変更したため、オリジナルの組み合わせになっています。Low・Medium・High を選ぶとプリセットに戻ります。",
                "มีการปรับตัวเลือกด้านล่างเอง จึงเป็นชุดค่าของคุณ กด Low, Medium หรือ High เพื่อกลับไปใช้ Preset",
                "아래 설정을 직접 바꿔서 나만의 조합이 되었습니다. Low, Medium, High를 고르면 프리셋으로 돌아갑니다.",
                "你单独更改了下面的设置，所以现在是自定义组合。选择 Low、Medium 或 High 可恢复预设。");
            Add("tip.recommend", "The best choice for most avatars.", "ほとんどのアバターに最適な設定です。", "ตัวเลือกที่เหมาะกับอวตารส่วนใหญ่ที่สุด", "대부분의 아바타에 가장 좋은 선택입니다.", "最适合大多数模型的选择。");

            // ---------------------------------------------------------------- zones

            Add("ui.options", "What to optimize", "最適化する項目", "เลือกส่วนที่จะ Optimized", "최적화할 항목", "要优化的内容");
            Add("ui.on", "{0}/{1} ON");
            Add("ui.openAll", "Show all", "すべて開く", "เปิดทั้งหมด", "모두 펼치기", "全部展开");
            Add("ui.closeAll", "Hide all", "すべて閉じる", "พับทั้งหมด", "모두 접기", "全部收起");
            Add("tip.openAll", "Shows or hides the single settings of all zones.", "すべての項目の詳しい設定を開閉します。", "เปิดหรือพับรายการตัวเลือกย่อยของทุกหมวด", "모든 영역의 세부 설정을 펼치거나 접습니다.", "展开或收起所有分区的详细设置。");
            Add("zone.Mesh", "Mesh"); Add("zone.Material", "Material"); Add("zone.Texture", "Texture"); Add("zone.Bone", "Bone"); Add("zone.PhysBone", "PhysBone"); Add("zone.Animator", "Animator (FX)");
            Add("zone.Avatar", "Avatar");
            Add("zone.Mesh.sub", "Pieces of clothing, draw calls", "衣装のパーツ、ドローコール", "ชิ้นส่วนของชุด และ Draw Call", "의상 조각, Draw Call", "服装部件、Draw Call");
            Add("zone.Material.sub", "Material slots and shaders", "マテリアルスロットとシェーダー", "ช่องใส่ Material และ Shader", "Material Slot과 Shader", "Material Slot 和 Shader");
            Add("zone.Texture.sub", "VRAM and download size", "VRAM とダウンロード容量", "VRAM และขนาดดาวน์โหลด", "VRAM과 다운로드 용량", "VRAM 和下载大小");
            Add("zone.Bone.sub", "Bones and objects", "ボーンとオブジェクト", "Bone และ Object", "Bone과 오브젝트", "Bone 和物体");
            Add("zone.PhysBone.sub", "Swinging hair, skirts, ribbons", "揺れる髪・スカート・リボン", "ผม กระโปรง และริบบิ้นที่แกว่ง", "흔들리는 머리카락, 스커트, 리본", "会摆动的头发、裙子和缎带");
            Add("zone.Animator.sub", "Menus and toggles, on upload", "メニューと切り替え、アップロード時", "เมนูและปุ่มเปิดปิด ทำตอนอัปโหลด", "메뉴와 토글, 업로드할 때", "菜单和开关，上传时处理");
            Add("zone.Avatar.sub", "Things nothing uses", "使われていないもの", "ของที่ไม่มีอะไรใช้", "아무것도 쓰지 않는 것", "没有被使用的东西");

            // ---------------------------------------------------------------- materials

            Add("ui.materials", "Materials on this avatar", "このアバターのマテリアル", "Material บนอวตารตัวนี้", "이 아바타의 Material", "此模型上的 Material");
            Add("tip.materials",
                "All materials of the avatar, sorted by shader. Click a picture to find the material in the project.\n\nThe number shows how many slots use the material. Many slots with the same material are a good sign: they can be merged.",
                "アバターのすべてのマテリアルをシェーダー別に表示します。画像をクリックすると、プロジェクト内のマテリアルが表示されます。\n\n数字はそのマテリアルを使うスロットの数です。同じマテリアルのスロットが多いほど、統合できる可能性があります。",
                "Material ทั้งหมดของอวตาร แยกตาม Shader คลิกที่รูปเพื่อไปยังไฟล์ Material ในโปรเจกต์\n\nตัวเลขคือจำนวนช่องที่ใช้ Material นั้น ถ้าใช้ซ้ำหลายช่องถือว่าดี เพราะรวมกันได้",
                "아바타의 모든 Material을 Shader별로 보여 줍니다. 그림을 클릭하면 프로젝트에서 Material을 찾습니다.\n\n숫자는 그 Material을 쓰는 Slot의 수입니다. 같은 Material을 쓰는 Slot이 많으면 합칠 수 있다는 좋은 신호입니다.",
                "按 Shader 分类显示模型的所有 Material。点击图片可在项目中找到该 Material。\n\n数字表示使用它的 Slot 数量。同一个 Material 用在多个 Slot 上是好事，因为可以合并。");
            Add("ui.materialCount", "{0} materials, {1} slots", "マテリアル {0}、スロット {1}", "{0} Material, {1} ช่อง", "Material {0}개, Slot {1}개", "{0} 个 Material，{1} 个 Slot");
            Add("ui.family.packs", "Textures can be packed", "アトラス化できます", "รวม Texture ได้", "Texture 묶기 가능", "可以合并 Texture");
            Add("ui.family.same", "Only equal ones are merged", "同じものだけ統合", "รวมเฉพาะอันที่เหมือนกัน", "같은 것만 합침", "只合并相同的");
            Add("ui.family.locked", "Locked", "ロック済み", "ถูก Lock", "잠김", "已锁定");
            Add("tip.family.packs", "This tool knows the shader. The textures of several materials can be put on one Atlas, and the materials become one.", "このツールが対応しているシェーダーです。複数のマテリアルのテクスチャを1枚のアトラスにまとめ、マテリアルを1つにできます。", "เครื่องมือรู้จัก Shader นี้ จึงรวม Texture ของหลาย Material เป็น Atlas แผ่นเดียว แล้วรวม Material เหลืออันเดียวได้", "이 도구가 지원하는 Shader입니다. 여러 Material의 Texture를 하나의 Atlas에 모으고 Material도 하나로 만들 수 있습니다.", "本工具支持此 Shader。可以把多个 Material 的 Texture 放进一张 Atlas，并合并为一个 Material。");
            Add("tip.family.same", "This tool does not know the shader, so its textures are left alone. Materials that are exactly equal are still merged.", "このツールが対応していないシェーダーのため、テクスチャには触れません。まったく同じマテリアルは統合します。", "เครื่องมือยังไม่รู้จัก Shader นี้ จึงไม่แตะ Texture แต่ Material ที่เหมือนกันทุกอย่างยังรวมให้", "이 도구가 모르는 Shader라서 Texture는 건드리지 않습니다. 완전히 같은 Material은 합칩니다.", "本工具不认识此 Shader，因此不处理它的 Texture。完全相同的 Material 仍会合并。");
            Add("tip.family.locked", "These Poiyomi materials are locked, so nothing on them can be changed. Unlock them in the material settings to pack their textures.", "ロックされた Poiyomi マテリアルは変更できません。テクスチャをアトラス化するには、マテリアルの設定でロックを解除してください。", "Material ของ Poiyomi พวกนี้ถูก Lock ไว้ จึงแก้อะไรไม่ได้ ถ้าอยากรวม Texture ให้กด Unlock ที่ตัว Material ก่อน", "잠긴 Poiyomi Material은 바꿀 수 없습니다. Texture를 묶으려면 Material 설정에서 잠금을 해제하세요.", "这些 Poiyomi Material 已锁定，无法修改。如需合并 Texture，请先在 Material 设置中解锁。");
            Add("ui.more", "+{0} more", "他 {0} 件", "อีก {0}", "{0}개 더", "还有 {0} 个");
            Add("ui.rescan", "Scan again", "再スキャン", "สแกนใหม่", "다시 검사", "重新扫描");
            Add("tip.rescan", "Counts the meshes, materials and textures of the avatar again, for example after changing an outfit.", "衣装を変更したあとなどに、メッシュ・マテリアル・テクスチャを数え直します。", "นับ Mesh, Material และ Texture ของอวตารใหม่ เช่น หลังเปลี่ยนชุด", "의상을 바꾼 뒤처럼, 아바타의 Mesh, Material, Texture를 다시 셉니다.", "重新统计模型的 Mesh、Material 和 Texture，例如更换服装之后。");

            // ---------------------------------------------------------------- excluded

            Add("ui.excluded", "Excluded objects and textures", "除外するオブジェクトとテクスチャ", "Object และ Texture ที่ยกเว้น", "제외할 오브젝트와 Texture", "排除的物体和 Texture");
            Add("tip.excluded",
                "Objects in this list stay exactly as they are, together with everything inside them. Their meshes, materials, textures, bones and PhysBones are not touched.\n\nUseful when a piece of clothing or a gimmick does not work after optimizing.",
                "このリストのオブジェクトは、中にあるものすべてを含めて一切変更しません。メッシュ・マテリアル・テクスチャ・ボーン・PhysBone にも触れません。\n\n最適化後に衣装やギミックがうまく動かないときに使ってください。",
                "Object ในรายการนี้ รวมถึงทุกอย่างที่อยู่ข้างใน จะคงไว้เหมือนเดิมทั้งหมด ไม่แตะ Mesh, Material, Texture, Bone และ PhysBone\n\nใช้เมื่อชุดหรือลูกเล่นชิ้นไหนมีปัญหาหลัง Optimized",
                "이 목록의 오브젝트는 안에 있는 모든 것과 함께 그대로 유지됩니다. Mesh, Material, Texture, Bone, PhysBone을 건드리지 않습니다.\n\n최적화한 뒤 의상이나 기믹이 제대로 작동하지 않을 때 쓰세요.",
                "列表中的物体及其内部的一切都保持原样，不会改动其中的 Mesh、Material、Texture、Bone 和 PhysBone。\n\n如果某件服装或机关在优化后出现问题，可以放到这里。");
            Add("ui.drop", "Drag objects of the avatar here", "アバターのオブジェクトをここにドラッグ", "ลาก Object ของอวตารมาวางที่นี่", "아바타의 오브젝트를 여기에 끌어다 놓기", "把模型上的物体拖到这里");
            Add("ui.search", "Search by name", "名前で検索", "ค้นหาจากชื่อ", "이름으로 찾기", "按名称搜索");
            Add("ui.search.nothing", "Nothing with this name on the avatar", "この名前のものはアバターにありません", "ไม่พบชื่อนี้ในอวตาร", "아바타에 이 이름이 없습니다", "模型上没有这个名称的内容");
            Add("ui.search.count", "Found: {0}", "{0} 件", "พบ {0} รายการ", "{0}개 찾음", "找到 {0} 个");
            Add("tip.search", "Searches by name for what is on this avatar.\n\nPress + in a row to add it to the list.", "このアバターにあるものを名前で検索します。\n\n行の + を押すとリストに追加します。", "ค้นหาจากชื่อ เฉพาะของที่อยู่บนอวตารตัวนี้\n\nกด + ในแถวที่ต้องการเพื่อเพิ่มเข้ารายการ", "이 아바타에 있는 것을 이름으로 찾습니다.\n\n줄의 +를 누르면 목록에 추가됩니다.", "按名称搜索此模型上的内容。\n\n按某一行的 + 即可加入列表。");
            Add("tip.addSelected", "Adds what is selected in the Hierarchy or Project window, also several at once.\n\nWhen nothing suitable is selected, the search opens instead.", "Hierarchy または Project ウィンドウで選択しているものを追加します。複数でもまとめて追加できます。\n\n追加できるものが選択されていないときは、検索を開きます。", "เพิ่มสิ่งที่เลือกอยู่ใน Hierarchy หรือ Project เลือกไว้หลายชิ้นก็เพิ่มพร้อมกันได้\n\nถ้ายังไม่ได้เลือกของที่เพิ่มได้ จะเปิดช่องค้นหาให้แทน", "Hierarchy나 Project 창에서 선택한 것을 추가합니다. 여러 개도 한 번에 추가됩니다.\n\n추가할 수 있는 것이 선택되어 있지 않으면 검색을 엽니다.", "添加在 Hierarchy 或 Project 窗口中选中的内容，可以一次添加多个。\n\n如果没有选中合适的内容，则打开搜索。");
            Add("tip.search.add", "Adds this to the list.", "リストに追加します。", "เพิ่มเข้ารายการ", "목록에 추가합니다.", "加入列表。");
            Add("ui.keptTextures", "Textures to leave as they are", "そのまま残すテクスチャ", "Texture ที่ให้คงเดิม", "그대로 둘 Texture", "保持原样的 Texture");
            Add("tip.keptTextures",
                "These textures keep their size, their format and their place, also when the clothes around them are optimized.\n\nUseful when a picture matters more to you than its memory. The other textures of the same material stay on their own too, because they share one layout.",
                "このリストのテクスチャは、周りの衣装を最適化してもサイズ・形式・配置を変えません。\n\n容量よりも画質を優先したい画像に使ってください。同じマテリアルのテクスチャは配置を共有しているため、一緒にアトラス化の対象から外れます。",
                "Texture ในรายการนี้จะคงขนาด Format และตำแหน่งไว้เหมือนเดิม แม้ชุดรอบๆ จะถูก Optimized\n\nใช้กับภาพที่อยากให้คมเท่าเดิมทุกอย่าง ส่วน Texture อื่นใน Material เดียวกันจะไม่ถูกรวมเป็น Atlas ด้วย เพราะใช้ตำแหน่งร่วมกัน",
                "이 목록의 Texture는 주변 의상을 최적화해도 크기, 포맷, 위치가 그대로 유지됩니다.\n\n용량보다 화질이 중요한 그림에 쓰세요. 같은 Material의 다른 Texture도 배치를 함께 쓰기 때문에 Atlas로 묶이지 않습니다.",
                "列表中的 Texture 会保持原来的尺寸、格式和位置，即使周围的服装被优化也不变。\n\n适合画质比容量更重要的图片。同一 Material 的其他 Texture 共用相同的布局，因此也不会并入 Atlas。");
            Add("ui.dropTexture", "Drag textures here", "テクスチャをここにドラッグ", "ลาก Texture มาวางที่นี่", "Texture를 여기에 끌어다 놓기", "把 Texture 拖到这里");
            Add("tip.removeKept", "Takes this texture off the list, so it can become smaller again.", "このテクスチャをリストから外し、再び縮小の対象にします。", "เอา Texture นี้ออกจากรายการ แล้วจะถูกย่อตามปกติ", "이 Texture를 목록에서 빼서 다시 줄일 수 있게 합니다.", "把此 Texture 移出列表，重新允许缩小。");
            Add("ui.notOnAvatar", "Not part of this avatar", "このアバターのものではありません", "ไม่ได้อยู่ในอวตารตัวนี้", "이 아바타에 속하지 않음", "不属于此模型");
            Add("tip.removeExcluded", "Takes this object off the list, so it is optimized again.", "このオブジェクトをリストから外し、再び最適化の対象にします。", "เอา Object นี้ออกจากรายการ แล้วจะถูก Optimized ตามปกติ", "이 오브젝트를 목록에서 빼서 다시 최적화합니다.", "把此物体移出列表，重新参与优化。");

            // ---------------------------------------------------------------- safety

            Add("ui.safety", "Safety and compatibility", "安全性と互換性", "ความปลอดภัยและการเข้ากันได้", "안전과 호환성", "安全与兼容");
            Add("tip.safety", "Settings that protect the look and the compatibility of the avatar.", "見た目と互換性を守るための設定です。", "ตัวเลือกที่ช่วยรักษาหน้าตาและความเข้ากันได้ของอวตาร", "겉모습과 호환성을 지키기 위한 설정입니다.", "用于保护模型外观和兼容性的设置。");

            // ---------------------------------------------------------------- actions

            Add("ui.create", "Create Clone Avatar");
            Add("ui.preview", "Preview");
            Add("ui.again", "Create again", "作り直す", "สร้างใหม่", "다시 만들기", "重新创建");
            Add("ui.previewAgain", "Preview again", "もう一度 Preview", "Preview ใหม่", "Preview 다시 하기", "重新 Preview");
            Add("tip.create",
                "Makes the optimized avatar \"{0}\" next to the original and shows what became lighter.\n\nThe original is not changed. The new files are stored in Poko Optimized Tool/Generated, and Revert removes everything again.",
                "元のアバターの隣に最適化済みアバター「{0}」を作成し、どれだけ軽くなったかを表示します。\n\n元のアバターは変更しません。新しいファイルは Poko Optimized Tool/Generated に保存され、Revert ですべて取り消せます。",
                "สร้างอวตาร \"{0}\" ที่ Optimized แล้วไว้ข้างตัวต้นฉบับ และแสดงว่าเบาลงเท่าไหร่\n\nตัวต้นฉบับไม่เปลี่ยน ไฟล์ใหม่เก็บไว้ที่ Poko Optimized Tool/Generated และกด Revert เพื่อลบทั้งหมดได้",
                "원본 옆에 최적화된 아바타 \"{0}\"를 만들고 얼마나 가벼워졌는지 보여 줍니다.\n\n원본은 바뀌지 않습니다. 새 파일은 Poko Optimized Tool/Generated에 저장되며, Revert로 모두 되돌릴 수 있습니다.",
                "在原模型旁边创建优化后的模型“{0}”，并显示减轻了多少。\n\n原模型不会改变。新文件保存在 Poko Optimized Tool/Generated 中，按 Revert 可以全部移除。");
            Add("tip.preview",
                "Shows beforehand what the upload will do: makes the clone \"{0}\" next to the original and lists everything that was optimized.\n\nThe original is not changed. You do not have to upload the clone, because Apply on Upload does the same by itself. Revert removes the clone again.",
                "アップロード時に何が行われるかを事前に確認できます。元のアバターの隣にクローン「{0}」を作成し、最適化した内容をすべて表示します。\n\n元のアバターは変更しません。Apply on Upload が自動で同じことを行うため、クローンをアップロードする必要はありません。クローンは Revert で削除できます。",
                "ดูล่วงหน้าว่าตอนอัปโหลดจะทำอะไรบ้าง โดยสร้างโคลน \"{0}\" ไว้ข้างตัวต้นฉบับ แล้วแสดงรายการที่ Optimized ทั้งหมด\n\nตัวต้นฉบับไม่เปลี่ยน และไม่ต้องอัปโหลดโคลน เพราะ Apply on Upload จะทำให้เอง กด Revert เพื่อลบโคลนได้",
                "업로드할 때 무엇이 이루어지는지 미리 보여 줍니다. 원본 옆에 클론 \"{0}\"를 만들고 최적화한 내용을 모두 나열합니다.\n\n원본은 바뀌지 않습니다. Apply on Upload가 같은 일을 자동으로 하므로 클론을 업로드할 필요는 없습니다. Revert로 클론을 지울 수 있습니다.",
                "提前查看上传时会做什么：在原模型旁边创建克隆体“{0}”，并列出所有优化内容。\n\n原模型不会改变。Apply on Upload 会自动完成同样的工作，因此不需要上传克隆体。按 Revert 可以移除克隆体。");
            Add("ui.revert", "Revert");
            Add("tip.revert",
                "Removes the optimized clone and the files that were made for it, and shows the original again. You can also turn Apply on Upload off here.\n\nThe original avatar was never changed, so everything is as it was before.",
                "最適化済みクローンと、そのために作成したファイルを削除し、元のアバターを表示します。Apply on Upload もここでオフにできます。\n\n元のアバターは一度も変更していないため、すべて元どおりになります。",
                "ลบโคลนที่ Optimized แล้วและไฟล์ที่สร้างไว้ แล้วแสดงตัวต้นฉบับอีกครั้ง และเลือกปิด Apply on Upload ได้ด้วย\n\nตัวต้นฉบับไม่เคยถูกแก้ ทุกอย่างจึงกลับเป็นเหมือนเดิม",
                "최적화된 클론과 그 파일을 지우고 원본을 다시 표시합니다. 여기서 Apply on Upload도 끌 수 있습니다.\n\n원본 아바타는 한 번도 바뀌지 않았으므로 모든 것이 원래대로 돌아갑니다.",
                "移除优化后的克隆体及为它生成的文件，并重新显示原模型。也可以在这里关闭 Apply on Upload。\n\n原模型从未被修改，因此一切都会恢复原样。");
            Add("tip.revertNothing", "There is nothing to revert: no clone and no component.", "元に戻すものはありません（クローンもコンポーネントもありません）。", "ยังไม่มีอะไรให้ Revert เพราะไม่มีโคลนและไม่มี Component", "되돌릴 것이 없습니다. 클론도 Component도 없습니다.", "没有可以还原的内容：没有克隆体，也没有组件。");
            Add("ui.debug", "Debug");
            Add("tip.debug",
                "Shows everything the tool did as plain text: settings, installed tools, numbers, reasons and times.\n\nPress Copy and send the text along when you ask for help.",
                "設定、インストール済みツール、数値、理由、処理時間など、ツールが行ったことをすべてテキストで表示します。\n\n質問するときは、Copy を押してこのテキストを一緒に送ってください。",
                "แสดงทุกอย่างที่เครื่องมือทำเป็นข้อความ ทั้งการตั้งค่า เครื่องมือที่ติดตั้ง ตัวเลข เหตุผล และเวลา\n\nถ้าจะถามปัญหา กด Copy แล้วส่งข้อความนี้ไปด้วย",
                "설정, 설치된 도구, 수치, 이유, 시간 등 이 도구가 한 모든 일을 텍스트로 보여 줍니다.\n\n도움을 요청할 때 Copy를 눌러 이 텍스트를 함께 보내 주세요.",
                "以纯文本显示工具所做的一切：设置、已安装的工具、数值、原因和用时。\n\n求助时请按 Copy，把文本一起发出去。");
            Add("ui.copy", "Copy");
            Add("tip.copy", "Copies the whole text to the clipboard.", "テキスト全体をクリップボードにコピーします。", "คัดลอกข้อความทั้งหมด", "전체 텍스트를 클립보드에 복사합니다.", "把全部文本复制到剪贴板。");
            Add("ui.cancel", "Cancel", "キャンセル", "ยกเลิก", "취소", "取消");
            Add("ui.ok", "OK");

            // ---------------------------------------------------------------- questions

            Add("ui.askReplace", "There is already an optimized clone: \"{0}\".\n\nReplace it with a new one?", "最適化済みクローン「{0}」がすでにあります。\n\n新しいものに置き換えますか？", "มีโคลนที่ Optimized แล้วอยู่: \"{0}\"\n\nต้องการแทนที่ด้วยตัวใหม่ไหม", "이미 최적화된 클론이 있습니다: \"{0}\"\n\n새것으로 바꿀까요?", "已经有优化后的克隆体：“{0}”。\n\n要用新的替换吗？");
            Add("ui.replace", "Replace", "置き換える", "แทนที่", "바꾸기", "替换");
            Add("ui.keepBoth", "Keep both", "両方残す", "เก็บไว้ทั้งคู่", "둘 다 유지", "两个都保留");
            Add("ui.askRevert", "Remove this optimized clone and the files made for it?\n\n{0}\n\nThe original avatar stays as it is.", "この最適化済みクローンと、そのために作成したファイルを削除しますか？\n\n{0}\n\n元のアバターはそのまま残ります。", "ลบโคลนที่ Optimized แล้วตัวนี้ และไฟล์ที่สร้างไว้ไหม\n\n{0}\n\nตัวต้นฉบับยังอยู่เหมือนเดิม", "이 최적화된 클론과 그 파일을 지울까요?\n\n{0}\n\n원본 아바타는 그대로 남습니다.", "要移除这个优化后的克隆体及为它生成的文件吗？\n\n{0}\n\n原模型保持不变。");
            Add("ui.askRevertAll", "Also remove the component \"Poko Optimized Tool\"? Then nothing is optimized during the upload any more.", "「Poko Optimized Tool」コンポーネントも外しますか？外すと、アップロード時の最適化も行われなくなります。", "เอา Component \"Poko Optimized Tool\" ออกด้วยไหม ถ้าเอาออก จะไม่มีการ Optimized ตอนอัปโหลดอีก", "\"Poko Optimized Tool\" Component도 제거할까요? 제거하면 업로드할 때 더 이상 최적화하지 않습니다.", "要同时移除“Poko Optimized Tool”组件吗？移除后，上传时不再进行优化。");
            Add("ui.revertClone", "Remove the clone", "クローンを削除", "ลบโคลน", "클론 지우기", "移除克隆体");
            Add("ui.revertAll", "Remove both", "両方とも外す", "เอาออกทั้งคู่", "둘 다 제거", "全部移除");
            Add("ui.revertComponent", "Remove the component", "コンポーネントを外す", "เอา Component ออก", "Component 제거", "移除组件");
            Add("ui.failed", "The clone could not be made and was removed again. The original was not changed.\n\n{0}\n\nPress Debug for details.", "クローンを作成できなかったため、取り消しました。元のアバターは変更されていません。\n\n{0}\n\n詳しくは Debug を押してください。", "สร้างโคลนไม่สำเร็จ และลบออกให้แล้ว ตัวต้นฉบับไม่เปลี่ยน\n\n{0}\n\nกด Debug เพื่อดูรายละเอียด", "클론을 만들지 못해 다시 지웠습니다. 원본은 바뀌지 않았습니다.\n\n{0}\n\n자세한 내용은 Debug를 누르세요.", "克隆体创建失败，已经移除。原模型没有改变。\n\n{0}\n\n按 Debug 查看详情。");
            Add("ui.tooManyPb", "{0} PhysBones and {1} PhysBone Colliders are left, but VRChat allows {2} of each. Remove an outfit, or choose the High preset.", "PhysBone が {0} 個、PhysBone Collider が {1} 個残っています。VRChat の上限はそれぞれ {2} 個です。衣装を減らすか、High プリセットを選んでください。", "ยังเหลือ PhysBones {0} ตัว และ PhysBone Collider {1} ตัว แต่ VRChat ให้ได้อย่างละ {2} ตัว ลองเอาชุดออก หรือเลือก Preset High", "PhysBone {0}개와 PhysBone Collider {1}개가 남았습니다. VRChat의 한도는 각각 {2}개입니다. 의상을 줄이거나 High 프리셋을 고르세요.", "还剩 {0} 个 PhysBone 和 {1} 个 PhysBone Collider，而 VRChat 各自最多允许 {2} 个。请减少服装，或选择 High 预设。");
            Add("ui.sdkCount", "VRCSDK will count {1} PhysBones instead of {0} (limit {2}).", "VRCSDK は PhysBone を {0} 個ではなく {1} 個と数えます（上限 {2}）。", "VRCSDK จะนับ PhysBones เป็น {1} ตัว แทน {0} ตัว (สูงสุด {2})", "VRCSDK는 PhysBone을 {0}개가 아니라 {1}개로 셉니다(한도 {2}).", "VRCSDK 会按 {1} 个 PhysBone 计算，而不是 {0} 个（上限 {2}）。");
            Add("ui.pbOver", "This avatar has {0} PhysBones and {1} PhysBone Colliders. VRCSDK only builds up to {2} of each. Use Apply on Upload, or upload the optimized clone.", "このアバターには PhysBone が {0} 個、PhysBone Collider が {1} 個あります。VRCSDK でビルドできるのはそれぞれ {2} 個までです。Apply on Upload を使うか、最適化済みクローンをアップロードしてください。", "อวตารนี้มี PhysBones {0} ตัว และ PhysBone Collider {1} ตัว แต่ VRCSDK จะ Build ให้ไม่เกินอย่างละ {2} ตัว ให้ใช้ Apply on Upload หรืออัปโหลดโคลนที่ Optimized แล้ว", "이 아바타에는 PhysBone {0}개와 PhysBone Collider {1}개가 있습니다. VRCSDK는 각각 {2}개까지만 빌드합니다. Apply on Upload를 쓰거나 최적화된 클론을 업로드하세요.", "此模型有 {0} 个 PhysBone 和 {1} 个 PhysBone Collider，而 VRCSDK 各自最多只能构建 {2} 个。请使用 Apply on Upload，或上传优化后的克隆体。");
            Add("ui.issues", "Objects that can stop the upload: {0}\nClick one to select it, or hover to see what to do.", "アップロードが止まる可能性のあるオブジェクト：{0}\nクリックで選択、カーソルを重ねると対処方法を表示します。", "object ที่อาจทำให้อัปโหลดไม่ผ่าน: {0}\nกดเพื่อไปที่ object นั้น หรือชี้ค้างไว้เพื่อดูวิธีแก้", "업로드를 멈출 수 있는 오브젝트: {0}\n클릭하면 선택하고, 마우스를 올리면 해결 방법이 보입니다.", "可能导致上传停止的对象：{0}\n点击可选中，悬停可查看处理方法。");
            Add("ui.issues.ask", "These objects can stop the upload:\n\n{0}\n\nRepair them on the original avatar first. A clone gets the same problems.", "次のオブジェクトが原因でアップロードが止まる可能性があります：\n\n{0}\n\n先に元のアバターで直してください。クローンにも同じ問題が引き継がれます。", "object เหล่านี้อาจทำให้อัปโหลดไม่ผ่าน:\n\n{0}\n\nให้แก้ในอวตารต้นฉบับก่อน เพราะโคลนจะมีปัญหาแบบเดียวกัน", "다음 오브젝트가 업로드를 멈출 수 있습니다:\n\n{0}\n\n먼저 원본 아바타에서 고치세요. 클론에도 같은 문제가 남습니다.", "以下对象可能导致上传停止：\n\n{0}\n\n请先在原模型上修复，克隆体会带有同样的问题。");
            Add("ui.issues.show", "Show objects", "オブジェクトを表示", "ไปที่ object", "오브젝트 보기", "显示对象");
            Add("ui.issues.anyway", "Create anyway", "このまま作成", "สร้างต่อเลย", "그래도 만들기", "仍然创建");
            Add("issue.gap", "VRCFury: no file in {0}", "VRCFury：{0} にファイルがありません", "VRCFury: ไม่มีไฟล์ในช่อง {0}", "VRCFury: {0}에 파일이 없음", "VRCFury：{0} 缺少文件");
            Add("tip.issue.gap", "VRCFury stops the upload, because this Full Controller has an empty field or a missing file: {0}\n\nFill it in again on the original avatar, best with the tool that made it, or remove the object if you do not need it.", "この Full Controller に空の欄または見つからないファイルがあるため、VRCFury がアップロードを中止します：{0}\n\n元のアバターで、できれば作成したツールを使って設定し直すか、不要ならオブジェクトを削除してください。", "VRCFury จะหยุดการอัปโหลด เพราะ Full Controller นี้มีช่องว่างหรือไฟล์หาย: {0}\n\nให้ใส่ใหม่ในอวตารต้นฉบับ ทางที่ดีคือใช้เครื่องมือตัวเดิมที่สร้างมัน หรือลบ object นี้ถ้าไม่ได้ใช้", "이 Full Controller에 빈 칸이 있거나 파일이 없어서 VRCFury가 업로드를 멈춥니다: {0}\n\n원본 아바타에서 가능하면 이를 만든 도구로 다시 채우거나, 필요 없으면 오브젝트를 지우세요.", "此 Full Controller 有空栏位或缺少文件，VRCFury 会停止上传：{0}\n\n请在原模型上重新填好，最好使用当初创建它的工具；如果不需要，也可以删除该对象。");
            Add("issue.shapes", "Remove Blendshape Optimizer (VRCFury {0})", "Blendshape Optimizer を外す (VRCFury {0})", "เอา Blendshape Optimizer ออก (VRCFury {0})", "Blendshape Optimizer 제거 (VRCFury {0})", "移除 Blendshape Optimizer (VRCFury {0})");
            Add("tip.issue.shapes", "Remove the VRCFury Blendshape Optimizer from this avatar. VRCFury {0} is newer than 1.1499, and its optimizer can also delete shapes that face tracking needs, such as vrc.v_sil. Tools like FermataFT then stop the upload.\n\nThis tool removes unused shapes too, so you do not need both.", "このアバターから VRCFury の Blendshape Optimizer を外してください。VRCFury {0} は 1.1499 より新しく、vrc.v_sil などフェイストラッキングに必要なシェイプまで削除することがあります。その場合、FermataFT などのツールがアップロードを中止します。\n\n未使用のシェイプはこのツールも削除するので、両方を使う必要はありません。", "ให้เอา Blendshape Optimizer ของ VRCFury ออกจากอวตารนี้ เพราะ VRCFury {0} ใหม่กว่า 1.1499 และอาจลบ shape ที่ Face Tracking ต้องใช้ เช่น vrc.v_sil ทำให้เครื่องมืออย่าง FermataFT หยุดการอัปโหลด\n\nTool นี้ลบ shape ที่ไม่ใช้ให้อยู่แล้ว จึงไม่ต้องใช้ทั้งสองตัว", "이 아바타에서 VRCFury의 Blendshape Optimizer를 제거하세요. VRCFury {0}은(는) 1.1499보다 새 버전이라 vrc.v_sil처럼 페이스 트래킹에 필요한 셰이프까지 지울 수 있습니다. 그러면 FermataFT 같은 도구가 업로드를 멈춥니다.\n\n쓰지 않는 셰이프는 이 도구도 지우므로 둘 다 쓸 필요는 없습니다.", "请从此模型移除 VRCFury 的 Blendshape Optimizer。VRCFury {0} 比 1.1499 新，它可能会删除面部追踪需要的形态键，例如 vrc.v_sil，导致 FermataFT 等工具停止上传。\n\n本工具也会移除未使用的形态键，因此不需要同时使用两者。");
            Add("ui.others", "Other optimizers are on this avatar, so the numbers shown here are not the final ones.\nThe parts left to them stay with them until you remove them.", "このアバターには他の最適化ツールが付いているため、ここに表示される数値は最終的な値ではありません。\n任せた部分は、そのツールを外すまで任せたままになります。", "อวตารนี้มีเครื่องมือ Optimize ตัวอื่นอยู่ ตัวเลขที่แสดงจึงยังไม่ใช่ค่าที่ถูกต้องทั้งหมด\nส่วนที่เว้นไว้ให้ จะเป็นหน้าที่ของตัวนั้นจนกว่าจะเอาออก", "이 아바타에 다른 최적화 도구가 있어 여기 표시되는 수치는 최종 값이 아닙니다.\n맡긴 부분은 그 도구를 제거할 때까지 그 도구가 처리합니다.", "此模型上还有其他优化工具，因此这里显示的数值不是最终数值。\n留给它们的部分会一直由它们处理，直到您将其移除。");
            Add("ui.others.result", "Without the work of {0}. The numbers after an upload can be different.", "{0} の効果は含まれていません。アップロード後の数値は異なることがあります。", "ยังไม่รวมผลของ {0} ค่าหลังอัปโหลดจริงอาจต่างจากนี้", "{0}의 효과는 포함되지 않았습니다. 업로드 후의 수치는 다를 수 있습니다.", "不包含 {0} 的效果。上传后的数值可能不同。");
            Add("other.d4rk", "Left to it: FX layers, hidden PhysBones, the last mesh step", "任せる部分：FX レイヤー、非表示の PhysBone、最後のメッシュ処理", "ปล่อยให้ตัวนี้ทำ: FX Layer, PhysBone ที่ซ่อนอยู่, ขั้นรวม Mesh สุดท้าย", "맡기는 부분: FX Layer, 숨은 PhysBone, 마지막 Mesh 단계", "交给它处理：FX Layer、隐藏的 PhysBone、最后的网格步骤");
            Add("other.aao", "Left to it: FX layers, the last mesh step", "任せる部分：FX レイヤー、最後のメッシュ処理", "ปล่อยให้ตัวนี้ทำ: FX Layer, ขั้นรวม Mesh สุดท้าย", "맡기는 부분: FX Layer, 마지막 Mesh 단계", "交给它处理：FX Layer、最后的网格步骤");
            Add("other.lac", "Left to it: textures that are not optimized yet", "任せる部分：まだ最適化されていないテクスチャ", "ปล่อยให้ตัวนี้ทำ: Texture ที่ยังไม่ได้ Optimized", "맡기는 부분: 아직 최적화되지 않은 Texture", "交给它处理：尚未优化的 Texture");
            Add("tip.other.d4rk", "As long as this component is on the avatar, these steps of the upload are left to it:\n• joining and removing FX layers\n• stopping PhysBones that are hidden\n• joining meshes and shapes once more when all outfits are in place\n\nd4rkAvatarOptimizer only works in a real upload, so its effect is missing here and in the Benchmark. Without the component these steps are done here again.", "このコンポーネントがアバターにある間、アップロード時の次の処理は任せたままになります：\n• FX レイヤーの統合と削除\n• 非表示の PhysBone の停止\n• すべての衣装がそろった後の、メッシュとシェイプの再統合\n\nd4rkAvatarOptimizer は実際のアップロードでしか動かないため、その効果はここにも Benchmark にも含まれません。コンポーネントを外すと、これらの処理は再びこちらで行われます。", "ตราบใดที่มี Component นี้อยู่ ขั้นตอนเหล่านี้ตอนอัปโหลดจะถูกเว้นไว้ให้ตัวนี้ทำ:\n• รวมและลบ FX Layer\n• หยุด PhysBone ที่ซ่อนอยู่\n• รวม Mesh และ Shape อีกรอบหลังใส่ชุดครบแล้ว\n\nd4rkAvatarOptimizer ทำงานตอนอัปโหลดจริงเท่านั้น ผลของมันจึงไม่อยู่ในตัวเลขตรงนี้และใน Benchmark ถ้าลบ Component ออก ขั้นตอนเหล่านี้จะกลับมาทำที่นี่ตามเดิม", "이 Component가 아바타에 있는 동안 업로드할 때의 다음 단계는 이 도구에 맡깁니다:\n• FX Layer 합치기와 제거\n• 숨은 PhysBone 멈추기\n• 모든 의상이 준비된 뒤 Mesh와 셰이프를 다시 합치기\n\nd4rkAvatarOptimizer는 실제 업로드에서만 작동하므로 그 효과는 여기와 Benchmark에 포함되지 않습니다. Component를 제거하면 이 단계는 다시 여기에서 처리됩니다.", "只要此组件在模型上，上传时的这些步骤就会留给它：\n• 合并和移除 FX Layer\n• 停止隐藏的 PhysBone\n• 所有服装就位后再次合并网格和形态键\n\nd4rkAvatarOptimizer 只在真正上传时工作，因此这里和 Benchmark 中都没有它的效果。移除该组件后，这些步骤会重新在这里执行。");
            Add("tip.other.aao", "As long as this component is on the avatar, these steps of the upload are left to it:\n• joining and removing FX layers\n• joining meshes and shapes once more when all outfits are in place\n\nIts effect is missing in the numbers here. The Benchmark includes it. Without the component these steps are done here again.", "このコンポーネントがアバターにある間、アップロード時の次の処理は任せたままになります：\n• FX レイヤーの統合と削除\n• すべての衣装がそろった後の、メッシュとシェイプの再統合\n\nその効果はここの数値には含まれません。Benchmark には含まれます。コンポーネントを外すと、これらの処理は再びこちらで行われます。", "ตราบใดที่มี Component นี้อยู่ ขั้นตอนเหล่านี้ตอนอัปโหลดจะถูกเว้นไว้ให้ตัวนี้ทำ:\n• รวมและลบ FX Layer\n• รวม Mesh และ Shape อีกรอบหลังใส่ชุดครบแล้ว\n\nผลของมันไม่อยู่ในตัวเลขตรงนี้ แต่ Benchmark รวมไว้แล้ว ถ้าลบ Component ออก ขั้นตอนเหล่านี้จะกลับมาทำที่นี่ตามเดิม", "이 Component가 아바타에 있는 동안 업로드할 때의 다음 단계는 이 도구에 맡깁니다:\n• FX Layer 합치기와 제거\n• 모든 의상이 준비된 뒤 Mesh와 셰이프를 다시 합치기\n\n그 효과는 여기 수치에 포함되지 않지만 Benchmark에는 포함됩니다. Component를 제거하면 이 단계는 다시 여기에서 처리됩니다.", "只要此组件在模型上，上传时的这些步骤就会留给它：\n• 合并和移除 FX Layer\n• 所有服装就位后再次合并网格和形态键\n\n这里的数值不包含它的效果，Benchmark 则包含。移除该组件后，这些步骤会重新在这里执行。");
            Add("tip.other.lac", "Textures that were already optimized here are not shrunk a second time. Avatar Compressor works on all others during the upload.\n\nIts effect is missing in the texture sizes here. The Benchmark includes it.", "ここで最適化済みのテクスチャは、もう一度縮小されません。残りのテクスチャは、アップロード時に Avatar Compressor が処理します。\n\nその効果はここのテクスチャサイズには含まれません。Benchmark には含まれます。", "Texture ที่ Optimized จากที่นี่แล้วจะไม่ถูกย่อซ้ำ ส่วน Texture ที่เหลือ Avatar Compressor จะจัดการตอนอัปโหลด\n\nผลของมันไม่อยู่ในขนาด Texture ตรงนี้ แต่ Benchmark รวมไว้แล้ว", "여기에서 이미 최적화한 Texture는 다시 줄이지 않습니다. 나머지 Texture는 업로드할 때 Avatar Compressor가 처리합니다.\n\n그 효과는 여기 Texture 크기에 포함되지 않지만 Benchmark에는 포함됩니다.", "在这里已经优化过的 Texture 不会再次缩小。其余 Texture 由 Avatar Compressor 在上传时处理。\n\n这里的 Texture 大小不包含它的效果，Benchmark 则包含。");
            Add("ui.stopped", "The avatar \"{0}\" is not finished", "アバター「{0}」を完成できませんでした", "อวตาร \"{0}\" ยังทำไม่เสร็จ", "아바타 \"{0}\"을(를) 완성하지 못했습니다", "模型“{0}”未能完成");
            Add("ui.stopped:hint", "The upload was stopped, so that no half finished avatar is uploaded. To upload anyway, turn Apply on Upload off or choose a lower preset. The report under Debug shows the details.", "作りかけのアバターがアップロードされないよう、アップロードを中止しました。このままアップロードするには、Apply on Upload をオフにするか、低いプリセットを選んでください。詳しくは Debug のレポートをご覧ください。", "หยุดการอัปโหลดไว้ เพื่อไม่ให้อัปโหลดอวตารที่ทำไม่เสร็จ ถ้าจะอัปโหลดต่อ ให้ปิด Apply on Upload หรือเลือก Preset ที่ต่ำกว่า ดูรายละเอียดได้ในรายงานตรง Debug", "완성되지 않은 아바타가 올라가지 않도록 업로드를 멈췄습니다. 그래도 업로드하려면 Apply on Upload를 끄거나 더 낮은 프리셋을 고르세요. 자세한 내용은 Debug의 보고서에 있습니다.", "为避免上传未完成的模型，已停止上传。如仍要上传，请关闭 Apply on Upload 或选择更低的预设。详细信息请看 Debug 中的报告。");
            Add("ui.uploadFailed", "Poko Optimized Tool stopped the upload of \"{0}\" so that no half finished avatar is uploaded. Turn Apply on Upload off or choose a lower preset to upload anyway. Reason: {1}", "Poko Optimized Tool は、作りかけのアバターがアップロードされないよう「{0}」のアップロードを中止しました。このままアップロードするには、Apply on Upload をオフにするか、低いプリセットを選んでください。理由：{1}", "Poko Optimized Tool หยุดการอัปโหลด \"{0}\" ไว้ เพื่อไม่ให้อัปโหลดอวตารที่ทำไม่เสร็จ ถ้าจะอัปโหลดต่อ ให้ปิด Apply on Upload หรือเลือก Preset ที่ต่ำกว่า สาเหตุ: {1}", "Poko Optimized Tool이 완성되지 않은 아바타가 올라가지 않도록 \"{0}\"의 업로드를 멈췄습니다. 그래도 업로드하려면 Apply on Upload를 끄거나 더 낮은 프리셋을 고르세요. 이유: {1}", "为避免上传未完成的模型，Poko Optimized Tool 已停止上传“{0}”。如仍要上传，请关闭 Apply on Upload 或选择更低的预设。原因：{1}");

            // ---------------------------------------------------------------- result

            Add("ui.result", "Result", "結果", "ผลลัพธ์", "결과", "结果");
            Add("tip.result", "Compares the avatar before and after. For all of these numbers, lower is lighter.", "最適化の前と後を比較します。どの数値も、小さいほど軽くなります。", "เทียบอวตารก่อนกับหลัง ทุกตัวเลขยิ่งน้อยยิ่งเบา", "아바타의 전후를 비교합니다. 모든 수치는 낮을수록 가볍습니다.", "对比模型优化前后的数据。所有数值都是越低越轻。");
            Add("ui.fromClone", "Clone", "クローン", "โคลน", "클론", "克隆体");
            Add("ui.fromUpload", "Last upload", "前回のアップロード", "อัปโหลดล่าสุด", "마지막 업로드", "上次上传");
            Add("tip.fromClone", "Shows the result of the clone in the scene.", "シーンにあるクローンの結果を表示します。", "แสดงผลของโคลนที่อยู่ในฉาก", "씬에 있는 클론의 결과를 보여 줍니다.", "显示场景中克隆体的结果。");
            Add("tip.fromUpload", "Shows what Apply on Upload did during the last upload of this avatar.", "このアバターを前回アップロードしたときに Apply on Upload が行った内容を表示します。", "แสดงสิ่งที่ Apply on Upload ทำ ตอนอัปโหลดอวตารตัวนี้ครั้งล่าสุด", "이 아바타를 마지막으로 업로드할 때 Apply on Upload가 한 일을 보여 줍니다.", "显示上次上传此模型时 Apply on Upload 所做的内容。");
            Add("ui.noResult", "Nothing here yet. Press the button above to see how much lighter the avatar gets.", "まだ結果がありません。上のボタンを押すと、どれだけ軽くなるかを確認できます。", "ยังไม่มีผล กดปุ่มด้านบนเพื่อดูว่าอวตารเบาลงเท่าไหร่", "아직 결과가 없습니다. 위의 버튼을 누르면 얼마나 가벼워지는지 볼 수 있습니다.", "还没有结果。按上面的按钮即可查看模型能减轻多少。");
            Add("ui.before", "Before", "前", "ก่อน", "전", "优化前");
            Add("ui.after", "After", "後", "หลัง", "후", "优化后");
            Add("ui.same", "same", "変化なし", "เท่าเดิม", "그대로", "不变");
            Add("ui.onUpload", "on upload", "アップロード時", "ตอนอัปโหลด", "업로드 시", "上传时");
            Add("ui.moreNumbers", "More numbers", "その他の数値", "ตัวเลขอื่นๆ", "다른 수치", "更多数据");
            Add("ui.done", "What was done ({0})", "実行した内容 ({0})", "สิ่งที่ทำไป ({0})", "실행한 내용 ({0})", "已完成的内容 ({0})");
            Add("ui.kept", "Left as it was ({0})", "変更しなかったもの ({0})", "ส่วนที่ไม่ได้แตะ และเหตุผล ({0})", "그대로 둔 것 ({0})", "保持原样的内容 ({0})");
            Add("tip.kept", "Parts that were not merged, and why. Often a part has its own toggle or is animated, which is fine.", "統合しなかった部分とその理由です。個別の切り替えやアニメーションがある場合が多く、問題ありません。", "ส่วนที่ไม่ได้รวม พร้อมเหตุผล ส่วนใหญ่เป็นเพราะมีปุ่มเปิดปิดหรือ Animation ของตัวเอง ซึ่งเป็นเรื่องปกติ", "합치지 않은 부분과 그 이유입니다. 따로 토글이나 Animation이 있는 경우가 많으며 문제가 아닙니다.", "没有合并的部分及原因。多数是因为有单独的开关或 Animation，属于正常情况。");
            Add("ui.merged", "Merged materials ({0})", "統合したマテリアル ({0})", "Material ที่รวมกัน ({0})", "합친 Material ({0})", "已合并的 Material ({0})");
            Add("tip.merged", "The materials on the left became the one on the right. Click a picture to find the material in the project.", "左のマテリアルが右の1つになりました。画像をクリックすると、プロジェクト内のマテリアルが表示されます。", "Material ทางซ้ายรวมกันเป็นอันทางขวา คลิกที่รูปเพื่อไปยังไฟล์ในโปรเจกต์", "왼쪽의 Material들이 오른쪽 하나로 합쳐졌습니다. 그림을 클릭하면 프로젝트에서 찾습니다.", "左侧的 Material 合并成了右侧的一个。点击图片可在项目中找到。");
            Add("ui.textures", "Smaller textures ({0})", "小さくなったテクスチャ ({0})", "Texture ที่เล็กลง ({0})", "작아진 Texture ({0})", "变小的 Texture ({0})");
            Add("tip.textures", "Size and memory of every changed texture, before and after. Several pictures in one line share an Atlas now. Click a picture to find the original in the project.\n\nIs one of them important to you? Drag it into \"Textures to leave as they are\" further down.", "変更したテクスチャのサイズと容量を、前後で比べて表示します。1行に複数の画像がある場合は、1つのアトラスにまとまっています。画像をクリックすると、プロジェクト内の元の画像が表示されます。\n\n画質を保ちたいものは、下の「そのまま残すテクスチャ」にドラッグしてください。", "ขนาดและความจำของ Texture ที่เปลี่ยน ก่อนและหลัง ถ้ามีหลายรูปในบรรทัดเดียว แปลว่าตอนนี้อยู่ใน Atlas เดียวกัน คลิกที่รูปเพื่อไปยังไฟล์เดิมในโปรเจกต์\n\nถ้าอันไหนสำคัญ ให้ลากไปใส่ใน \"Texture ที่ให้คงเดิม\" ด้านล่าง", "바뀐 Texture의 크기와 용량을 전후로 보여 줍니다. 한 줄에 그림이 여러 개 있으면 이제 하나의 Atlas를 함께 씁니다. 그림을 클릭하면 프로젝트에서 원본을 찾습니다.\n\n중요한 그림이 있으면 아래의 \"그대로 둘 Texture\"에 끌어다 놓으세요.", "显示每个被修改的 Texture 前后的尺寸和占用。一行里有多张图片时，表示它们现在共用一张 Atlas。点击图片可在项目中找到原图。\n\n如果某张图对你很重要，请把它拖到下方的“保持原样的 Texture”。");
            Add("ui.nothing", "These settings found nothing to optimize.", "この設定で最適化できるものはありませんでした。", "ไม่มีอะไรให้ Optimized ด้วยตัวเลือกชุดนี้", "이 설정으로 최적화할 것이 없었습니다.", "按这些设置没有可优化的内容。");
            Add("ui.looks", "Compared the look of {0} merged pieces and took {1} back", "統合した {0} か所の見た目を比較し、{1} か所を取り消しました", "เทียบภาพของชิ้นที่รวม {0} จุด และยกเลิกการรวม {1} จุด", "합친 {0}곳의 겉모습을 비교하고 {1}곳을 취소했습니다", "对比了 {0} 处合并的外观，撤销了 {1} 处");
            Add("ui.select", "Select clone", "クローンを選択", "เลือกโคลน", "클론 선택", "选中克隆体");
            Add("tip.select", "Selects the clone and shows it in the Scene view.", "クローンを選択し、シーンビューに表示します。", "เลือกโคลน แล้วเลื่อนกล้องใน Scene ไปที่ตัวนั้น", "클론을 선택하고 씬 뷰에서 보여 줍니다.", "选中克隆体，并在 Scene 视图中显示。");
            Add("ui.files", "Show files", "ファイルを表示", "ดูไฟล์", "파일 보기", "显示文件");
            Add("tip.files", "Shows the folder with the meshes, materials and textures of the clone. Keep it as long as you use the clone.", "クローンのメッシュ・マテリアル・テクスチャが入ったフォルダーを表示します。クローンを使う間は消さないでください。", "แสดงโฟลเดอร์ที่เก็บ Mesh, Material และ Texture ของโคลน อย่าลบถ้ายังใช้โคลนอยู่", "클론의 Mesh, Material, Texture가 있는 폴더를 보여 줍니다. 클론을 쓰는 동안에는 지우지 마세요.", "显示存放克隆体 Mesh、Material 和 Texture 的文件夹。使用克隆体期间请不要删除。");
            Add("ui.hideOriginal", "Hide original", "元のアバターを隠す", "ซ่อนต้นฉบับ", "원본 숨기기", "隐藏原模型");
            Add("ui.showOriginal", "Show original", "元のアバターを表示", "แสดงต้นฉบับ", "원본 표시", "显示原模型");
            Add("tip.hideOriginal", "Hides or shows the original in the Scene view only, so you can compare it with the clone. The avatar itself is not changed.", "クローンと見比べられるよう、シーンビューだけで元のアバターの表示を切り替えます。アバター自体は変更しません。", "ซ่อนหรือแสดงตัวต้นฉบับเฉพาะในหน้าต่าง Scene เพื่อเทียบกับโคลน โดยไม่ได้แก้ตัวอวตาร", "클론과 비교할 수 있도록 씬 뷰에서만 원본을 숨기거나 표시합니다. 아바타 자체는 바뀌지 않습니다.", "只在 Scene 视图中隐藏或显示原模型，方便与克隆体对比。模型本身不会改变。");
            Add("ui.uploadNew", "The clone has no avatar ID. Uploading it makes a new avatar and keeps your old one.", "クローンにはアバター ID がありません。アップロードすると新しいアバターになり、前のアバターは残ります。", "โคลนไม่มี Avatar ID ถ้าอัปโหลดจะได้อวตารตัวใหม่ ตัวเดิมยังอยู่", "클론에는 아바타 ID가 없습니다. 업로드하면 새 아바타가 되고 이전 아바타는 남습니다.", "克隆体没有 Avatar ID，上传后会成为新的模型，旧模型会保留。");
            Add("ui.uploadSame", "The clone keeps the avatar ID. Uploading it replaces the avatar you uploaded before.", "クローンは同じアバター ID を使います。アップロードすると、前のアバターが置き換わります。", "โคลนใช้ Avatar ID เดิม ถ้าอัปโหลดจะทับอวตารตัวที่เคยอัปโหลดไว้", "클론은 같은 아바타 ID를 씁니다. 업로드하면 이전에 올린 아바타를 덮어씁니다.", "克隆体保留了 Avatar ID，上传后会替换之前上传的模型。");
            Add("ui.uploadAuto", "You do not need to upload this clone. Upload the original, and it is optimized the same way by itself.", "このクローンをアップロードする必要はありません。元のアバターをアップロードすると、自動で同じように最適化されます。", "ไม่ต้องอัปโหลดโคลนตัวนี้ ให้อัปโหลดตัวต้นฉบับ แล้วจะถูก Optimized แบบเดียวกันให้เอง", "이 클론을 업로드할 필요는 없습니다. 원본을 업로드하면 같은 방식으로 자동 최적화됩니다.", "不需要上传这个克隆体。上传原模型时会自动进行同样的优化。");
            Add("ui.tryFirst", "Before you use it, try all outfits and menus once.", "使う前に、すべての衣装とメニューを一度試してください。", "ก่อนใช้จริง ลองเปิดทุกชุดและทุกเมนูดูก่อนหนึ่งรอบ", "사용하기 전에 모든 의상과 메뉴를 한 번씩 확인해 보세요.", "正式使用前，请先把所有服装和菜单试一遍。");
            Add("ui.changed", "Settings have changed since this clone was made.", "このクローンを作成したあとに設定が変わっています。", "มีการเปลี่ยนตัวเลือกหลังจากสร้างโคลนตัวนี้", "이 클론을 만든 뒤 설정이 바뀌었습니다.", "创建此克隆体之后，设置已经更改。");
            Add("ui.footer", "The original avatar and its files are never changed.", "元のアバターとファイルは一切変更しません。", "ตัวต้นฉบับและไฟล์เดิมไม่ถูกแก้เลย", "원본 아바타와 파일은 절대 바뀌지 않습니다.", "原模型及其文件永远不会被修改。");

            // ---------------------------------------------------------------- numbers

            Add("stat.meshes", "Meshes", "メッシュ", "Mesh", "Mesh", "Mesh");
            Add("tip.stat.meshes", "Renderers of the avatar. Every one is drawn on its own.", "アバターのレンダラー数。1つずつ別々に描画されます。", "จำนวน Renderer ของอวตาร แต่ละตัวต้องวาดแยกกัน", "아바타의 Renderer 수입니다. 하나씩 따로 그려집니다.", "模型的 Renderer 数量，每一个都要单独绘制。");
            Add("stat.slots", "Material slots", "マテリアルスロット", "Material Slot", "Material Slot", "Material Slot");
            Add("tip.stat.slots", "Every slot is at least one draw call, so this number matters most for the CPU.", "1スロットにつき最低1回のドローコールが発生するため、CPU への影響が最も大きい数値です。", "แต่ละช่องคือ Draw Call อย่างน้อยหนึ่งครั้ง ตัวเลขนี้จึงมีผลกับ CPU มากที่สุด", "Slot 하나가 최소 한 번의 Draw Call이므로 CPU에 가장 큰 영향을 줍니다.", "每个 Slot 至少产生一次 Draw Call，因此这个数值对 CPU 影响最大。");
            Add("stat.textures", "Texture (MB)", "テクスチャ (MB)", "Texture (MB)", "Texture (MB)", "Texture (MB)");
            Add("tip.stat.textures", "Memory that the textures need on the graphics card (VRAM).", "テクスチャがグラフィックボード上で使うメモリ（VRAM）です。", "หน่วยความจำบนการ์ดจอ (VRAM) ที่ Texture ใช้", "Texture가 그래픽 카드에서 쓰는 메모리(VRAM)입니다.", "Texture 在显卡上占用的内存（VRAM）。");
            Add("stat.transforms", "Bones and objects", "オブジェクト数", "Bone และ Object", "Bone과 오브젝트", "Bone 和物体");
            Add("tip.stat.transforms", "All objects of the avatar, including bones. Their positions are updated in every frame.", "ボーンを含むアバターの全オブジェクト数。位置が毎フレーム更新されます。", "Object ทั้งหมดของอวตาร รวม Bone ด้วย ตำแหน่งต้องคำนวณทุกเฟรม", "Bone을 포함한 아바타의 모든 오브젝트입니다. 위치가 매 프레임 갱신됩니다.", "模型的所有物体，包括 Bone。它们的位置每一帧都要更新。");
            Add("stat.physbones", "PhysBone");
            Add("tip.stat.physbones", "PhysBone Components. They make hair and clothes swing and count in the Performance Rank.", "PhysBone Component の数。髪や衣装を揺らし、Performance Rank に数えられます。", "จำนวน PhysBone Component ที่ทำให้ผมและชุดแกว่ง ถูกนับใน Performance Rank", "PhysBone Component 수입니다. 머리카락과 의상을 흔들리게 하며 Performance Rank에 포함됩니다.", "PhysBone Component 的数量，用于让头发和服装摆动，会计入 Performance Rank。");
            Add("stat.layers", "FX layers", "FX レイヤー", "FX Layer", "FX Layer", "FX Layer");
            Add("tip.stat.layers", "Layers of the FX animator. They are merged during the upload, when Modular Avatar has added all menus.", "FX アニメーターのレイヤー数。Modular Avatar がすべてのメニューを追加したあと、アップロード時に統合します。", "จำนวน Layer ใน FX Animator จะถูกรวมตอนอัปโหลด หลังจาก Modular Avatar ใส่เมนูครบแล้ว", "FX Animator의 Layer 수입니다. Modular Avatar가 모든 메뉴를 추가한 뒤, 업로드할 때 합쳐집니다.", "FX Animator 的 Layer 数量。上传时，在 Modular Avatar 添加完所有菜单之后合并。");
            Add("stat.triangles", "Triangles", "ポリゴン（三角形）", "Polygon", "삼각형", "三角面");
            Add("tip.stat.triangles", "This tool does not reduce triangles, so the shape stays exactly the same.", "このツールは三角形を減らさないため、形はまったく変わりません。", "เครื่องมือนี้ไม่ได้ลด Triangle รูปทรงจึงเหมือนเดิมทุกอย่าง", "이 도구는 삼각형을 줄이지 않으므로 모양이 완전히 그대로입니다.", "本工具不减少三角面，因此形状完全不变。");
            Add("stat.shapes", "Blendshapes", "ブレンドシェイプ", "Blendshape", "Blendshape", "Blendshape");
            Add("tip.stat.shapes", "Shapes for faces and for fitting clothes to the body. They cost memory.", "表情や衣装の体型合わせに使う形。メモリを使います。", "รูปทรงสำหรับสีหน้าและปรับชุดให้เข้ากับตัว กินหน่วยความจำ", "표정이나 의상을 몸에 맞추는 데 쓰는 모양입니다. 메모리를 씁니다.", "用于表情和让服装贴合身体的形状，会占用内存。");
            Add("stat.materials", "Materials", "マテリアル", "Material", "Material", "Material");
            Add("tip.stat.materials", "Different materials on the avatar.", "アバターで使っているマテリアルの種類です。", "จำนวน Material ที่ต่างกันบนอวตาร", "아바타에 쓰인 서로 다른 Material 수입니다.", "模型上不同 Material 的数量。");
            Add("stat.texturecount", "Texture files", "テクスチャの枚数", "จำนวน Texture", "Texture 수", "Texture 数量");
            Add("tip.stat.texturecount", "Different textures on the avatar.", "アバターで使っているテクスチャの枚数です。", "จำนวน Texture ที่ต่างกันบนอวตาร", "아바타에 쓰인 서로 다른 Texture 수입니다.", "模型上不同 Texture 的数量。");
            Add("stat.pbtransforms", "PhysBone Transforms", "PhysBone Transform", "PhysBone Transform", "PhysBone Transform", "PhysBone Transform");
            Add("tip.stat.pbtransforms", "Bones that PhysBones move. They count in the Performance Rank.", "PhysBone が動かすボーンの数。Performance Rank に数えられます。", "จำนวน Bone ที่ PhysBone ขยับ ถูกนับใน Performance Rank", "PhysBone이 움직이는 Bone 수입니다. Performance Rank에 포함됩니다.", "由 PhysBone 驱动的 Bone 数量，会计入 Performance Rank。");
            Add("stat.colliders", "PhysBone Colliders", "PhysBone Collider", "PhysBone Collider", "PhysBone Collider", "PhysBone Collider");
            Add("tip.stat.colliders", "Shapes that keep hair and clothes from going through the body.", "髪や衣装が体を突き抜けないようにするための形です。", "รูปทรงที่กันไม่ให้ผมและชุดทะลุตัว", "머리카락과 의상이 몸을 뚫고 들어가지 않게 하는 모양입니다.", "防止头发和服装穿过身体的形状。");
        }
    }
}
