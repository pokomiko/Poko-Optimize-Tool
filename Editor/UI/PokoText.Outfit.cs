namespace PokoOptimizedTool
{
    internal static partial class PokoText
    {
        static void AddOutfit()
        {
            Add("ui.outfit", "Outfit", "衣装", "ชุด", "의상", "服装");
            Add("tip.outfit",
                "Optimizes a single outfit or accessory.\n\nMakes a copy \"Name (Optimized)\" next to the original. The original outfit and the avatar are not changed.\n\nOutfits have their own preset in this card. The preset above and the switches below are for the whole avatar. Excluded objects and textures stay as they are here too.",
                "衣装やアクセサリーを一つだけ最適化します。\n\n元の衣装の隣に「名前 (Optimized)」というコピーを作ります。元の衣装とアバターは変更しません。\n\n衣装には、このカードの中に専用のプリセットがあります。上のプリセットと下のスイッチはアバター全体用です。除外したオブジェクトとテクスチャは、ここでもそのまま残ります。",
                "Optimize ทีละชุดหรือทีละชิ้น\n\nสร้างสำเนาชื่อ \"ชื่อเดิม (Optimized)\" ไว้ข้างชุดเดิม ชุดเดิมและอวตารไม่เปลี่ยน\n\nชุดมี Preset ของตัวเองอยู่ในการ์ดนี้ ส่วน Preset ด้านบนและสวิตช์ด้านล่างเป็นของทั้งอวตาร Object และ Texture ที่ยกเว้นไว้จะคงเดิมที่นี่ด้วย",
                "의상이나 액세서리를 하나씩 최적화합니다.\n\n원래 의상 옆에 \"이름 (Optimized)\" 복사본을 만듭니다. 원래 의상과 아바타는 바뀌지 않습니다.\n\n의상에는 이 카드 안에 전용 Preset이 있습니다. 위의 Preset과 아래의 스위치는 아바타 전체용입니다. 제외한 오브젝트와 Texture는 여기서도 그대로 둡니다.",
                "单独优化一套服装或一个配件。\n\n在原服装旁边创建名为“名称 (Optimized)”的副本。原服装和模型都不会改变。\n\n服装在这张卡片里有自己的 Preset。上方的 Preset 和下方的开关用于整个模型。已排除的物体和 Texture 在这里同样保持不变。");
            Add("ui.outfit.preset", "Preset for outfits", "衣装のプリセット", "Preset ของชุด", "의상 프리셋", "服装预设");
            Add("ui.preset.avatar", "For the whole avatar", "アバター全体用", "สำหรับทั้งอวตาร", "아바타 전체용", "用于整个模型");
            Add("log.outfit.pbGrab", "{0} more PhysBones have the same settings but can be grabbed, so they stayed separate (the High preset merges them)", "設定が同じ PhysBone があと {0} 個ありますが、つかめるため統合していません（High プリセットで統合できます）", "มี PhysBone อีก {0} ตัวที่ตั้งค่าเหมือนกัน แต่จับเล่นได้ จึงไม่ได้รวม (Preset High จะรวมให้)", "설정이 같은 PhysBone이 {0}개 더 있지만 잡을 수 있어서 따로 두었습니다 (High 프리셋에서 합쳐집니다)", "还有 {0} 个设置相同的 PhysBone，因为可以抓取所以没有合并（High 预设会合并它们）");
            Add("tip.outfit.field",
                "The outfit to optimize: an object on your avatar, or a prefab file from the Project window.",
                "最適化する衣装です。アバター上のオブジェクト、またはプロジェクトウィンドウの Prefab を入れてください。",
                "ชุดที่อยาก Optimize ใส่ได้ทั้ง Object บนอวตาร และไฟล์ .prefab จากหน้าต่าง Project",
                "최적화할 의상입니다. 아바타에 있는 오브젝트나 프로젝트 창의 Prefab 파일을 넣으세요.",
                "要优化的服装：可以是模型上的物体，也可以是 Project 窗口中的 Prefab 文件。");
            Add("ui.outfit.choose", "Choose", "選ぶ", "เลือกชุด", "고르기", "选择");
            Add("tip.outfit.choose", "Lists the outfits and accessories found on the avatar. A check mark means that there is an optimized copy.", "アバターにある衣装とアクセサリーの一覧です。チェック付きは最適化済みのコピーがあるものです。", "แสดงรายชื่อชุดและของแต่งที่อยู่บนอวตาร ตัวที่มีเครื่องหมายถูกคือ Optimize ไว้แล้ว", "아바타에 있는 의상과 액세서리 목록입니다. 체크 표시는 최적화된 복사본이 있다는 뜻입니다.", "列出模型上的服装和配件。打勾表示已有优化后的副本。");
            Add("ui.outfit.nothing", "No outfit found", "衣装が見つかりません", "ไม่พบชุดบนอวตาร", "의상을 찾지 못했습니다", "没有找到服装");
            Add("ui.outfit.none", "Drag an outfit into this field or press Choose. You can use an object on the avatar or a prefab file.", "この欄に衣装をドラッグするか、「選ぶ」を押してください。アバター上のオブジェクトも Prefab ファイルも使えます。", "ลากชุดมาใส่ช่องนี้ หรือกดเลือกชุด ใช้ได้ทั้ง Object บนอวตาร และไฟล์ .prefab", "이 칸에 의상을 끌어다 놓거나 고르기를 누르세요. 아바타의 오브젝트와 Prefab 파일 모두 쓸 수 있습니다.", "把服装拖到这里，或按“选择”。模型上的物体和 Prefab 文件都可以。");
            Add("ui.outfit.create", "Optimize this outfit", "この衣装を最適化", "Optimize ชุดนี้", "이 의상 최적화", "优化这套服装");
            Add("tip.outfit.create",
                "Makes the copy \"{0}\" and optimizes only that copy.\n\nThe tool first looks at the whole avatar, so parts that a menu or an animation switches stay separate.",
                "コピー「{0}」を作り、そのコピーだけを最適化します。\n\n先にアバター全体を調べるので、メニューやアニメーションで切り替えるパーツは分かれたまま残ります。",
                "สร้างสำเนาชื่อ \"{0}\" แล้ว Optimize เฉพาะสำเนานั้น\n\nเครื่องมือจะดูทั้งอวตารก่อน ชิ้นส่วนที่เมนูหรือ Animation สั่งเปิดปิดจึงยังแยกกันอยู่",
                "\"{0}\" 복사본을 만들고 그 복사본만 최적화합니다.\n\n먼저 아바타 전체를 살펴보므로 메뉴나 Animation으로 켜고 끄는 부분은 따로 남습니다.",
                "创建副本“{0}”，并且只优化这个副本。\n\n工具会先检查整个模型，因此由菜单或 Animation 开关的部件会保持独立。");
            Add("ui.outfit.done", "Optimized", "最適化済み", "Optimize แล้ว", "최적화됨", "已优化");
            Add("tip.outfit.done", "There is an optimized copy of this outfit.", "この衣装には最適化済みのコピーがあります。", "ชุดนี้มีสำเนาที่ Optimize แล้ว", "이 의상의 최적화된 복사본이 있습니다.", "这套服装已有优化后的副本。");
            Add("ui.outfit.isAvatar", "This is a whole avatar. Choose one outfit on it, or put the avatar into the Avatar field above.", "これはアバター全体です。衣装を一つ選ぶか、上のアバター欄に入れてください。", "อันนี้คืออวตารทั้งตัว ให้เลือกชุดที่อยู่ข้างใน หรือใส่ในช่องอวตารด้านบนแทน", "이것은 아바타 전체입니다. 의상을 하나 고르거나 위의 아바타 칸에 넣으세요.", "这是整个模型。请选择其中一套服装，或放到上方的模型栏。");
            Add("ui.outfit.isBody", "This holds the body, the face or the skeleton of the avatar and is not an outfit.", "これはアバターの体・顔・ボーンを含むため、衣装ではありません。", "อันนี้มีตัว ใบหน้า หรือกระดูกหลักของอวตารอยู่ จึงไม่ใช่ชุด", "아바타의 몸, 얼굴 또는 골격이 들어 있어 의상이 아닙니다.", "其中包含模型的身体、脸或骨架，不是服装。");
            Add("ui.outfit.empty", "There is no mesh in this object.", "このオブジェクトにはメッシュがありません。", "Object นี้ไม่มี Mesh อยู่ข้างใน", "이 오브젝트에는 Mesh가 없습니다.", "这个物体里没有 Mesh。");
            Add("ui.outfit.lost", "This is an optimized copy. Its original is no longer there.", "これは最適化済みのコピーです。元の衣装は見つかりません。", "ชุดนี้คือสำเนาที่ Optimize แล้ว แต่ไม่พบชุดเดิม", "최적화된 복사본입니다. 원래 의상은 없습니다.", "这是优化后的副本，但已找不到原服装。");
            Add("ui.outfit.file",
                "This is a prefab file. The optimized copy is placed on the avatar above. For the best result, put the outfit on the avatar and set up its menu first, then choose it here. Until then, hidden parts and Blendshapes are kept.",
                "これは Prefab ファイルです。最適化したコピーは上のアバターに置かれます。先に衣装をアバターに着せてメニューを設定し、それをここで選ぶと一番よい結果になります。そうでない場合、非表示のパーツとブレンドシェイプは残します。",
                "อันนี้เป็นไฟล์ .prefab ตัวที่ Optimize แล้วจะถูกวางบนอวตารด้านบน ถ้าอยากให้ผลดีที่สุด ให้ใส่ชุดบนอวตารและตั้งเมนูให้เสร็จก่อน แล้วค่อยเลือกชุดนั้นที่นี่ ไม่อย่างนั้นจะเก็บชิ้นส่วนที่ซ่อนและ Blendshape ไว้ทั้งหมด",
                "Prefab 파일입니다. 최적화된 복사본은 위의 아바타에 놓입니다. 의상을 먼저 아바타에 입히고 메뉴를 설정한 뒤 여기서 고르면 결과가 가장 좋습니다. 그 전에는 숨긴 부분과 Blendshape를 그대로 둡니다.",
                "这是 Prefab 文件，优化后的副本会放到上方的模型上。先把服装穿到模型上并设置好菜单，再在这里选择，效果最好。否则隐藏的部件和 Blendshape 都会保留。");
            Add("ui.outfit.alone",
                "This outfit is not on an avatar. Hidden parts and Blendshapes are kept, because nobody knows yet what will use them.",
                "この衣装はアバターに付いていません。何が使うか分からないため、非表示のパーツとブレンドシェイプは残します。",
                "ชุดนี้ไม่ได้อยู่บนอวตาร จะเก็บชิ้นส่วนที่ซ่อนและ Blendshape ไว้ทั้งหมด เพราะยังไม่รู้ว่าอะไรจะใช้บ้าง",
                "이 의상은 아바타에 있지 않습니다. 무엇이 쓸지 아직 모르므로 숨긴 부분과 Blendshape를 그대로 둡니다.",
                "这套服装不在模型上。由于还不知道什么会用到它们，隐藏的部件和 Blendshape 都会保留。");
            Add("ui.outfit.failed", "The copy could not be made and was removed again. The original was not changed.\n{0}", "コピーを作成できなかったため、取り消しました。元の衣装は変更されていません。\n{0}", "สร้างสำเนาไม่สำเร็จ และลบออกให้แล้ว ชุดเดิมไม่เปลี่ยน\n{0}", "복사본을 만들지 못해 다시 지웠습니다. 원본은 바뀌지 않았습니다.\n{0}", "副本创建失败，已经移除。原服装没有改变。\n{0}");
            Add("ui.outfit.select", "Select", "選択", "เลือก", "선택", "选中");
            Add("ui.outfit.files", "Files", "ファイル", "ไฟล์", "파일", "文件");
            Add("ui.outfit.hide", "Hide old", "元を隠す", "ซ่อนตัวเดิม", "원본 숨김", "隐藏原件");
            Add("ui.outfit.show", "Show old", "元を表示", "แสดงตัวเดิม", "원본 표시", "显示原件");
            Add("tip.outfit.hide", "Hides or shows the original outfit in the Scene view only, so you can compare it with the copy. The outfit itself is not changed.", "コピーと見比べられるよう、シーンビューだけで元の衣装の表示を切り替えます。衣装自体は変更しません。", "ซ่อนหรือแสดงชุดเดิมเฉพาะในหน้าต่าง Scene เพื่อเทียบกับสำเนา โดยไม่ได้แก้ตัวชุด", "복사본과 비교할 수 있도록 씬 뷰에서만 원래 의상을 숨기거나 표시합니다. 의상 자체는 바뀌지 않습니다.", "只在 Scene 视图中隐藏或显示原服装，方便与副本对比。服装本身不会改变。");
            Add("tip.outfit.revert", "Removes the optimized copy and its files. The original outfit stays as it is.", "最適化済みのコピーとそのファイルを削除します。元の衣装はそのまま残ります。", "ลบสำเนาที่ Optimize แล้วและไฟล์ของมัน ชุดเดิมยังอยู่เหมือนเดิม", "최적화된 복사본과 그 파일을 지웁니다. 원래 의상은 그대로 남습니다.", "移除优化后的副本及其文件。原服装保持不变。");
            Add("ui.outfit.askRevert", "Remove this optimized copy and the files made for it?\n\n{0}\n\nThe original outfit stays as it is.", "この最適化済みコピーと、そのために作成したファイルを削除しますか？\n\n{0}\n\n元の衣装はそのまま残ります。", "ลบสำเนาที่ Optimize แล้วตัวนี้ และไฟล์ที่สร้างไว้ไหม\n\n{0}\n\nชุดเดิมยังอยู่เหมือนเดิม", "이 최적화된 복사본과 그 파일을 지울까요?\n\n{0}\n\n원래 의상은 그대로 남습니다.", "要移除这个优化后的副本及为它生成的文件吗？\n\n{0}\n\n原服装保持不变。");
            Add("ui.outfit.use",
                "Both outfits are on the avatar now. To wear the new one, delete the old outfit and give the copy its name. Menus of Modular Avatar and animations then find it. Keep a backup, and try the menu once.",
                "今はアバターに両方の衣装があります。新しい方を使うには、元の衣装を削除し、コピーを元の名前に変えてください。Modular Avatar のメニューとアニメーションがそれを見つけます。バックアップを取り、メニューを一度試してください。",
                "ตอนนี้บนอวตารมีทั้งสองชุด ถ้าจะใช้ชุดใหม่ ให้ลบชุดเดิมแล้วเปลี่ยนชื่อสำเนาเป็นชื่อเดิม เมนูของ Modular Avatar และ Animation จะหาเจอเอง ควรสำรองไว้ก่อน และลองเมนูดูหนึ่งรอบ",
                "지금 아바타에는 두 의상이 모두 있습니다. 새것을 쓰려면 원래 의상을 지우고 복사본에 원래 이름을 붙이세요. Modular Avatar 메뉴와 Animation이 찾아냅니다. 백업을 해 두고 메뉴를 한 번 확인하세요.",
                "现在模型上有两套服装。要使用新的，请删除原服装，并把副本改成原来的名字，Modular Avatar 的菜单和 Animation 就能找到它。请先备份，并试一遍菜单。");
            Add("ui.outfit.useFile", "Try the outfit and its menu once before you use it.", "使う前に、衣装とメニューを一度試してください。", "ก่อนใช้จริง ลองเปิดชุดและเมนูของชุดดูหนึ่งรอบ", "사용하기 전에 의상과 메뉴를 한 번 확인해 보세요.", "正式使用前，请先把服装和菜单试一遍。");
            Add("ui.outfit.list", "Optimized outfits ({0})", "最適化済みの衣装 ({0})", "ชุดที่ Optimize แล้ว ({0})", "최적화된 의상 ({0})", "已优化的服装 ({0})");
            Add("tip.outfit.list", "Texture memory before and after. Click to see everything about this outfit.", "テクスチャメモリの前と後です。クリックするとその衣装の詳細を表示します。", "Texture Memory ก่อนและหลัง คลิกเพื่อดูรายละเอียดของชุดนั้น", "Texture 메모리의 전과 후입니다. 누르면 그 의상의 자세한 내용을 볼 수 있습니다.", "优化前后的 Texture 内存。点击可查看这套服装的详情。");
            Add("step.outfit", "Copying the outfit", "衣装をコピー中", "กำลังทำสำเนาชุด", "의상 복사 중", "正在复制服装");
            Add("log.outfit.careful", "The outfit is not set up on an avatar yet, so hidden parts and Blendshapes were kept", "衣装がまだアバターに設定されていないため、非表示のパーツとブレンドシェイプを残しました", "ชุดยังไม่ได้ตั้งค่าบนอวตาร จึงเก็บชิ้นส่วนที่ซ่อนและ Blendshape ไว้", "의상이 아직 아바타에 설정되지 않아 숨긴 부분과 Blendshape를 남겼습니다", "服装还没有在模型上设置好，因此保留了隐藏的部件和 Blendshape");
            Add("log.outfit.outside", "These objects outside of the outfit still belong to the original: {0}", "衣装の外にある次のオブジェクトは、まだ元の衣装を使っています：{0}", "Object นอกชุดที่ยังผูกอยู่กับชุดเดิม: {0}", "의상 밖의 다음 오브젝트는 아직 원래 의상에 연결되어 있습니다: {0}", "服装外的这些物体仍连接着原服装：{0}");
            Add("log.outfit.clips", "Animations still control {0} parts of the original by their name", "アニメーションは、名前で元の衣装のパーツ {0} 個を動かしています", "Animation ยังสั่งชิ้นส่วนของชุดเดิมตามชื่ออยู่ {0} จุด", "Animation이 아직 이름으로 원래 의상의 {0}개 부분을 움직입니다", "Animation 仍按名称控制原服装的 {0} 个部件");
        }
    }
}
