using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using TMPro;
using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>
    /// Chữ nổi "+10", "+Coin", "Combo x1.5" tại vị trí thế giới (pool, dùng thời gian thật): bật to (pop) rồi bay lên và mờ dần.
    /// Quãng bay, thời gian sống, độ pop ở <see cref="FeelConfig"/>. Điểm quả tô theo màu quả, điểm dẫm quái vàng.
    /// </summary>
    public class FloatingTextSpawner : MonoBehaviour
    {
        private const int PoolSize = 12;

        [SerializeField] private RectTransform layer;
        [SerializeField] private StageSession session;
        [SerializeField] private int fontSize = 56;

        private class Entry
        {
            public TMP_Text Text;
            public Vector3 World;
            public float Age;
            public bool Active;
            public Color Color;
        }

        private readonly List<Entry> pool = new List<Entry>();
        private Camera cam;
        private float lastMultiplier = 1f;

        private void Awake()
        {
            cam = Camera.main;
            for (var i = 0; i < PoolSize; i++) pool.Add(CreateEntry(i));
        }

        private void OnEnable()
        {
            GameEvents.FruitCollected += OnFruit;
            GameEvents.CoinCollected += OnCoin;
            GameEvents.EnemyKilled += OnKill;
            GameEvents.ComboChanged += OnCombo;
        }

        private void OnDisable()
        {
            GameEvents.FruitCollected -= OnFruit;
            GameEvents.CoinCollected -= OnCoin;
            GameEvents.EnemyKilled -= OnKill;
            GameEvents.ComboChanged -= OnCombo;
        }

        private Entry CreateEntry(int index)
        {
            var go = new GameObject($"Float_{index}", typeof(RectTransform));
            go.transform.SetParent(layer, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.enableWordWrapping = false;
            go.SetActive(false);
            return new Entry { Text = text };
        }

        private void OnFruit(FruitType type, Vector3 world)
        {
            var balance = GameContext.Balance;
            if (balance != null) SpawnPoints(balance.fruitPoints, world, Color.Lerp(FruitColors.For(type), Color.white, 0.55f));
        }

        private void OnKill(Vector3 world)
        {
            var balance = GameContext.Balance;
            if (balance != null) SpawnPoints(balance.enemyKillPoints, world, PointsColor);
        }

        private static readonly Color PointsColor = new Color(1f, 0.95f, 0.45f);

        private void SpawnPoints(int basePoints, Vector3 world, Color color)
        {
            if (basePoints <= 0) return;
            var multiplier = session != null ? session.Combo.Multiplier : 1f;
            var gained = System.Math.Round(basePoints * (double)multiplier, 2);
            Spawn(Localization.Format("float.points", gained.ToString("0.##")), world, color);
        }

        private void OnCoin(Vector3 world) => Spawn(Localization.Get("float.coin"), world, new Color(1f, 0.8f, 0.2f));

        private void OnCombo(int count, float multiplier)
        {
            if (multiplier > lastMultiplier && session != null && session.PlayerTransform != null)
                Spawn(Localization.Format("hud.combo", multiplier.ToString("0.0#")),
                    session.PlayerTransform.position + Vector3.up * 2f, new Color(1f, 0.55f, 0.85f));
            lastMultiplier = multiplier;
        }

        private void Spawn(string message, Vector3 world, Color color)
        {
            Entry entry = null;
            foreach (var e in pool)
            {
                if (!e.Active) { entry = e; break; }
            }
            if (entry == null) return;

            entry.Active = true;
            entry.Age = 0f;
            entry.World = world;
            entry.Color = color;
            entry.Text.text = message;
            entry.Text.gameObject.SetActive(true);
            Place(entry);
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            var lifetime = Mathf.Max(0.05f, FeelConfig.Current.floatLifetime);
            foreach (var e in pool)
            {
                if (!e.Active) continue;
                e.Age += dt;
                if (e.Age >= lifetime)
                {
                    e.Active = false;
                    e.Text.gameObject.SetActive(false);
                    continue;
                }
                Place(e);
            }
        }

        private void Place(Entry e)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            var feel = FeelConfig.Current;
            var lifetime = Mathf.Max(0.05f, feel.floatLifetime);
            var t = e.Age / lifetime;
            var screen = (Vector2)cam.WorldToScreenPoint(e.World);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out var local);
            e.Text.rectTransform.anchoredPosition = local + Vector2.up * (feel.floatRiseDistance * t);
            var pop = e.Age < feel.floatPopSeconds ? Mathf.Lerp(feel.floatPopScale, 1f, e.Age / Mathf.Max(0.01f, feel.floatPopSeconds)) : 1f;
            e.Text.rectTransform.localScale = Vector3.one * pop;
            var c = e.Color;
            c.a = 1f - t * t;
            e.Text.color = c;
        }
    }
}
