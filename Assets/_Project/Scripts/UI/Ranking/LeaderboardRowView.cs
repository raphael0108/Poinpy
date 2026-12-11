using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Một dòng bảng xếp hạng (mẫu do <c>HubRankingUiBuilder</c> dựng, <see cref="RankingScreen"/> nhân bản).
    /// Run vừa chơi: nền dòng vẫn tối như các dòng khác, chỉ thêm viền vàng nhấp nhẹ + pill "Vừa chơi" có nền riêng (để chữ luôn tương phản).
    /// </summary>
    public class LeaderboardRowView : MonoBehaviour
    {
        private const float PulseHz = 1.2f;
        private const float PulseMin = 0.6f;

        [SerializeField] private TMP_Text rankText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private TMP_Text outcomeText;
        [SerializeField] private TMP_Text latestTag;
        [SerializeField] private GameObject latestPill;
        [SerializeField] private GameObject highlight;
        [SerializeField] private Image highlightBorder;

        public string Score => scoreText != null ? scoreText.text : string.Empty;
        public string Info => infoText != null ? infoText.text : string.Empty;
        public bool IsHighlighted => highlight != null && highlight.activeSelf;
        public bool LatestPillVisible => latestPill != null && latestPill.activeSelf;

        public void Bind(int rank, string score, string info, string outcome, Color outcomeColor, bool latest, string latestLabel)
        {
            rankText.text = $"#{rank}";
            rankText.color = rank == 1 ? new Color(1f, 0.85f, 0.3f) : rank == 2 ? new Color(0.82f, 0.86f, 0.92f)
                : rank == 3 ? new Color(0.9f, 0.6f, 0.35f) : Color.white;
            scoreText.text = score;
            infoText.text = info;
            outcomeText.text = outcome;
            outcomeText.color = outcomeColor;
            highlight.SetActive(latest);
            latestPill.SetActive(latest);
            latestTag.text = latestLabel;
        }

        private void Update()
        {
            if (highlightBorder == null || !highlight.activeSelf) return;
            var c = highlightBorder.color;
            c.a = Mathf.Lerp(PulseMin, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * PulseHz * Mathf.PI * 2f));
            highlightBorder.color = c;
        }
    }
}
