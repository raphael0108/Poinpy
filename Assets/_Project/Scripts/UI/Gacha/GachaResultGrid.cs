using System.Collections;
using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Meta;
using TMPro;
using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>
    /// Lưới kết quả x10 (2 cột × 5 hàng): 10 <see cref="GachaGridCell"/> + dòng chân (gợi ý "Chạm để lật" → tổng kết).
    /// Thứ tự lật = thứ tự lượt, riêng Legendary dồn xuống cuối. Logic thứ tự/skin tốt nhất là hàm tĩnh thuần (có test).
    /// </summary>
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

        /// <summary>Thứ tự lật: các lượt không phải Legendary theo thứ tự quay, rồi các lượt Legendary theo thứ tự quay.</summary>
        public static int[] FlipOrder(IReadOnlyList<GachaPull> pulls)
        {
            var order = new List<int>(pulls.Count);
            for (var i = 0; i < pulls.Count; i++)
                if (pulls[i].Rarity != Rarity.Legendary) order.Add(i);
            for (var i = 0; i < pulls.Count; i++)
                if (pulls[i].Rarity == Rarity.Legendary) order.Add(i);
            return order.ToArray();
        }

        /// <summary>Chỉ số lượt của skin MỚI có độ hiếm cao nhất (hoà → lượt sớm hơn); -1 nếu không có skin mới. Dùng cho "Trang bị ngay".</summary>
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

        /// <summary>Gán 10 kết quả vào 10 ô (thẻ úp, ẩn cho tới <see cref="PopIn"/>). Số lượt ít hơn 10 → ẩn ô thừa.</summary>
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

        /// <summary>Các ô nảy ra lần lượt (hoặc hiện ngay khi <paramref name="instant"/>).</summary>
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
