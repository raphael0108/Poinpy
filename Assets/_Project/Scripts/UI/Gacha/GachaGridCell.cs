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
    /// Một ô trong lưới x10: thẻ úp (Card_Back lặp) → lật 10 frame Reveal → tấm tên đè chữ vẽ sẵn → bên phải hiện độ hiếm
    /// và nhãn "MỚI!" / "+225". Quầng sáng tròn và nảy theo độ hiếm. Dùng giờ không scale.
    /// </summary>
    public class GachaGridCell : MonoBehaviour
    {
        private const float PunchSeconds = 0.3f;
        private static readonly Color NewColor = new Color(1f, 0.85f, 0.2f, 1f);
        private static readonly Color DuplicateColor = new Color(0.75f, 0.9f, 1f, 1f);

        [SerializeField] private RectTransform body;
        [SerializeField] private Image background;
        [SerializeField] private Image glow;
        [SerializeField] private Image face;
        [SerializeField] private GameObject plate;
        [SerializeField] private TMP_Text plateName;
        [SerializeField] private TMP_Text rarityText;
        [SerializeField] private TMP_Text badgeText;
        [SerializeField] private GameObject coinIcon;
        [SerializeField] private Button tapButton;
        [SerializeField] private Sprite[] backFrames;

        private RarityStyle style;
        private float glowLevel;
        private float backTime;
        private bool highlight;

        public GachaPull Pull { get; private set; }
        public bool IsRevealed { get; private set; }
        public bool IsFlipping { get; private set; }
        public string BadgeLabel => badgeText != null ? badgeText.text : string.Empty;
        public string PlateName => plateName != null ? plateName.text : string.Empty;
        public float GlowLevel => glowLevel;
        public Button TapButton => tapButton;

        public event Action Tapped;

        private void Awake()
        {
            tapButton.onClick.AddListener(() => Tapped?.Invoke());
            glow.sprite = RadialGlow.Sprite;
            glow.type = Image.Type.Simple;
        }

        /// <summary>Gán kết quả của ô và hiện thẻ úp. Chưa lộ gì về skin/độ hiếm.</summary>
        public void Setup(GachaPull pull, RarityStyle rarityStyle)
        {
            Pull = pull;
            style = rarityStyle;
            IsRevealed = false;
            IsFlipping = false;
            glowLevel = 0f;
            highlight = false;
            backTime = 0f;
            plate.SetActive(false);
            rarityText.text = string.Empty;
            badgeText.text = string.Empty;
            coinIcon.SetActive(false);
            body.localScale = Vector3.one;
            background.color = new Color(0f, 0f, 0f, 0.35f);
            tapButton.interactable = false;
            ShowBackFrame();
        }

        public void SetTapEnabled(bool value) => tapButton.interactable = value && !IsRevealed;

        /// <summary>Ô kế tiếp theo thứ tự lật: nhấp nhẹ để người chơi biết chạm sẽ lật ô nào.</summary>
        public void SetHighlight(bool value)
        {
            highlight = value && !IsRevealed;
            if (!highlight && !IsFlipping) body.localScale = Vector3.one;
        }

        /// <summary>Coroutine lật ô (chạy bằng StartCoroutine của màn để nhiều ô lật chồng nhau). Gọi lại khi đã lật/đang lật: bỏ qua.</summary>
        public IEnumerator Flip(Sprite[] frames, float fps, string skinName, string rarityName, bool instant)
        {
            if (IsRevealed || IsFlipping) yield break;
            IsFlipping = true;
            highlight = false;
            tapButton.interactable = false;
            var count = frames != null ? frames.Length : 0;
            if (!instant && count > 0)
            {
                var t = 0f;
                var duration = count / Mathf.Max(0.01f, fps);
                while (t < duration)
                {
                    var index = GachaCardView.RevealFrameAt(t, fps, count);
                    face.sprite = frames[index];
                    if (index >= GachaCardView.PlateFromFrame) SetPlate(skinName);
                    t += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            if (count > 0) face.sprite = frames[count - 1];
            SetPlate(skinName);
            rarityText.text = rarityName;
            if (style != null) rarityText.color = style.frameColor;
            badgeText.text = Pull.IsNew ? Localization.Get("gacha.new") : "+" + Pull.Refund;
            badgeText.color = Pull.IsNew ? NewColor : DuplicateColor;
            coinIcon.SetActive(!Pull.IsNew);
            if (style != null)
            {
                var c = style.frameColor;
                c.a = 0.32f;
                background.color = c;
            }
            IsRevealed = true;
            IsFlipping = false;

            if (instant)
            {
                glowLevel = 1f;
                yield break;
            }
            var punch = Pull.Rarity == Rarity.Legendary ? 0.22f : Pull.Rarity == Rarity.Epic ? 0.14f : Pull.Rarity == Rarity.Rare ? 0.07f : 0f;
            for (var t = 0f; t < PunchSeconds; t += Time.unscaledDeltaTime)
            {
                var k = t / PunchSeconds;
                glowLevel = Mathf.Clamp01(k * 2f);
                body.localScale = Vector3.one * (1f + Mathf.Sin(k * Mathf.PI) * punch);
                yield return null;
            }
            glowLevel = 1f;
            body.localScale = Vector3.one;
        }

        private void SetPlate(string skinName)
        {
            plate.SetActive(true);
            plateName.text = skinName;
        }

        private void ShowBackFrame()
        {
            if (backFrames != null && backFrames.Length > 0)
                face.sprite = backFrames[UiSpriteFlipbook.FrameAt(backTime, GachaCardView.BackFps, backFrames.Length)];
        }

        private void Update()
        {
            if (!IsRevealed && !IsFlipping)
            {
                backTime += Time.unscaledDeltaTime;
                ShowBackFrame();
                if (highlight)
                    body.localScale = Vector3.one * (1f + 0.04f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f)));
            }

            if (style == null) return;
            var pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * style.glowPulseSpeed * Mathf.PI * 2f);
            var c = style.glowColor;
            c.a = Mathf.Clamp01(style.glowAlpha * glowLevel * Mathf.Lerp(0.7f, 1f, pulse));
            glow.color = c;
            glow.enabled = glowLevel > 0.001f;
            var pad = glowLevel * (50f + 50f * Mathf.Max(0f, style.glowScale - 1f)) * Mathf.Lerp(0.9f, 1f, pulse);
            var rt = glow.rectTransform;
            rt.offsetMin = new Vector2(-pad, -pad);
            rt.offsetMax = new Vector2(pad, pad);
        }
    }
}
