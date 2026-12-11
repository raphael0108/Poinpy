using Poinpy.Core;
using Poinpy.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>Thanh pity "x/50" (fill theo tỉ lệ) + dòng "Lượt sau chắc chắn Huyền thoại" khi còn 1 lượt.</summary>
    public class PityBar : MonoBehaviour
    {
        [SerializeField] private RectTransform fill;
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text nextLabel;

        public string LabelText => label.text;
        public bool NextLabelVisible => nextLabel.gameObject.activeSelf;
        public float FillAmount { get; private set; }

        public void Refresh(int pity, int pityPulls)
        {
            var info = new GachaPityInfo(pity, pityPulls);
            gameObject.SetActive(info.Enabled);
            if (!info.Enabled) return;
            FillAmount = info.Fill;
            fill.gameObject.SetActive(info.Fill > 0f); // 0 lượt: không vẽ phần đầy (tránh mảnh cam méo ở đầu rãnh)
            fill.anchorMax = new Vector2(Mathf.Max(0.001f, info.Fill), 1f);
            label.text = info.Current + "/" + info.Max;
            nextLabel.gameObject.SetActive(info.NextIsGuaranteed);
            if (info.NextIsGuaranteed) nextLabel.text = Localization.Get("gacha.pity_next");
        }
    }
}
