using System.Collections.Generic;
using System.Globalization;
using Poinpy.Core;
using Poinpy.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Màn "Xếp hạng &amp; Thành tựu" của Hub, 2 tab. Xếp hạng: top 10 run (điểm, biome, skin, ngày, thắng/thua), dòng của run vừa chơi được tô sáng
    /// + nhãn "Vừa chơi"; chân màn: độ cao / combo cao nhất. Thành tựu: danh sách (đã nhận xuống cuối, nhận được lên đầu), thanh tiến độ, nút Nhận
    /// (một giao dịch save, không nhận hai lần). Dòng được nhân bản từ mẫu lúc chạy nên sửa Achievements.csv không cần dựng lại scene.
    /// </summary>
    public class RankingScreen : MonoBehaviour
    {
        private static readonly string[] BiomeKeys = { "biome.garden", "biome.ice", "biome.lava" };
        private static readonly Color Won = new Color(0.45f, 0.9f, 0.55f);
        private static readonly Color Lost = new Color(1f, 0.55f, 0.55f);

        [SerializeField] private Button boardTab;
        [SerializeField] private Button achievementTab;
        [SerializeField] private GameObject achievementTabDot;
        [SerializeField] private GameObject boardPanel;
        [SerializeField] private GameObject achievementPanel;
        [SerializeField] private RectTransform boardContent;
        [SerializeField] private LeaderboardRowView boardTemplate;
        [SerializeField] private GameObject emptyLabel;
        [SerializeField] private GameObject fewRunsHint;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private RectTransform achievementContent;
        [SerializeField] private AchievementRowView achievementTemplate;

        private readonly List<LeaderboardRowView> boardRows = new List<LeaderboardRowView>();
        private readonly List<AchievementRowView> achievementRows = new List<AchievementRowView>();
        private bool wired;

        public bool BoardVisible => boardPanel != null && boardPanel.activeSelf;
        public bool AchievementsVisible => achievementPanel != null && achievementPanel.activeSelf;
        public IReadOnlyList<LeaderboardRowView> BoardRows => boardRows;
        public IReadOnlyList<AchievementRowView> AchievementRows => achievementRows;
        public bool EmptyVisible => emptyLabel != null && emptyLabel.activeSelf;
        public bool FewRunsHintVisible => fewRunsHint != null && fewRunsHint.activeSelf;
        public bool AchievementDotVisible => achievementTabDot != null && achievementTabDot.activeSelf;
        public Button BoardTab => boardTab;
        public Button AchievementTab => achievementTab;

        private void Wire()
        {
            if (wired) return;
            wired = true;
            boardTab.onClick.AddListener(() => ShowTab(false));
            achievementTab.onClick.AddListener(() => ShowTab(true));
            boardTemplate.gameObject.SetActive(false);
            achievementTemplate.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            Wire();
            ShowTab(false); // mở từ nút Xếp hạng → bảng xếp hạng trước (highlight run vừa chơi)
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed += Refresh;
            Localization.LanguageChanged += Refresh;
        }

        private void OnDisable()
        {
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed -= Refresh;
            Localization.LanguageChanged -= Refresh;
        }

        public void ShowTab(bool achievements)
        {
            Wire();
            boardPanel.SetActive(!achievements);
            achievementPanel.SetActive(achievements);
            Style(boardTab, !achievements);
            Style(achievementTab, achievements);
            Refresh();
        }

        private static void Style(Button tab, bool selected)
        {
            var element = tab.GetComponent<UiSkinElement>();
            // Chưa chọn = tím của kit (xám chỉ dành cho Disabled thật, tránh nhầm với nút bị khoá).
            element.ConfigureButton(selected ? UiButtonStyle.Orange : UiButtonStyle.Purple, UiButtonShape.Large);
            element.Apply(UiSkin.Current);
            var label = tab.GetComponentInChildren<TMP_Text>();
            if (label != null) label.color = Color.white;
        }

        public void Refresh()
        {
            var data = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            if (data == null) return;
            RefreshBoard(data);
            RefreshAchievements(data);
        }

        // ---------- Xếp hạng ----------

        private void RefreshBoard(SaveData data)
        {
            Clear(boardRows);
            var board = data.leaderboard ?? new List<LeaderboardEntry>();
            emptyLabel.SetActive(board.Count == 0);
            if (fewRunsHint != null) fewRunsHint.SetActive(board.Count > 0 && board.Count < LocalLeaderboard.MaxEntries);
            for (var i = 0; i < board.Count; i++)
            {
                var entry = board[i];
                var row = Instantiate(boardTemplate, boardContent);
                row.gameObject.SetActive(true);
                var latest = data.lastRunTicks != 0 && entry.dateTicks == data.lastRunTicks;
                row.Bind(i + 1, CoinFormat.Short(entry.score),
                    Localization.Format("rank.line", BiomeName(entry.biomeIndex), SkinName(entry.skinId), DateText(entry)),
                    Localization.Get(entry.won ? "rank.won" : "rank.lost"), entry.won ? Won : Lost, latest, Localization.Get("rank.latest"));
                boardRows.Add(row);
            }
            if (fewRunsHint != null) fewRunsHint.transform.SetAsLastSibling();
            var stats = data.stats ?? new PlayerStats();
            statsText.text = Localization.Format("rank.stats", Mathf.FloorToInt(stats.bestHeight + 1e-3f), stats.bestCombo);
        }

        private static string BiomeName(int index) => Localization.Get(BiomeKeys[Mathf.Clamp(index, 0, BiomeKeys.Length - 1)]);

        private static string SkinName(string skinId)
        {
            var skin = Bootstrap.SkinCatalog != null ? Bootstrap.SkinCatalog.Find(skinId) : null;
            return skin != null ? Localization.Get(skin.nameKey) : (skinId ?? string.Empty).Replace('_', ' ');
        }

        private static string DateText(LeaderboardEntry entry) =>
            entry.DateLocal.ToString(Localization.Language == SaveSettings.LanguageVi ? "dd/MM/yyyy" : "MMM d, yyyy", CultureInfo.InvariantCulture);

        // ---------- Thành tựu ----------

        private void RefreshAchievements(SaveData data)
        {
            Clear(achievementRows);
            var table = AchievementTable.Current;
            var legendary = LegendaryCheck();
            var ordered = new List<AchievementDef>(table.All);
            // List.Sort không ổn định → nhóm trước, phá hoà bằng thứ tự trong bảng CSV.
            var order = new Dictionary<string, int>();
            for (var i = 0; i < table.All.Count; i++) order[table.All[i].Id] = i;
            ordered.Sort((a, b) => Group(data, a) != Group(data, b) ? Group(data, a).CompareTo(Group(data, b)) : order[a.Id].CompareTo(order[b.Id]));

            foreach (var def in ordered)
            {
                var row = Instantiate(achievementTemplate, achievementContent);
                row.gameObject.SetActive(true);
                row.Bind(def.Id, Localization.Get(def.NameKey), Localization.Get(def.DescriptionKey),
                    AchievementTracker.Progress(def, data, null, legendary), def.Threshold, def.Reward,
                    AchievementTracker.IsUnlocked(data, def.Id), AchievementTracker.IsClaimed(data, def.Id), OnClaim);
                achievementRows.Add(row);
            }
            achievementTabDot.SetActive(AchievementTracker.ClaimableCount(data, table) > 0);
        }

        /// <summary>0 = nhận được (lên đầu), 1 = đang làm, 2 = đã nhận (xuống cuối).</summary>
        private static int Group(SaveData data, AchievementDef def) =>
            AchievementTracker.IsClaimed(data, def.Id) ? 2 : AchievementTracker.IsUnlocked(data, def.Id) ? 0 : 1;

        private static System.Func<string, bool> LegendaryCheck()
        {
            var balance = Bootstrap.Balance;
            return id => balance != null && balance.TryGetSkinRarity(id, out var rarity) && rarity == Rarity.Legendary;
        }

        private void OnClaim(string id)
        {
            var reward = AchievementService.Claim(id); // Changed → Refresh (xu top bar, dòng, chấm đỏ)
            if (reward <= 0) return;
            AudioManager.Play(SfxId.PurchaseSuccess);
            var hub = HubController.Current;
            if (hub != null && hub.Toast != null) hub.Toast.Show(Localization.Format("ach.claimed_toast", reward));
        }

        private static void Clear<T>(List<T> rows) where T : Component
        {
            foreach (var row in rows)
            {
                if (row == null) continue;
                row.gameObject.SetActive(false); // Destroy chỉ có hiệu lực cuối frame: ẩn ngay để layout không tính hai lần
                Destroy(row.gameObject);
            }
            rows.Clear();
        }
    }
}
