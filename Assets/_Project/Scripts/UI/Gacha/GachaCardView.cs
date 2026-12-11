using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Thẻ Gacha: mặt sau (Card_Back lặp lấp lánh) → lật bằng 10 frame Reveal → tấm tên TMP đè dải chữ vẽ sẵn ở đáy frame
    /// cuối. Quầng sáng phía sau dâng theo <see cref="RarityStyle"/>. Dùng giờ không scale.
    /// </summary>
    public class GachaCardView : MonoBehaviour
    {
        /// <summary>Từ frame này trở đi che dải đáy bằng tấm tên (chữ vẽ sẵn nằm ở ~25% đáy frame cuối).</summary>
        public const int PlateFromFrame = 7;
        public const float BackFps = 6f;

        [SerializeField] private RectTransform shaker;
        [SerializeField] private Image glow;
        [SerializeField] private Image face;
        [SerializeField] private GameObject plate;
        [SerializeField] private TMP_Text plateName;
        [SerializeField] private TMP_Text plateRarity;
        [SerializeField] private Button tapButton;
        [SerializeField] private Sprite[] backFrames;

        private RarityStyle style;
        private float glowLevel;
        private float shakeAmplitude;
        private Coroutine backLoop;
        private bool backShowing;

        public bool IsRevealed { get; private set; }
        public int FrameIndex { get; private set; } = -1;
        public bool PlateVisible => plate != null && plate.activeSelf;
        public string PlateName => plateName != null ? plateName.text : string.Empty;
        public float GlowLevel => glowLevel;

        public event Action Tapped;

        private void Awake()
        {
            tapButton.onClick.AddListener(() => Tapped?.Invoke());
            glow.sprite = RadialGlow.Sprite; // quầng tròn mờ dần, không phải ô vuông
            glow.type = Image.Type.Simple;
        }

        /// <summary>Số frame tại thời điểm t của lần lật (không lặp, kẹp frame cuối).</summary>
        public static int RevealFrameAt(float time, float fps, int count)
        {
            if (count <= 0) return 0;
            if (fps <= 0f || time < 0f) return 0;
            return Mathf.Min((int)(time * fps), count - 1);
        }

        /// <summary>Hiện thẻ úp (mặt sau lặp), quầng sáng tắt. <paramref name="rarityStyle"/> quyết định màu/độ mạnh khi dâng.</summary>
        public void ShowBack(RarityStyle rarityStyle)
        {
            style = rarityStyle;
            IsRevealed = false;
            FrameIndex = -1;
            glowLevel = 0f;
            shakeAmplitude = 0f;
            plate.SetActive(false);
            gameObject.SetActive(true);
            tapButton.interactable = false;
            if (backLoop != null) StopCoroutine(backLoop);
            backShowing = true;
            backLoop = StartCoroutine(LoopBack());
        }

        public void SetTapEnabled(bool value) => tapButton.interactable = value;

        /// <summary>Quầng sáng 0..1 (× glowAlpha/glowScale của độ hiếm) và độ rung của thẻ úp (độ).</summary>
        public void SetGlow(float level, float shakeDegrees)
        {
            glowLevel = Mathf.Clamp01(level);
            shakeAmplitude = shakeDegrees;
        }

        /// <summary>Lật 10 frame rồi hiện tấm tên.</summary>
        public IEnumerator Reveal(Sprite[] frames, float fps, string skinName, string rarityName, bool instant)
        {
            StopBackLoop();
            tapButton.interactable = false;
            shakeAmplitude = 0f;
            var count = frames != null ? frames.Length : 0;
            if (count == 0)
            {
                Finish(skinName, rarityName);
                yield break;
            }

            if (!instant)
            {
                var t = 0f;
                var duration = count / Mathf.Max(0.01f, fps);
                while (t < duration)
                {
                    ShowFrame(frames, RevealFrameAt(t, fps, count), skinName, rarityName);
                    t += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            ShowFrame(frames, count - 1, skinName, rarityName);
            Finish(skinName, rarityName);
        }

        public void Hide()
        {
            StopBackLoop();
            IsRevealed = false;
            FrameIndex = -1;
            glowLevel = 0f;
            shaker.localRotation = Quaternion.identity;
            shaker.anchoredPosition = Vector2.zero;
            gameObject.SetActive(false);
        }

        private void ShowFrame(Sprite[] frames, int index, string skinName, string rarityName)
        {
            FrameIndex = index;
            face.sprite = frames[index];
            if (index >= PlateFromFrame) SetPlate(skinName, rarityName);
        }

        private void Finish(string skinName, string rarityName)
        {
            IsRevealed = true;
            SetPlate(skinName, rarityName);
        }

        private void SetPlate(string skinName, string rarityName)
        {
            plate.SetActive(true);
            plateName.text = skinName;
            plateRarity.text = rarityName;
            if (style != null) plateRarity.color = style.frameColor;
        }

        private void StopBackLoop()
        {
            backShowing = false;
            if (backLoop != null) StopCoroutine(backLoop);
            backLoop = null;
        }

        private IEnumerator LoopBack()
        {
            var t = 0f;
            while (backShowing)
            {
                if (backFrames != null && backFrames.Length > 0)
                    face.sprite = backFrames[UiSpriteFlipbook.FrameAt(t, BackFps, backFrames.Length)];
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private void Update()
        {
            if (style == null) return;
            var pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * style.glowPulseSpeed * Mathf.PI * 2f);
            var c = style.glowColor;
            c.a = Mathf.Clamp01(style.glowAlpha * glowLevel * Mathf.Lerp(0.7f, 1f, pulse));
            glow.color = c;
            glow.enabled = glowLevel > 0.001f;
            var pad = glowLevel * (120f + 120f * Mathf.Max(0f, style.glowScale - 1f)) * Mathf.Lerp(0.85f, 1f, pulse);
            var rt = glow.rectTransform;
            rt.offsetMin = new Vector2(-pad, -pad);
            rt.offsetMax = new Vector2(pad, pad);

            if (shakeAmplitude > 0f && !IsRevealed)
                shaker.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 48f) * shakeAmplitude * glowLevel);
            else
                shaker.localRotation = Quaternion.identity;
        }
    }
}
