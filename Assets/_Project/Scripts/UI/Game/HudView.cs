using System;
using Poinpy.Core;
using Poinpy.Run;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>HUD ải: điểm, coin, hệ số combo (chỉ khi &gt; 1), lượt phóng còn lại, nút tạm dừng. Nghe <see cref="GameEvents"/>.</summary>
    public class HudView : MonoBehaviour
    {
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text coinsText;
        [Tooltip("Icon xu trên HUD: đích của coin bay (CoinFlyLayer) và nảy khi coin tới.")]
        [SerializeField] private Image coinIcon;
        [SerializeField] private TMP_Text comboText;
        [Tooltip("Nền đục sau chữ combo; bật/tắt cùng chữ.")]
        [SerializeField] private GameObject comboBackdrop;
        [SerializeField] private TMP_Text launchesText;
        [SerializeField] private TMP_Text stageLabelText;
        [Tooltip("Đồng hồ Speed Rush mm:ss; ẩn ở ải khác.")]
        [SerializeField] private TMP_Text timerText;
        [Tooltip("Khung Pill của đồng hồ (cha của timerText).")]
        [SerializeField] private Image timerPlate;
        [Tooltip("Lớp nền đỏ đậm phủ lên Pill (dưới chữ số); bật/tắt theo nhịp nhấp nháy khi cảnh báo.")]
        [SerializeField] private Image timerWarnFill;
        [Tooltip("Viền đỏ của khung đồng hồ (Outline trên timerPlate); sáng/dịu theo nhịp nhấp nháy.")]
        [SerializeField] private Outline timerWarnBorder;
        [SerializeField] private BiomeCatalog catalog;
        [SerializeField] private Button pauseButton;
        [Tooltip("Hàng icon buff roguelike (HorizontalLayoutGroup). Mỗi buff = một bản sao của buffChipTemplate.")]
        [SerializeField] private RectTransform buffRow;
        [Tooltip("Mẫu icon buff: gốc = Image nền, con 'Icon' (Image) và 'Count' (TMP_Text). Tắt sẵn trong scene.")]
        [SerializeField] private GameObject buffChipTemplate;
        [Tooltip("Mục khiên Legendary, con ĐẦU của buffRow (cùng kiểu icon + xN). Chỉ hiện khi còn khiên.")]
        [SerializeField] private GameObject shieldChip;

        // Cảnh báo đồng hồ (số liệu ở FeelConfig): chữ số đỏ + "đập" phóng to mỗi giây; khung = nền đỏ đậm + viền đỏ nhấp nháy.
        private const float SpentChipAlpha = 0.35f;
        private const float BorderDimAlpha = 0.35f;

        private bool timerWarning;
        private float timerRemaining;
        private float pulseElapsed = float.MaxValue;
        private bool pulseUrgent;
        private Color timerNormalColor = Color.white;
        private string stageLabelKey;
        private bool hasStage;
        private int stageIndex;
        private int stageTotal;
        private int stageBiome;
        private float comboMultiplier = 1f;

        private float coinPunchElapsed = float.MaxValue;
        private readonly CoinRollup coinRoll = new CoinRollup();

        /// <summary>Số xu đang hiển thị (đếm lên dần sau khi coin bay tới) và số xu thật.</summary>
        public int ShownCoins => coinRoll.Shown;
        public int TargetCoins => coinRoll.Target;

        public event Action PauseClicked;

        /// <summary>Icon xu (đích coin bay); null nếu scene chưa dựng lại UI.</summary>
        public Image CoinIcon => coinIcon;

        /// <summary>Icon xu nảy (coin vừa bay tới).</summary>
        public void PunchCoinIcon() => coinPunchElapsed = 0f;

        private void Awake()
        {
            if (pauseButton != null) pauseButton.onClick.AddListener(() => PauseClicked?.Invoke());
            if (timerText != null) timerNormalColor = timerText.color;
            SetCombo(1f);
            SetTimerVisible(false);
        }

        private void Update()
        {
            UpdateCoinPunch();
            UpdateCoinRoll();
            if (!timerWarning) return;
            // Theo thời gian thật (vẫn chạy khi Pause).
            var feel = FeelConfig.Current;
            var urgent = TimerWarningRules.IsUrgent(timerRemaining, feel.timerUrgentSeconds);
            var on = TimerWarningRules.BlinkOn(Time.unscaledTime, urgent ? feel.timerUrgentBlinkHz : feel.timerBlinkHz);
            if (timerWarnFill != null)
            {
                timerWarnFill.color = feel.timerWarnFillColor;
                timerWarnFill.enabled = on;
            }
            if (timerWarnBorder != null)
            {
                var border = feel.timerWarnBorderColor;
                if (!on) border.a *= BorderDimAlpha;
                timerWarnBorder.effectColor = border;
                timerWarnBorder.effectDistance = Vector2.one * feel.timerWarnBorderSize;
            }

            if (timerText == null) return;
            pulseElapsed += Time.unscaledDeltaTime;
            var peak = pulseUrgent ? feel.timerUrgentPulseScale : feel.timerPulseScale;
            var seconds = pulseUrgent ? feel.timerUrgentPulseSeconds : feel.timerPulseSeconds;
            timerText.rectTransform.localScale = Vector3.one * TimerWarningRules.PulseScale(pulseElapsed, seconds, peak);
        }

        private void UpdateCoinPunch()
        {
            if (coinIcon == null || coinPunchElapsed == float.MaxValue) return;
            var feel = FeelConfig.Current;
            coinPunchElapsed += Time.unscaledDeltaTime;
            var seconds = Mathf.Max(0.01f, feel.coinIconPunchSeconds);
            var t = Mathf.Clamp01(coinPunchElapsed / seconds);
            var scale = Mathf.Lerp(feel.coinIconPunch, 1f, t);
            coinIcon.rectTransform.localScale = Vector3.one * scale;
            if (t >= 1f) coinPunchElapsed = float.MaxValue;
        }

        /// <summary>Tắt mọi hiệu ứng cảnh báo: chữ số về màu/cỡ thường, khung về Pill tối.</summary>
        private void ClearTimerWarning()
        {
            pulseElapsed = float.MaxValue;
            if (timerWarnFill != null) timerWarnFill.enabled = false;
            if (timerWarnBorder != null) timerWarnBorder.enabled = false;
            if (timerText == null) return;
            timerText.color = timerNormalColor;
            timerText.rectTransform.localScale = Vector3.one;
        }

        private void SetTimerVisible(bool visible)
        {
            if (timerPlate != null) timerPlate.gameObject.SetActive(visible);
            else if (timerText != null) timerText.gameObject.SetActive(visible);
        }

        private void OnEnable()
        {
            GameEvents.ScoreChanged += OnScore;
            GameEvents.StageCoinsChanged += OnCoins;
            GameEvents.ComboChanged += OnCombo;
            GameEvents.LaunchChargesChanged += OnCharges;
            GameEvents.StageStarted += OnStageStarted;
            Localization.LanguageChanged += OnLanguageChanged;
            GameEvents.StageTimerChanged += OnTimer;
            GameEvents.BuffsChanged += OnBuffs;
            GameEvents.ShieldsChanged += OnShields;
        }

        private void OnShields(int remaining, int max)
        {
            if (shieldChip == null) return;
            // Hết khiên (hoặc skin không có khiên) → ẩn hẳn; layout của buffRow tự dồn lại.
            shieldChip.SetActive(max > 0 && remaining > 0);
            var count = shieldChip.transform.Find("Count");
            if (count != null) count.GetComponent<TMP_Text>().text = "x" + remaining;
        }

        private void OnBuffs(System.Collections.Generic.IReadOnlyList<BuffChip> chips)
        {
            if (buffRow == null || buffChipTemplate == null) return;
            for (var i = buffRow.childCount - 1; i >= 0; i--)
            {
                var child = buffRow.GetChild(i).gameObject;
                if (child != buffChipTemplate && child != shieldChip) Destroy(child);
            }
            foreach (var chip in chips)
            {
                var go = Instantiate(buffChipTemplate, buffRow);
                go.name = "BuffChip";
                go.SetActive(true);
                var icon = go.transform.Find("Icon").GetComponent<Image>();
                icon.sprite = chip.Icon;
                icon.enabled = chip.Icon != null;
                var count = go.transform.Find("Count").GetComponent<TMP_Text>();
                count.text = chip.Count > 1 ? "x" + chip.Count : string.Empty;
                if (chip.Spent)
                {
                    var plate = go.GetComponent<Image>();
                    plate.color = WithAlpha(plate.color, SpentChipAlpha);
                    icon.color = WithAlpha(icon.color, SpentChipAlpha);
                }
            }
        }

        private static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        private void OnDisable()
        {
            GameEvents.ScoreChanged -= OnScore;
            GameEvents.StageCoinsChanged -= OnCoins;
            GameEvents.ComboChanged -= OnCombo;
            GameEvents.LaunchChargesChanged -= OnCharges;
            GameEvents.StageStarted -= OnStageStarted;
            Localization.LanguageChanged -= OnLanguageChanged;
            GameEvents.StageTimerChanged -= OnTimer;
            GameEvents.BuffsChanged -= OnBuffs;
            GameEvents.ShieldsChanged -= OnShields;
        }

        /// <summary>Tutorial không có menu Tạm dừng: ẩn nút.</summary>
        public void SetPauseVisible(bool visible)
        {
            if (pauseButton != null) pauseButton.gameObject.SetActive(visible);
        }

        public void SetInteractable(bool value)
        {
            if (pauseButton != null) pauseButton.interactable = value;
        }

        private void OnScore(int score) => scoreText.text = score.ToString();

        private void OnCoins(int coins)
        {
            // Có icon đích (coin bay) → số đếm lên SAU khi coin tới; không có (scene cũ/Tutorial không coin bay) → cộng ngay.
            var feel = FeelConfig.Current;
            coinRoll.Set(coins, coinIcon != null ? feel.coinRollDelaySeconds : -1f, feel.coinRollSeconds);
            coinsText.text = CoinFormat.Short(coinRoll.Shown);
        }

        private void UpdateCoinRoll()
        {
            if (coinsText == null || !coinRoll.Step(Time.unscaledDeltaTime)) return;
            coinsText.text = CoinFormat.Short(coinRoll.Shown);
        }

        private void OnCombo(int count, float multiplier) => SetCombo(multiplier);

        private void OnCharges(int remaining, int max) => launchesText.text = $"{remaining}/{max}";

        private void OnTimer(float remainingSeconds, bool warning)
        {
            if (timerText == null) return;
            var visible = remainingSeconds >= 0f;
            SetTimerVisible(visible);
            var wasWarning = timerWarning;
            timerWarning = visible && warning;
            timerRemaining = remainingSeconds;
            if (!visible)
            {
                if (wasWarning) ClearTimerWarning();
                return;
            }
            timerText.text = StageTimer.Format(remainingSeconds);
            if (!timerWarning)
            {
                if (wasWarning) ClearTimerWarning();
                return;
            }

            // Mỗi lần số giây đổi (sự kiện này) = một nhịp đập; khẩn cấp (≤ 3s) đập mạnh/nhanh hơn.
            if (timerWarnBorder != null) timerWarnBorder.enabled = true;
            timerText.color = FeelConfig.Current.timerWarnTextColor;
            pulseUrgent = TimerWarningRules.IsUrgent(remainingSeconds, FeelConfig.Current.timerUrgentSeconds);
            pulseElapsed = 0f;
        }

        /// <summary>Tutorial: nhãn ải cố định theo khoá chuỗi (vd. "Hướng dẫn") thay vì "Khu Vườn – Ải n/m". null = về nhãn ải thường.</summary>
        public void SetStageLabelKey(string key)
        {
            stageLabelKey = key;
            ApplyStageLabelOverride();
        }

        private void ApplyStageLabelOverride()
        {
            if (stageLabelText != null && !string.IsNullOrEmpty(stageLabelKey)) stageLabelText.text = Localization.Get(stageLabelKey);
        }

        /// <summary>Đổi ngôn ngữ trong trận (Tạm dừng → Cài đặt): nhãn ải và combo là chuỗi ghép bằng code nên phải dựng lại ngay.</summary>
        private void OnLanguageChanged()
        {
            if (!string.IsNullOrEmpty(stageLabelKey)) ApplyStageLabelOverride();
            else if (hasStage) ShowStageLabel();
            SetCombo(comboMultiplier);
        }

        private void OnStageStarted(int index, int total, StageType type, int biome)
        {
            hasStage = true;
            stageIndex = index;
            stageTotal = total;
            stageBiome = biome;
            if (stageLabelText == null) return;
            if (!string.IsNullOrEmpty(stageLabelKey))
            {
                ApplyStageLabelOverride();
                return;
            }
            ShowStageLabel();
        }

        private void ShowStageLabel()
        {
            if (stageLabelText == null) return;
            var biomeConfig = catalog != null ? catalog.Get(stageBiome) : null;
            var biomeName = biomeConfig != null ? Localization.Get(biomeConfig.nameKey) : string.Empty;
            stageLabelText.text = Localization.Format("hud.stage_label", biomeName, stageIndex + 1, stageTotal);
        }

        private void SetCombo(float multiplier)
        {
            comboMultiplier = multiplier;
            if (comboText == null) return;
            var visible = multiplier > 1f;
            comboText.gameObject.SetActive(visible);
            if (comboBackdrop != null) comboBackdrop.SetActive(visible);
            if (visible) comboText.text = Localization.Format("hud.combo", multiplier.ToString("0.0#"));
        }
    }
}
