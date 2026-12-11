using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Coin nhặt bay (Bezier ~0.4s, thời gian thật) từ chỗ nhặt tới icon xu trên HUD, tới nơi thì icon nảy (<see cref="HudView.PunchCoinIcon"/>).
    /// Tối đa <c>FeelConfig.coinFlyMax</c> coin bay cùng lúc: nhặt dồn thì coin thừa không bay mà nảy icon ngay (gộp).
    /// Chỉ là hiệu ứng hình – số xu trên HUD/save đã cộng sẵn bởi <see cref="StageSession"/>.
    /// </summary>
    public class CoinFlyLayer : MonoBehaviour
    {
        private const float Bend = 0.25f;

        [SerializeField] private RectTransform layer;
        [SerializeField] private HudView hud;

        private class Token
        {
            public Image Image;
            public Vector2 From;
            public float Age;
            public bool Active;
        }

        private Token[] tokens;
        private Camera cam;

        /// <summary>Số coin đang bay (test).</summary>
        public int FlyingCount { get; private set; }

        /// <summary>Tổng số coin đã bay tới icon (test).</summary>
        public int ArrivedCount { get; private set; }

        private void Awake()
        {
            cam = Camera.main;
            var count = Mathf.Max(1, FeelConfig.Current.coinFlyMax);
            tokens = new Token[count];
            for (var i = 0; i < count; i++)
            {
                var go = new GameObject($"CoinFly_{i}", typeof(RectTransform));
                go.transform.SetParent(layer, false);
                var image = go.AddComponent<Image>();
                image.raycastTarget = false;
                image.preserveAspect = true;
                go.SetActive(false);
                tokens[i] = new Token { Image = image };
            }
        }

        private void OnEnable() => GameEvents.CoinCollected += OnCoin;

        private void OnDisable() => GameEvents.CoinCollected -= OnCoin;

        private void OnCoin(Vector3 world)
        {
            if (cam == null) cam = Camera.main;
            var icon = hud != null ? hud.CoinIcon : null;
            if (cam == null || icon == null) return;

            Token free = null;
            foreach (var t in tokens)
            {
                if (!t.Active) { free = t; break; }
            }
            if (free == null)
            {
                hud.PunchCoinIcon(); // gộp
                ArrivedCount++;
                return;
            }

            var feel = FeelConfig.Current;
            free.From = ToLayer(cam.WorldToScreenPoint(world));
            free.Age = 0f;
            free.Active = true;
            free.Image.sprite = icon.sprite;
            free.Image.color = Color.white;
            free.Image.rectTransform.sizeDelta = Vector2.one * feel.coinFlySize;
            free.Image.rectTransform.anchoredPosition = free.From;
            free.Image.gameObject.SetActive(true);
            FlyingCount++;
        }

        private void Update()
        {
            if (FlyingCount == 0) return;
            var icon = hud != null ? hud.CoinIcon : null;
            if (icon == null) return;

            var feel = FeelConfig.Current;
            var seconds = Mathf.Max(0.05f, feel.coinFlySeconds);
            var target = ToLayer(RectTransformUtility.WorldToScreenPoint(null, icon.rectTransform.position));
            foreach (var t in tokens)
            {
                if (!t.Active) continue;
                t.Age += Time.unscaledDeltaTime;
                var u = Mathf.Clamp01(t.Age / seconds);
                var eased = CoinFlyMath.EaseIn(u) * 0.6f + u * 0.4f; // chậm lúc đầu rồi hút vào
                t.Image.rectTransform.anchoredPosition = CoinFlyMath.Bezier(t.From, CoinFlyMath.Control(t.From, target, Bend), target, eased);
                t.Image.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, u);
                if (u < 1f) continue;

                t.Active = false;
                t.Image.gameObject.SetActive(false);
                FlyingCount--;
                ArrivedCount++;
                hud.PunchCoinIcon();
            }
        }

        private Vector2 ToLayer(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out var local);
            return local;
        }
    }
}
