namespace PokoOptimizedTool
{
    internal static partial class PokoText
    {
        static void AddReport()
        {
            // ---------------------------------------------------------------- progress

            Add("step.clone", "Copying the avatar", "アバターをコピー中", "กำลังทำสำเนาอวตาร", "아바타 복사 중", "正在复制模型");
            Add("step.scan", "Checking what is in use", "使用状況を確認中", "กำลังดูว่าอะไรถูกใช้อยู่บ้าง", "사용 중인 항목 확인 중", "正在检查使用情况");
            Add("step.objects", "Removing unused objects", "未使用のオブジェクトを削除中", "กำลังลบ Object ที่ไม่ได้ใช้", "쓰지 않는 오브젝트 제거 중", "正在移除未使用的物体");
            Add("step.meshes", "Merging meshes", "メッシュを結合中", "กำลังรวม Mesh", "Mesh 합치는 중", "正在合并 Mesh");
            Add("step.materials", "Merging equal materials", "同じマテリアルを統合中", "กำลังรวม Material ที่เหมือนกัน", "같은 Material 합치는 중", "正在合并相同的 Material");
            Add("step.slots", "Merging material slots", "スロットを統合中", "กำลังรวม Material Slot", "Material Slot 합치는 중", "正在合并 Material Slot");
            Add("step.measure", "Measuring textures", "テクスチャを計測中", "กำลังวัดรายละเอียดของ Texture", "Texture 분석 중", "正在分析 Texture");
            Add("step.textures", "Packing textures", "テクスチャをアトラス化中", "กำลังรวม Texture", "Texture 묶는 중", "正在合并 Texture");
            Add("step.formats", "Making textures smaller", "テクスチャの容量を削減中", "กำลังลดขนาด Texture", "Texture 용량 줄이는 중", "正在减小 Texture");
            Add("step.physbones", "Optimizing PhysBones", "PhysBone を最適化中", "กำลังจัดการ PhysBone", "PhysBone 최적화 중", "正在优化 PhysBone");
            Add("step.bones", "Removing unused bones", "未使用のボーンを削除中", "กำลังลบ Bone ที่ไม่ได้ใช้", "쓰지 않는 Bone 제거 중", "正在移除未使用的 Bone");
            Add("step.animator", "Merging FX layers", "FX レイヤーを統合中", "กำลังรวม FX Layer", "FX Layer 합치는 중", "正在合并 FX Layer");
            Add("step.save", "Saving", "保存中", "กำลังบันทึก", "저장 중", "正在保存");

            // ---------------------------------------------------------------- what was done

            Add("log.keep", "{0}: {1}", "{0}：{1}", "{0}: {1}", "{0}: {1}", "{0}：{1}");
            Add("log.merged", "{0}: {1} meshes became one ({2})", "{0}：{1} 個のメッシュを1つに結合 ({2})", "{0}: รวม {1} Mesh เหลือชิ้นเดียว ({2})", "{0}: Mesh {1}개를 하나로 합침 ({2})", "{0}：{1} 个 Mesh 合并为一个 ({2})");
            Add("log.shapes", "{0}: removed {1} unused Blendshapes", "{0}：未使用のブレンドシェイプを {1} 個削除", "{0}: ลบ Blendshape ที่ไม่ได้ใช้ {1} อัน", "{0}: 쓰지 않는 Blendshape {1}개 제거", "{0}：移除了 {1} 个未使用的 Blendshape");
            Add("log.sameShapes", "{0}: merged {1} Blendshapes that move together", "{0}：一緒に動くブレンドシェイプを {1} 個統合", "{0}: รวม Blendshape ที่ขยับพร้อมกัน {1} อัน", "{0}: 함께 움직이는 Blendshape {1}개 합침", "{0}：合并了 {1} 个同步变化的 Blendshape");
            Add("log.hiddenPolygons", "{0}: removed {1} polygons hidden under clothes", "{0}：服の下に隠れたポリゴンを {1} 個削除", "{0}: ลบ Polygon ที่ซ่อนอยู่ใต้ชุด {1} อัน", "{0}: 옷 아래 숨은 Polygon {1}개 제거", "{0}：移除了 {1} 个服装下隐藏的 Polygon");
            Add("log.slots", "{0}: material slots {1} → {2}", "{0}：マテリアルスロット {1} → {2}", "{0}: Material Slot {1} → {2}", "{0}: Material Slot {1} → {2}", "{0}：Material Slot {1} → {2}");
            Add("log.sameMaterials", "Replaced {0} materials that look the same as another one", "見た目が同じマテリアルを {0} 個統合", "รวม Material ที่หน้าตาเหมือนกัน {0} อัน", "똑같이 보이는 Material {0}개를 합침", "合并了 {0} 个外观相同的 Material");
            Add("log.sameTextures", "Left out {0} textures that are copies of another one: {1} MB less", "同じ内容のテクスチャ {0} 枚を共有：{1} MB 削減", "ใช้ Texture ที่เหมือนกันร่วมกัน ตัดออก {0} อัน: ลดลง {1} MB", "똑같은 텍스처 {0}개를 함께 사용: {1} MB 감소", "共用相同的贴图，去掉 {0} 张：减少 {1} MB");
            Add("log.sheet", "{0}: textures of {1} materials packed, {2} left. Atlas {3}, {4} → {5} MB", "{0}：{1} 個のマテリアルのテクスチャをまとめ、{2} 個に。アトラス {3}、{4} → {5} MB", "{0}: รวม Texture ของ {1} Material เหลือ {2} อัน ขนาด Atlas {3}, {4} → {5} MB", "{0}: Material {1}개의 Texture를 묶어 {2}개로 줄임. Atlas {3}, {4} → {5} MB", "{0}：合并 {1} 个 Material 的 Texture，剩 {2} 个。Atlas {3}，{4} → {5} MB");
            Add("log.crop", "{0}: cut off empty texture areas, {1} → {2} MB", "{0}：テクスチャの空き部分を削除、{1} → {2} MB", "{0}: ตัดพื้นที่ว่างของ Texture ออก {1} → {2} MB", "{0}: Texture의 빈 공간을 잘라냄, {1} → {2} MB", "{0}：裁掉 Texture 的空白区域，{1} → {2} MB");
            Add("log.unusedTextures", "Removed {0} textures of switched-off effects", "オフの機能のテクスチャを {0} 枚外しました", "เอา Texture ของเอฟเฟกต์ที่ปิดอยู่ออก {0} อัน", "꺼진 효과의 Texture {0}개를 뺌", "移除了 {0} 个已关闭效果的 Texture");
            Add("log.oldTextures", "Removed {0} textures that were left from an earlier shader", "以前のシェーダーの残りのテクスチャを {0} 枚外しました", "เอา Texture ที่ค้างจาก Shader เดิมออก {0} อัน", "이전 셰이더에서 남은 Texture {0}개를 뺌", "移除了 {0} 个旧 Shader 遗留的 Texture");
            Add("log.formats", "{0} textures use a more compact format, {1} MB less", "{0} 枚のテクスチャをより小さい形式に変更、{1} MB 削減", "เปลี่ยน Texture {0} อันเป็น Format ที่เล็กกว่า ลดได้ {1} MB", "Texture {0}개를 더 작은 포맷으로 변경, {1} MB 감소", "{0} 个 Texture 改用更小的格式，减少 {1} MB");
            Add("log.fit", "{0} textures fitted to their detail, {1} MB less", "{0} 枚のテクスチャを細かさに合わせて縮小、{1} MB 削減", "ปรับขนาด Texture {0} อันให้พอดีกับรายละเอียด ลดได้ {1} MB", "Texture {0}개를 디테일에 맞게 줄임, {1} MB 감소", "{0} 个 Texture 按细节缩小，减少 {1} MB");
            Add("log.blur", "{0} blurred textures only keep the level that is shown, {1} MB less", "ぼかし設定のテクスチャ {0} 枚を、表示に使う部分だけに縮小、{1} MB 削減", "Texture ที่ตั้งค่าเบลอ {0} อันเก็บไว้เฉพาะส่วนที่ใช้แสดงผล ลดได้ {1} MB", "흐리게 설정된 Texture {0}개는 화면에 쓰이는 부분만 남김, {1} MB 감소", "{0} 个设为模糊的 Texture 只保留实际显示的部分，减少 {1} MB");
            // only in reports from before the first public release
            Add("log.outline", "{0}: outline texture {1} → {2} px", "{0}：輪郭線テクスチャ {1} → {2} px", "{0}: Texture เส้นขอบ {1} → {2} px", "{0}: 외곽선 Texture {1} → {2} px", "{0}：轮廓线 Texture {1} → {2} px");
            Add("log.compressor", "Texture sizes follow the settings of Avatar Compressor on this avatar", "テクスチャサイズは、このアバターの Avatar Compressor の設定に従いました", "ขนาด Texture ใช้ตามที่ตั้งไว้ใน Avatar Compressor ของอวตารตัวนี้", "Texture 크기는 이 아바타의 Avatar Compressor 설정을 따랐습니다", "Texture 尺寸遵循此模型上 Avatar Compressor 的设置");
            Add("log.pbUnused", "Removed {0} PhysBones that moved nothing", "何も動かしていない PhysBone を {0} 個削除", "ลบ PhysBone ที่ไม่ได้ขยับอะไร {0} ตัว", "아무것도 움직이지 않는 PhysBone {0}개 제거", "移除了 {0} 个无效的 PhysBone");
            Add("log.colliders", "Removed {0} unused PhysBone Colliders", "未使用の PhysBone Collider を {0} 個削除", "ลบ PhysBone Collider ที่ไม่ได้ใช้ {0} ตัว", "쓰지 않는 PhysBone Collider {0}개 제거", "移除了 {0} 个未使用的 PhysBone Collider");
            Add("log.trim", "Removed {0} bones behind the tips of PhysBone chains", "PhysBone の先端より先にある余分なボーンを {0} 本削除", "ลบ Bone ส่วนเกินที่ปลายของ PhysBone {0} ตัว", "PhysBone 끝부분의 남는 Bone {0}개 제거", "移除了 PhysBone 末端多余的 {0} 个 Bone");
            Add("log.end", "Replaced {0} _end bones on {1} PhysBones", "{1} 個の PhysBone で _end ボーンを {0} 本置き換え", "แทนที่ Bone _end {0} ตัว บน PhysBone {1} ตัว", "PhysBone {1}개에서 _end Bone {0}개를 대체", "在 {1} 个 PhysBone 上替换了 {0} 个 _end Bone");
            Add("log.pbMerged", "Merged {0} PhysBones into {1}", "{0} 個の PhysBone を {1} 個に統合", "รวม PhysBone {0} ตัว เหลือ {1} ตัว", "PhysBone {0}개를 {1}개로 합침", "把 {0} 个 PhysBone 合并为 {1} 个");
            Add("log.pbGrab", "{0} more PhysBones have the same settings but can be grabbed, so they stayed separate (option \"Also merge PhysBones that can be grabbed\")", "設定が同じ PhysBone があと {0} 個ありますが、つかめるため統合していません（「つかめる PhysBone も統合」で統合できます）", "มี PhysBone อีก {0} ตัวที่ตั้งค่าเหมือนกัน แต่จับเล่นได้ จึงไม่ได้รวม (รวมได้ด้วยตัวเลือก \"รวม PhysBone ที่จับเล่นได้ด้วย\")", "설정이 같은 PhysBone이 {0}개 더 있지만 잡을 수 있어서 따로 두었습니다 (\"잡을 수 있는 PhysBone도 합치기\" 옵션)", "还有 {0} 个设置相同的 PhysBone，因为可以抓取所以没有合并（可用“同时合并可以抓取的 PhysBone”）");
            Add("log.pbHidden", "{0} PhysBones now stop while their clothes are hidden", "衣装を隠している間、{0} 個の PhysBone が止まるようになりました", "PhysBone {0} ตัวจะหยุดทำงานตอนที่ชุดถูกซ่อน", "PhysBone {0}개가 의상을 숨기는 동안 멈춥니다", "{0} 个 PhysBone 会在服装隐藏时停用");
            Add("log.bones", "Removed {0} unused bones", "未使用のボーンを {0} 本削除", "ลบ Bone ที่ไม่ได้ใช้ {0} ตัว", "쓰지 않는 Bone {0}개 제거", "移除了 {0} 个未使用的 Bone");
            Add("log.renderers", "Removed {0} renderers without a mesh or switched off for good", "メッシュがない、または常にオフのレンダラーを {0} 個削除", "ลบ Renderer ที่ไม่มี Mesh หรือปิดถาวร {0} ตัว", "Mesh가 없거나 항상 꺼져 있는 Renderer {0}개 제거", "移除了 {0} 个没有 Mesh 或始终关闭的 Renderer");
            Add("log.hidden", "Removed \"{0}\": it is switched off and nothing can switch it on", "「{0}」を削除：オフのままで、オンにする手段がありません", "ลบ \"{0}\" เพราะปิดอยู่และไม่มีอะไรเปิดได้", "\"{0}\" 제거: 꺼져 있고 켤 방법이 없음", "移除了“{0}”：已关闭且无法被打开");
            Add("log.empty", "Removed {0} empty objects", "空のオブジェクトを {0} 個削除", "ลบ Object ว่าง {0} ตัว", "빈 오브젝트 {0}개 제거", "移除了 {0} 个空物体");
            Add("log.boneSlots", "{0}: removed {1} bones it does not use from its list", "{0}：使っていないボーンを {1} 本リストから削除", "{0}: ลบ Bone ที่ Mesh ไม่ได้ใช้ออกจากรายการ {1} ตัว", "{0}: 쓰지 않는 Bone {1}개를 목록에서 제거", "{0}：从列表中移除了 {1} 个未使用的 Bone");
            Add("log.deadCurves", "Removed {0} animation curves for things the avatar does not have", "アバターに存在しない対象のアニメーションカーブを {0} 個削除", "ลบ Animation Curve ของสิ่งที่ไม่มีใน Avatar แล้ว {0} เส้น", "Avatar에 없는 대상의 Animation Curve {0}개 제거", "移除了 {0} 条目标不存在的 Animation Curve");
            Add("log.parameters", "Removed {0} FX parameters that nothing reads", "どこからも使われない FX パラメーターを {0} 個削除", "ลบ FX Parameter ที่ไม่มีอะไรใช้ {0} ตัว", "아무도 쓰지 않는 FX Parameter {0}개 제거", "移除了 {0} 个未使用的 FX Parameter");
            Add("log.uselessLayers", "Removed {0} FX layers without effect", "効果のない FX レイヤーを {0} 個削除", "ลบ FX Layer ที่ไม่มีผล {0} อัน", "효과 없는 FX Layer {0}개 제거", "移除了 {0} 个无效的 FX Layer");
            Add("log.toggleLayers", "Merged {0} toggle layers into one", "切り替え用の FX レイヤー {0} 個を1つに統合", "รวม Layer ของปุ่มเปิดปิด {0} อัน เหลืออันเดียว", "토글 Layer {0}개를 하나로 합침", "把 {0} 个开关 Layer 合并为一个");
            Add("log.replaced", "Did the work of {0}, which was switched off for this upload", "{0} をこのアップロードではオフにし、代わりに処理しました", "ทำงานแทน {0} ซึ่งปิดไว้สำหรับการอัปโหลดครั้งนี้", "이번 업로드에서 {0}을(를) 끄고 대신 처리함", "本次上传关闭了 {0}，由本工具代替处理");
            Add("log.fxOther", "FX layers were left to {0}, which already optimizes them on this avatar", "FX レイヤーは、このアバターですでに最適化を行う {0} に任せました", "ปล่อย FX Layer ให้ {0} ทำ เพราะตัวนั้นจัดการให้อวตารนี้อยู่แล้ว", "FX Layer는 이 아바타에서 이미 최적화하는 {0}에 맡겼습니다", "FX Layer 交给 {0} 处理，它已经在优化此模型");
            Add("log.fxOff", "FX layers stay as they are, because optimizing them is switched off in {0}", "{0} の設定で最適化がオフになっているため、FX レイヤーはそのままにしました", "FX Layer คงไว้ตามเดิม เพราะ {0} ปิดการจัดการส่วนนี้ไว้", "{0}에서 최적화가 꺼져 있어 FX Layer를 그대로 두었습니다", "FX Layer 保持不变，因为 {0} 中关闭了这项优化");

            Add("log.noGraphics", "The graphics card could not compare textures, so they were not packed or made smaller", "グラフィックカードでテクスチャを比較できなかったため、アトラス化と縮小は行いませんでした", "การ์ดจอเทียบภาพ Texture ไม่ได้ จึงไม่ได้รวมหรือย่อ Texture", "그래픽 카드로 Texture를 비교할 수 없어 묶거나 줄이지 않았습니다", "显卡无法对比 Texture，因此没有合并或缩小");
            Add("log.skipped", "Left out because it failed: {0} ({1})", "失敗したため省略：{0} ({1})", "ข้ามไปเพราะเกิดข้อผิดพลาด: {0} ({1})", "실패해서 건너뜀: {0} ({1})", "因失败而跳过：{0} ({1})");
            Add("log.adapted", "{0} textures of the clone were converted for this platform", "クローンのテクスチャ {0} 枚をこのプラットフォーム用に変換しました", "แปลง Texture ของโคลน {0} ไฟล์ให้ตรงกับ Platform นี้", "클론의 Texture {0}개를 이 플랫폼용으로 변환했습니다", "已将克隆体的 {0} 张 Texture 转换为此平台的格式");
            Add("log.issue.gap", "VRCFury will stop the upload: the Full Controller on {0} has no file for {1}", "VRCFury がアップロードを中止します：{0} の Full Controller に {1} のファイルがありません", "VRCFury จะหยุดการอัปโหลด: Full Controller บน {0} ไม่มีไฟล์ในช่อง {1}", "VRCFury가 업로드를 멈춥니다: {0}의 Full Controller에 {1} 파일이 없습니다", "VRCFury 会停止上传：{0} 上的 Full Controller 缺少 {1} 的文件");
            Add("log.issue.shapes", "{0}: the Blendshape Optimizer of VRCFury {1} can delete shapes that face tracking needs, and the upload then stops. Remove it", "{0}：VRCFury {1} の Blendshape Optimizer はフェイストラッキングに必要なシェイプを削除し、アップロードが止まることがあります。外してください", "{0}: Blendshape Optimizer ของ VRCFury {1} อาจลบ shape ที่ Face Tracking ต้องใช้ แล้วทำให้อัปโหลดหยุด ให้เอาออก", "{0}: VRCFury {1}의 Blendshape Optimizer가 페이스 트래킹에 필요한 셰이프를 지워 업로드가 멈출 수 있습니다. 제거하세요", "{0}：VRCFury {1} 的 Blendshape Optimizer 可能删除面部追踪需要的形态键，导致上传停止。请将其移除");

            // ---------------------------------------------------------------- why something was left alone

            Add("why.kept", "on your list of textures to leave as they are", "「そのまま残すテクスチャ」に入っています", "อยู่ในรายการ Texture ที่ให้คงเดิม", "그대로 둘 Texture 목록에 있음", "在“保持原样的 Texture”列表中");
            Add("why.excluded", "on your exclude list", "除外リストに入っています", "อยู่ในรายการยกเว้น", "제외 목록에 있음", "在排除列表中");
            Add("why.tool", "belongs to another tool, which needs its objects as they are", "他のツールのもので、そのツールがこのままの状態を必要とします", "เป็นของเครื่องมืออื่น ซึ่งต้องใช้ Object ของมันตามเดิม", "다른 도구의 오브젝트이며, 그 도구가 그대로 있어야 작동함", "属于其他工具，该工具需要这些物体保持原样");
            Add("why.particle", "belongs to particles, a trail or a line, not to a mesh", "メッシュではなく、パーティクルやトレイル、ラインのものです", "เป็นของ Particle, Trail หรือ Line ไม่ใช่ Mesh", "Mesh가 아니라 파티클, Trail 또는 Line에 쓰임", "属于粒子、Trail 或 Line，不是 Mesh");
            Add("why.unreadable", "turn on Read/Write in the import settings of this mesh", "このメッシュのインポート設定で Read/Write をオンにしてください", "ให้เปิด Read/Write ใน Import Settings ของ Mesh นี้", "이 Mesh의 Import Settings에서 Read/Write를 켜세요", "请在此 Mesh 的导入设置中开启 Read/Write");
            Add("why.format", "unusual mesh or material setup", "メッシュまたはマテリアルの構成が特殊です", "โครงสร้าง Mesh หรือ Material ไม่ปกติ", "Mesh 또는 Material 구성이 특이함", "Mesh 或 Material 的结构特殊");
            Add("why.children", "other objects depend on it", "他のオブジェクトが依存しています", "มี Object อื่นต้องพึ่งตัวนี้", "다른 오브젝트가 의존함", "其他物体依赖它");
            Add("why.component", "has other components on it", "他のコンポーネントが付いています", "มี Component อื่นอยู่บนตัวนี้", "다른 Component가 붙어 있음", "上面有其他组件");
            Add("why.toggle", "switched off in the scene", "シーンでオフになっています", "ปิดอยู่ในฉาก", "씬에서 꺼져 있음", "在场景中处于关闭状态");
            Add("why.animated", "controlled by a menu or animation", "メニューまたはアニメーションで制御されています", "มีเมนูหรือ Animation ควบคุมอยู่", "메뉴나 Animation이 제어함", "由菜单或 Animation 控制");
            Add("why.referenced", "used by another component", "他のコンポーネントが使用しています", "มี Component อื่นใช้อยู่", "다른 Component가 사용함", "被其他组件使用");
            Add("why.shader", "its shader does not allow merging", "シェーダーが結合に対応していません", "Shader นี้รวม Mesh ไม่ได้", "Shader가 합치기를 허용하지 않음", "其 Shader 不支持合并");
            Add("why.transparent", "see-through, merging would change the draw order", "半透明のため、結合すると描画順が変わります", "เป็นของโปร่งแสง ถ้ารวมลำดับการวาดจะเปลี่ยน", "반투명이라 합치면 그리는 순서가 바뀜", "半透明，合并会改变绘制顺序");
            Add("why.shaderUnknown", "this tool does not know the shader well enough to move its textures", "このツールが対応していないシェーダーのため、テクスチャを移動できません", "เครื่องมือยังไม่รู้จัก Shader นี้ดีพอที่จะย้าย Texture", "이 도구가 잘 모르는 Shader라 Texture를 옮길 수 없음", "本工具对此 Shader 了解不足，无法移动其 Texture");
            Add("why.shaderSpecial", "fur, glass or another special effect", "ファーやガラスなどの特殊な表現です", "เป็นขน แก้ว หรือเอฟเฟกต์พิเศษ", "털, 유리 같은 특수 효과", "毛发、玻璃等特殊效果");
            Add("why.uvEffect", "an effect depends on where the texture is", "テクスチャの位置に依存する効果があります", "มีเอฟเฟกต์ที่อิงกับตำแหน่งของ Texture", "Texture 위치에 의존하는 효과가 있음", "有效果依赖 Texture 的位置");
            Add("why.tooMuch", "this step needed far too much time or memory and was left out", "時間またはメモリを使いすぎたため、この処理を省きました", "ขั้นนี้ใช้เวลาหรือแรมมากเกินไป จึงข้ามไป", "이 단계는 시간이나 메모리를 너무 많이 써서 건너뜀", "此步骤耗时或占用内存过多，已跳过");
            Add("why.locked", "locked Poiyomi material, unlock it to pack its textures", "ロックされた Poiyomi マテリアルです。アトラス化するにはロックを解除してください", "Material ของ Poiyomi ถูก Lock ไว้ ให้ Unlock ก่อนถ้าอยากรวม Texture", "잠긴 Poiyomi Material입니다. Texture를 묶으려면 잠금을 해제하세요", "已锁定的 Poiyomi Material，解锁后才能合并 Texture");
            Add("why.slotsFixed", "a menu or component changes its material slots", "メニューまたはコンポーネントがマテリアルスロットを変更します", "มีเมนูหรือ Component ที่เปลี่ยน Material Slot ของตัวนี้", "메뉴나 Component가 Material Slot을 바꿈", "菜单或组件会更改它的 Material Slot");
            Add("why.animatedMaterial", "an animation or component uses this material", "アニメーションまたはコンポーネントがこのマテリアルを使います", "มี Animation หรือ Component ใช้ Material นี้", "Animation이나 Component가 이 Material을 사용함", "Animation 或组件使用此 Material");
            Add("why.tiling", "the texture repeats across the mesh", "テクスチャを繰り返して使っています", "Texture ถูกวางซ้ำหลายรอบบน Mesh", "Texture가 Mesh에서 반복됨", "Texture 在 Mesh 上重复平铺");
            Add("why.textureUnknown", "uses a texture this tool can not move", "このツールで移動できないテクスチャを使っています", "ใช้ Texture ที่เครื่องมือย้ายไม่ได้", "이 도구가 옮길 수 없는 Texture를 사용함", "使用了本工具无法移动的 Texture");
            Add("why.noMipmaps", "its texture has no mipmaps", "テクスチャにミップマップがありません", "Texture ไม่มี Mipmap", "Texture에 Mipmap이 없음", "Texture 没有 Mipmap");
            Add("why.textureSize", "its texture has an unusual size", "テクスチャのサイズが特殊です", "Texture มีขนาดไม่ปกติ", "Texture 크기가 특이함", "Texture 的尺寸特殊");
            Add("why.look", "it looked different afterwards, so it was taken back", "見た目が変わったため、取り消しました", "ภาพต่างจากเดิม จึงยกเลิกให้", "겉모습이 달라져서 취소함", "外观发生变化，已撤销");
        }
    }
}
