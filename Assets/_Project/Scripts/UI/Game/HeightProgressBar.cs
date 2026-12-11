using System.Collections.Generic;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>Thanh tiến độ độ cao dọc: lấp đầy theo độ cao cao nhất / độ cao tới Portal, có vạch mốc checkpoint.</summary>
    public class HeightProgressBar : MonoBehaviour
    {
        [SerializeField] private RectTransform fill;
        [SerializeField] private RectTransform tickTemplate;

        private readonly List<RectTransform> ticks = new List<RectTransform>();

        private void OnEnable()
        {
            GameEvents.StageHeightsConfigured += OnConfigured;
            GameEvents.HeightProgressChanged += OnProgress;
        }

        private void OnDisable()
        {
            GameEvents.StageHeightsConfigured -= OnConfigured;
            GameEvents.HeightProgressChanged -= OnProgress;
        }

        private void OnConfigured(float target, float[] checkpointHeights)
        {
            foreach (var tick in ticks) tick.gameObject.SetActive(false);
            if (tickTemplate == null || target <= 0f) return;
            for (var i = 0; i < checkpointHeights.Length; i++)
            {
                if (i >= ticks.Count) ticks.Add(Instantiate(tickTemplate, tickTemplate.parent));
                var tick = ticks[i];
                var y = Mathf.Clamp01(checkpointHeights[i] / target);
                tick.anchorMin = new Vector2(0f, y);
                tick.anchorMax = new Vector2(1f, y);
                tick.gameObject.SetActive(true);
            }
        }

        private void OnProgress(float best, float target) => SetFill(target > 0f ? best / target : 0f);

        private void SetFill(float ratio)
        {
            if (fill == null) return;
            fill.anchorMax = new Vector2(1f, Mathf.Clamp01(ratio));
        }
    }
}
