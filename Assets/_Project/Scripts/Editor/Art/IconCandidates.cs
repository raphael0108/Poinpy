using System.Collections.Generic;

namespace Poinpy.Editor.Art
{
    /// <summary>
    /// Danh sách ĐÁNH SỐ các sprite ứng viên cho icon buff + khiên. Số thứ tự cố định: 1–28 = <c>Items_Fruits</c> (hàng×7 + cột),
    /// 29–37 = <c>Extra_v1/Items</c>, 38–43 = <c>Extra_v1/More_Effects</c>. Chọn icon bằng cách sửa số trong <c>IconChoices.csv</c>.
    /// </summary>
    public static class IconCandidates
    {
        private static readonly string[] ExtraItems =
            { "01_apple", "02_grapes", "03_orange", "04_watermelon", "05_coin", "06_diamond", "07_star", "08_mystery_box", "09_potion" };

        private static readonly string[] MoreEffects =
            { "01_burst_gold", "02_crescent_blue", "03_arc_blue", "04_burst_orange", "05_heart_swirl", "06_portal_ring" };

        private static List<string> all;

        /// <summary>"thư mục/tên file (không .png)" tính từ <see cref="ArtPaths.ArtRoot"/>; chỉ số 0 ứng với số 1.</summary>
        public static IReadOnlyList<string> All => all ?? (all = Build());

        public static int Count => All.Count;

        public static bool IsValid(int number) => number >= 1 && number <= Count;

        public static string SourceOf(int number) => All[number - 1];

        public static string AssetPathOf(int number) => $"{ArtPaths.ArtRoot}/{SourceOf(number)}.png";

        /// <summary>Tên ngắn in lên contact sheet, ví dụ "12 R2_C5".</summary>
        public static string Label(int number)
        {
            var source = SourceOf(number);
            var name = source.Substring(source.LastIndexOf('/') + 1);
            return $"{number:00} {name.Replace("ITM_", string.Empty)}";
        }

        private static List<string> Build()
        {
            var list = new List<string>();
            for (var r = 1; r <= 4; r++)
            for (var c = 1; c <= 7; c++)
                list.Add($"Items_Fruits/ITM_R{r}_C{c}");
            foreach (var name in ExtraItems) list.Add("Extra_v1/Items/" + name);
            foreach (var name in MoreEffects) list.Add("Extra_v1/More_Effects/" + name);
            return list;
        }
    }
}
