using System.Collections;
using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Meta;
using TMPro;
using UnityEngine;

namespace Poinpy.UI
{
    public class GachaResultGrid : MonoBehaviour
    {
        public const int CellCount = 10;
        private const float PopSeconds = 0.18f;
        private const float PopStagger = 0.04f;

        [SerializeField] private GachaGridCell[] cells;
        [SerializeField] private TMP_Text footer;

        public IReadOnlyList<GachaGridCell> Cells => cells;
        public string FooterText => footer.text;
        public bool AllRevealed
        {
            get
            {
                for (var i = 0; i < cells.Length; i++)
                    if (cells[i].gameObject.activeSelf && !cells[i].IsRevealed) return false;
                return true;
            }
        }

        public static int[] FlipOrder(IReadOnlyList<GachaPull> pulls)
        {
            var order = new List<int>(pulls.Count);
            for (var i = 0; i < pulls.Count; i++)
                if (pulls[i].Rarity != Rarity.Legendary) order.Add(i);
            for (var i = 0; i < pulls.Count; i++)
                if (pulls[i].Rarity == Rarity.Legendary) order.Add(i);
            return order.ToArray();
        }

        public static int BestNewIndex(IReadOnlyList<GachaPull> pulls)
        {
            var best = -1;
            for (var i = 0; i < pulls.Count; i++)
            {
                if (!pulls[i].IsNew) continue;
                if (best < 0 || pulls[i].Rarity > pulls[best].Rarity) best = i;
            }
            return best;
        }

        public static int CountNew(IReadOnlyList<GachaPull> pulls)
        {
            var n = 0;
            for (var i = 0; i < pulls.Count; i++)
                if (pulls[i].IsNew) n++;
            return n;
        }

        public void Show(GachaReport report, RarityTheme theme)
        {
            gameObject.SetActive(true);
            for (var i = 0; i < cells.Length; i++)
            {
                var active = i < report.Pulls.Count;
                cells[i].gameObject.SetActive(active);
                if (!active) continue;
                cells[i].Setup(report.Pulls[i], theme != null ? theme.Get(report.Pulls[i].Rarity) : null);
                cells[i].transform.localScale = Vector3.zero;
            }
            SetFooter(string.Empty);
        }

        public void Hide() => gameObject.SetActive(false);

        public void SetFooter(string text) => footer.text = text;

        public void SetTapEnabled(bool value)
        {
            foreach (var c in cells) c.SetTapEnabled(value);
        }

        public void Highlight(int index)
        {
            for (var i = 0; i < cells.Length; i++) cells[i].SetHighlight(i == index);
        }

        public IEnumerator PopIn(bool instant)
        {
            if (!instant)
            {
                var total = PopStagger * cells.Length + PopSeconds;
                for (var t = 0f; t < total; t += Time.unscaledDeltaTime)
                {
                    for (var i = 0; i < cells.Length; i++)
                    {
                        var k = Mathf.Clamp01((t - i * PopStagger) / PopSeconds);
                        cells[i].transform.localScale = Vector3.one * (k * (1.2f - 0.2f * k));
                    }
                    yield return null;
                }
            }
            foreach (var c in cells) c.transform.localScale = Vector3.one;
        }
    }
}
