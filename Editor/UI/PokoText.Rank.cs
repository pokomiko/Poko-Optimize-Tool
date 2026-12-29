namespace PokoOptimizedTool
{
    internal static partial class PokoText
    {
        static void AddRank()
        {
            Add("tip.rank", "The rank that VRChat shows for this avatar, counted by the installed VRChat SDK. The worst category decides.\n\nIt is the avatar as it stands in the scene. Download size is only known after a build and is not included.", "VRChat で表示されるこのアバターのランクです。インストール済みの VRChat SDK が数えています。一番悪い項目がそのまま全体のランクになります。\n\nシーンにある今の状態の値です。ダウンロードサイズはビルド後にしか分からないため含みません。", "Rank ที่ VRChat จะแสดงของอวตารตัวนี้ นับโดย VRChat SDK ที่ติดตั้งอยู่ หมวดที่แย่ที่สุดเป็นตัวกำหนด Rank รวม\n\nเป็นค่าของอวตารตามที่อยู่ในฉากตอนนี้ ไม่รวม Download Size เพราะรู้ได้หลัง Build เท่านั้น", "VRChat이 이 아바타에 표시하는 등급입니다. 설치된 VRChat SDK가 계산합니다. 가장 나쁜 항목이 전체 등급이 됩니다.\n\n지금 씬에 있는 상태의 값입니다. 다운로드 크기는 빌드한 뒤에만 알 수 있어 포함하지 않습니다.", "VRChat 为这个模型显示的等级，由已安装的 VRChat SDK 统计。最差的一项决定整体等级。\n\n这是场景中当前状态的数值。下载大小只有构建后才知道，因此不包含在内。");
            Add("ui.rank.all", "All categories ({0})", "すべての項目 ({0})", "ทุกหมวด ({0})", "모든 항목 ({0})", "所有项目 ({0})");
            Add("ui.rank.steps", "Recommended for each rank", "各ランクの推奨値", "ค่าที่แนะนำของแต่ละ Rank", "등급별 권장 값", "各等级的推荐值");
            Add("ui.rank.nothing", "No category has this rank.", "このランクの項目はありません。", "ไม่มีหมวดไหนได้ Rank นี้", "이 등급인 항목이 없습니다.", "没有项目处于这个等级。");
            Add("ui.rank.note", "Avatar / recommended for Poor. The SDK also counts particles and other parts, so some numbers are higher than the ones above.", "アバターの値 / Poor の推奨値。SDK はパーティクルなども数えるため、上の数値より多い項目があります。", "ค่าของอวตาร / ค่าที่แนะนำของ Poor ทั้งนี้ SDK นับ Particle และส่วนอื่นด้วย บางตัวเลขจึงมากกว่าด้านบน", "아바타 값 / Poor 권장 값. SDK는 파티클 등도 세므로 위의 수치보다 큰 항목이 있습니다.", "模型的数值 / Poor 的推荐值。SDK 还会统计粒子等部分，因此有些数字比上面的大。");
        }
    }
}
