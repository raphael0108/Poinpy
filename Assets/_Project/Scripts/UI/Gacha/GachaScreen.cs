using System;
using System.Collections;
using Poinpy.Core;
using Poinpy.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Màn Gacha (x1): bấm quay → save ghi NGAY (TryGachaPull) → máy Shake → Spin → thẻ úp dâng sáng theo độ hiếm → chạm lật
    /// (Reveal 10 frame + tấm tên) → "MỚI!" / "Trùng +250 xu" → OK (hoặc "Trang bị ngay" cho skin mới). Bỏ qua nhảy thẳng tới kết quả.
    /// Trong lúc chạy: nút quay ẩn, Back bị khoá. x10: máy → lưới 10 thẻ úp → chạm lật lần lượt (Legendary lật cuối) hoặc "Lật hết"
    /// → mỗi ô hiện MỚI!/+hoàn, chân lưới hiện tổng kết. Số xu trên top bar và thanh pity chỉ cập nhật SAU khi lật (kể cả Bỏ qua).
    /// </summary>
    public class GachaScreen : MonoBehaviour
    {
        public enum Phase { Idle, Machine, Glow, WaitTap, Revealing, Result }

        private const float CardPopSeconds = 0.25f;
        private const float EpicShakeDegrees = 3f;
        private const float LegendaryShakeDegrees = 5f;

        [SerializeField] private GachaMachineView machine;
        [SerializeField] private GachaCardView card;
        [SerializeField] private GachaResultGrid grid;
        [SerializeField] private Button flipAllButton;
        [SerializeField] private LegendaryFx legendaryFx;
        [SerializeField] private PityBar pityBar;
        [SerializeField] private GachaPullButton pull1;
        [SerializeField] private GachaPullButton pull10;
        [SerializeField] private Button rateButton;
        [SerializeField] private RateTablePopup rateTable;
        [SerializeField] private Button backButton;
        [SerializeField] private GameObject pullGroup;
        [SerializeField] private GameObject skipGroup;
        [SerializeField] private GameObject resultGroup;
        [SerializeField] private Button skipButton;
        [SerializeField] private Button equipNowButton;
        [SerializeField] private Button okButton;
        [SerializeField] private TMP_Text resultLabel;
        [SerializeField] private TMP_Text tapPrompt;
        [Header("Dự phòng khi mở thẳng scene Hub (không qua Boot)")]
        [SerializeField] private GameBalance balance;
        [SerializeField] private SkinCatalog catalog;
        [SerializeField] private RarityTheme theme;

        private static readonly Color NewColor = new Color(1f, 0.85f, 0.2f, 1f);
        private static readonly Color DuplicateColor = new Color(0.75f, 0.9f, 1f, 1f);

        private GachaService service;
        private GachaConfig config;
        private bool wired;
        private bool skipRequested;
        private bool tapped;
        private bool gridTapped;
        private bool flipAllRequested;
        private bool committing;      // đang ghi save: SaveSystem.Changed bắn ra nhưng chưa được lộ pity mới
        private string equipSkinId;   // skin mà nút "Trang bị ngay" sẽ mặc (null = không có skin mới)
        private Coroutine running;

        public Phase Current { get; private set; } = Phase.Idle;
        public bool IsBusy => Current != Phase.Idle;
        public GachaReport LastReport { get; private set; }
        public bool ResultVisible => resultGroup.activeSelf;
        public bool EquipNowVisible => equipNowButton.gameObject.activeSelf;
        public string ResultLabel => resultLabel.text;
        public string SummaryLabel => grid.FooterText;
        public GachaResultGrid Grid => grid;
        public bool FlipAllVisible => flipAllButton.gameObject.activeInHierarchy;
        public bool RateButtonVisible => rateButton.gameObject.activeSelf;
        public bool LegendaryFxTitleVisible => legendaryFx.TitleVisible;
        public GachaMachineView Machine => machine;
        public GachaCardView Card => card;
        public PityBar Pity => pityBar;
        public GachaPullButton Pull1 => pull1;
        public GachaPullButton Pull10 => pull10;

        private GameBalance Balance => Bootstrap.Balance != null ? Bootstrap.Balance : balance;
        private SkinCatalog Catalog => Bootstrap.SkinCatalog != null ? Bootstrap.SkinCatalog : catalog;

        /// <summary>Tiêm GachaService có RNG cố định (test); mặc định dùng RNG theo thời gian.</summary>
        public void UseService(GachaService value) => service = value;

        private void Wire()
        {
            if (wired) return;
            wired = true;
            pull1.Clicked += OnPull1;
            pull10.Clicked += OnPull10;
            rateButton.onClick.AddListener(OpenRates);
            skipButton.onClick.AddListener(() => skipRequested = true);
            card.Tapped += () => tapped = true;
            flipAllButton.onClick.AddListener(() => flipAllRequested = true);
            foreach (var cell in grid.Cells) cell.Tapped += () => gridTapped = true;
            okButton.onClick.AddListener(Close);
            equipNowButton.onClick.AddListener(EquipNow);
        }

        private void OnEnable()
        {
            Wire();
            ResetView();
            RefreshControls();
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed += RefreshControls;
        }

        private void OnDisable()
        {
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed -= RefreshControls;
            if (running != null) StopCoroutine(running);
            running = null;
            SetTopBarFrozen(false);
            SetBackLocked(false);
            Current = Phase.Idle;
        }

        // ---------- Điều khiển ----------

        /// <summary>Làm tươi nút quay (mờ khi thiếu xu) và thanh pity. Không đụng pity trong lúc đang chạy (tránh lộ kết quả).</summary>
        public void RefreshControls()
        {
            var b = Balance;
            var data = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            if (b == null || data == null) return;
            var cfg = Config(b);
            pull1.SetCost(cfg.Cost(GachaKind.Single), data.coins >= cfg.Cost(GachaKind.Single));
            pull10.SetCost(cfg.Cost(GachaKind.Ten), data.coins >= cfg.Cost(GachaKind.Ten));
            pull1.SetInteractable(!IsBusy);
            pull10.SetInteractable(!IsBusy);
            if (!IsBusy && !committing) pityBar.Refresh(data.gachaPity, cfg.PityPulls);
        }

        private GachaConfig Config(GameBalance b) => config ?? (config = GachaConfig.FromBalance(b));

        private void OnPull10()
        {
            if (IsBusy) return;
            TryStart(GachaKind.Ten);
        }

        private void OpenRates()
        {
            if (IsBusy || Balance == null || Catalog == null) return;
            rateTable.Show(Balance, Catalog, theme);
        }

        private void OnPull1()
        {
            if (IsBusy) return;
            TryStart(GachaKind.Single);
        }

        /// <summary>Quay một lượt. Trả về false (không đổi gì) nếu đang bận, thiếu xu hoặc thiếu dữ liệu.</summary>
        public bool TryStart(GachaKind kind)
        {
            var save = SaveSystem.Instance;
            var b = Balance;
            var skins = Catalog;
            if (IsBusy || save == null || b == null || skins == null) return false;
            var svc = service ?? (service = new GachaService(Config(b), skins.IdsByRarity(),
                new SeededRandom(Environment.TickCount ^ Guid.NewGuid().GetHashCode())));
            if (!svc.CanAfford(save.Data, kind))
            {
                RefreshControls();
                AudioManager.Play(SfxId.NotEnoughCoins);
                HubController.Current?.Toast.Show(Localization.Format("shop.not_enough", CoinFormat.Short(Config(b).Cost(kind) - save.Data.coins)));
                return false;
            }

            SetTopBarFrozen(true); // giữ số xu trên top bar tới lúc lật, tránh lộ kết quả qua tiền hoàn
            committing = true;     // SaveSystem.Changed bắn trong lúc ghi: không cho thanh pity đọc giá trị mới
            GachaReport report;
            bool ok;
            try { ok = save.TryGachaPull(svc, kind, out report); }
            finally { committing = false; }
            if (!ok)
            {
                SetTopBarFrozen(false);
                return false;
            }
            LastReport = report;
            SetBusy(Phase.Machine);
            running = StartCoroutine(kind == GachaKind.Ten ? RunTen(report) : Run(report));
            return true;
        }

        private void Close()
        {
            if (Current != Phase.Result) return;
            ResetView();
            RefreshControls();
        }

        private void EquipNow()
        {
            var save = SaveSystem.Instance;
            if (save == null || string.IsNullOrEmpty(equipSkinId)) return;
            if (save.TryEquipSkin(Catalog, equipSkinId))
            {
                equipNowButton.gameObject.SetActive(false);
                HubController.Current?.Toast.ShowKey("wardrobe.equipped");
            }
        }

        // ---------- Chuỗi hoạt cảnh ----------

        private IEnumerator Run(GachaReport report)
        {
            var pull = report.Pulls[0];
            var skin = Catalog.Find(pull.SkinId);
            var style = theme != null ? theme.Get(pull.Rarity) : null;
            skipRequested = false;
            tapped = false;

            // 1) Máy: Shake → Spin.
            yield return RunMachine();

            // 2) Thẻ úp hiện ra, dâng sáng theo độ hiếm.
            machine.gameObject.SetActive(false);
            Current = Phase.Glow;
            card.ShowBack(style);
            var legendary = pull.Rarity == Rarity.Legendary;
            if (legendary) legendaryFx.BeginBuild();
            if (!skipRequested)
            {
                var t = 0f;
                var build = Mathf.Max(0.05f, style != null ? style.glowBuildSeconds : 0.5f);
                var shake = pull.Rarity == Rarity.Epic ? EpicShakeDegrees : legendary ? LegendaryShakeDegrees : 0f;
                while (t < build + CardPopSeconds && !skipRequested)
                {
                    t += Time.unscaledDeltaTime;
                    card.transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(t / CardPopSeconds));
                    card.SetGlow(Mathf.Clamp01(t / build), shake);
                    yield return null;
                }
            }
            card.transform.localScale = Vector3.one;
            card.SetGlow(1f, 0f);

            // 3) Chờ chạm lật (Bỏ qua = lật luôn).
            if (!skipRequested)
            {
                Current = Phase.WaitTap;
                SetTapPrompt(true);
                card.SetTapEnabled(true);
                while (!tapped && !skipRequested) yield return null;
                card.SetTapEnabled(false);
                SetTapPrompt(false);
            }

            // 4) Lật.
            Current = Phase.Revealing;
            skipGroup.SetActive(false);
            var instant = skipRequested;
            if (legendary) legendaryFx.Burst(instant);
            AudioManager.Play(SfxCatalog.GachaFlip(pull.Rarity));
            var rarityName = Localization.Get(style != null ? style.nameKey : "rarity." + pull.Rarity.ToString().ToLowerInvariant());
            yield return card.Reveal(skin != null ? skin.revealFrames : null, skin != null ? skin.revealFps : 12f,
                skin != null ? Localization.Get(skin.nameKey) : pull.SkinId, rarityName, instant);

            // 5) Kết quả.
            SetTopBarFrozen(false);
            resultLabel.text = pull.IsNew ? Localization.Get("gacha.new") : Localization.Format("gacha.dup_refund", CoinFormat.Short(pull.Refund));
            resultLabel.color = pull.IsNew ? NewColor : DuplicateColor;
            var data = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            if (data != null) pityBar.Refresh(data.gachaPity, Config(Balance).PityPulls);
            equipSkinId = pull.IsNew ? pull.SkinId : null;
            equipNowButton.gameObject.SetActive(pull.IsNew);
            Current = Phase.Result;
            resultGroup.SetActive(true);
            running = null;
        }

        private IEnumerator RunMachine()
        {
            machine.SetState(GachaMachineView.State.Shake);
            AudioManager.Play(SfxId.GachaShake);
            yield return WaitOrSkip(theme != null ? theme.machineShakeSeconds : 0.6f);
            if (!skipRequested)
            {
                machine.SetState(GachaMachineView.State.Spin);
                AudioManager.Play(SfxId.GachaSpin);
                yield return WaitOrSkip(theme != null ? theme.machineSpinSeconds : 0.8f);
            }
        }

        /// <summary>x10: máy → lưới 10 thẻ úp → lật theo thứ tự (Legendary cuối) → tổng kết.</summary>
        private IEnumerator RunTen(GachaReport report)
        {
            var pulls = report.Pulls;
            skipRequested = false;
            flipAllRequested = false;
            gridTapped = false;
            yield return RunMachine();

            machine.gameObject.SetActive(false);
            Current = Phase.Glow;
            grid.Show(report, theme);
            yield return grid.PopIn(skipRequested);

            var order = GachaResultGrid.FlipOrder(pulls);
            var next = 0;
            if (!skipRequested)
            {
                Current = Phase.WaitTap;
                skipButton.gameObject.SetActive(false);
                flipAllButton.gameObject.SetActive(true);
                grid.SetFooter(Localization.Get("gacha.tap_to_flip"));
                grid.SetTapEnabled(true);
                grid.Highlight(order.Length > 0 ? order[0] : -1);
                while (next < order.Length && !skipRequested && !flipAllRequested)
                {
                    if (gridTapped)
                    {
                        gridTapped = false;
                        FlipCell(report, order[next++], false);
                        grid.Highlight(next < order.Length ? order[next] : -1);
                    }
                    yield return null;
                }
            }

            Current = Phase.Revealing;
            skipGroup.SetActive(false);
            grid.SetTapEnabled(false);
            grid.Highlight(-1);
            grid.SetFooter(string.Empty);
            var instant = skipRequested;
            var interval = theme != null ? theme.gridFlipInterval : 0.12f;
            for (; next < order.Length; next++)
            {
                FlipCell(report, order[next], instant);
                if (!instant) yield return WaitOrSkip(interval);
            }
            while (!grid.AllRevealed) yield return null;
            if (!instant && HasLegendary(pulls)) yield return WaitOrSkip(1.3f); // cho cú nổ Legendary diễn hết
            legendaryFx.Settle();

            // Kết quả: tổng kết ở chân lưới, pity/xu cập nhật sau lật.
            SetTopBarFrozen(false);
            resultLabel.text = string.Empty;
            grid.SetFooter(SummaryText(report));
            var data = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            if (data != null) pityBar.Refresh(data.gachaPity, Config(Balance).PityPulls);
            var best = GachaResultGrid.BestNewIndex(pulls);
            equipSkinId = best >= 0 ? pulls[best].SkinId : null;
            equipNowButton.gameObject.SetActive(best >= 0);
            Current = Phase.Result;
            resultGroup.SetActive(true);
            running = null;
        }

        private void FlipCell(GachaReport report, int index, bool instant)
        {
            var pull = report.Pulls[index];
            var skin = Catalog.Find(pull.SkinId);
            var style = theme != null ? theme.Get(pull.Rarity) : null;
            var rarityName = Localization.Get(style != null ? style.nameKey : "rarity." + pull.Rarity.ToString().ToLowerInvariant());
            if (pull.Rarity == Rarity.Legendary && !instant) legendaryFx.Burst(false);
            AudioManager.Play(SfxCatalog.GachaFlip(pull.Rarity));
            StartCoroutine(grid.Cells[index].Flip(skin != null ? skin.revealFrames : null, skin != null ? skin.revealFps : 12f,
                skin != null ? Localization.Get(skin.nameKey) : pull.SkinId, rarityName, instant));
        }

        private static bool HasLegendary(System.Collections.Generic.IReadOnlyList<GachaPull> pulls)
        {
            for (var i = 0; i < pulls.Count; i++)
                if (pulls[i].Rarity == Rarity.Legendary) return true;
            return false;
        }

        private static string SummaryText(GachaReport report)
        {
            var parts = new System.Collections.Generic.List<string>(2);
            var fresh = GachaResultGrid.CountNew(report.Pulls);
            if (fresh > 0) parts.Add(Localization.Format("gacha.new_count", fresh));
            if (report.TotalRefund > 0) parts.Add(Localization.Format("gacha.total_refund", CoinFormat.Short(report.TotalRefund)));
            return string.Join("  ·  ", parts);
        }

        private IEnumerator WaitOrSkip(float seconds)
        {
            var t = 0f;
            while (t < seconds && !skipRequested)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // ---------- Trạng thái hiển thị ----------

        private void SetBusy(Phase phase)
        {
            Current = phase;
            SetBackLocked(true);
            pullGroup.SetActive(false);
            resultGroup.SetActive(false);
            skipGroup.SetActive(true);
            skipButton.gameObject.SetActive(true);
            flipAllButton.gameObject.SetActive(false);
            rateButton.gameObject.SetActive(false);
            machine.gameObject.SetActive(true);
            card.Hide();
            grid.Hide();
            legendaryFx.Stop();
            SetTapPrompt(false);
            resultLabel.text = string.Empty;
            equipSkinId = null;
            pull1.SetInteractable(false);
            pull10.SetInteractable(false);
        }

        private void ResetView()
        {
            if (running != null) StopCoroutine(running);
            running = null;
            Current = Phase.Idle;
            skipRequested = false;
            tapped = false;
            gridTapped = false;
            flipAllRequested = false;
            card.Hide();
            grid.Hide();
            legendaryFx.Stop();
            rateButton.gameObject.SetActive(true);
            machine.gameObject.SetActive(true);
            machine.SetState(GachaMachineView.State.Idle);
            pullGroup.SetActive(true);
            skipGroup.SetActive(false);
            resultGroup.SetActive(false);
            SetTapPrompt(false);
            resultLabel.text = string.Empty;
            SetTopBarFrozen(false);
            SetBackLocked(false);
        }

        private void SetTapPrompt(bool visible)
        {
            tapPrompt.gameObject.SetActive(visible);
            if (visible) tapPrompt.text = Localization.Get("gacha.tap_to_flip");
        }

        private void SetBackLocked(bool locked)
        {
            if (backButton != null) backButton.interactable = !locked;
            var hub = HubController.Current;
            if (hub != null) hub.BackLocked = locked;
        }

        private static void SetTopBarFrozen(bool frozen)
        {
            var hub = HubController.Current;
            if (hub != null && hub.TopBar != null) hub.TopBar.Frozen = frozen;
        }
    }
}
