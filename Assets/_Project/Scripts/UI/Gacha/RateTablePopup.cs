using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Bảng tỷ lệ Gacha: 4 dòng (màu, tên độ hiếm, %, danh sách skin) + "Legendary 1% – Bảo đảm ở lượt 50" + dòng hoàn tiền.
    /// Số lấy từ <see cref="GameBalance"/>, chuẩn hoá theo tổng như <see cref="GachaService"/>.
    /// </summary>
    [RequireComponent(typeof(PopupAnimator))]
    public class RateTablePopup : MonoBehaviour
    {
        [SerializeField] private Image[] rowSwatches;
        [SerializeField] private TMP_Text[] rowNames;
        [SerializeField] private TMP_Text[] rowRates;
        [SerializeField] private TMP_Text[] rowSkins;
        [SerializeField] private TMP_Text guaranteeText;
        [SerializeField] private TMP_Text refundText;
        [SerializeField] private Button closeButton;

        private PopupAnimator animator;
        private bool wired;

        public bool IsOpen => gameObject.activeSelf;
        public string[] RateLabels { get; private set; } = new string[0];
        public string GuaranteeLabel => guaranteeText.text;

        private void Wire()
        {
            if (wired) return;
            wired = true;
            animator = GetComponent<PopupAnimator>();
            closeButton.onClick.AddListener(Close);
        }

        /// <summary>Phần trăm mỗi độ hiếm (index = (int)Rarity) sau khi chuẩn hoá theo tổng các tỷ lệ có skin.</summary>
        public static float[] Percentages(GachaConfig config, string[][] idsByRarity)
        {
            var result = new float[4];
            var total = 0f;
            for (var i = 0; i < 4; i++)
            {
                var has = idsByRarity != null && i < idsByRarity.Length && idsByRarity[i] != null && idsByRarity[i].Length > 0;
                result[i] = has && i < config.Rates.Length ? Mathf.Max(0f, config.Rates[i]) : 0f;
                total += result[i];
            }
            if (total <= 0f) return result;
            for (var i = 0; i < 4; i++) result[i] = result[i] / total * 100f;
            return result;
        }

        public void Show(GameBalance balance, SkinCatalog catalog, RarityTheme theme)
        {
            Wire();
            var config = GachaConfig.FromBalance(balance);
            var ids = catalog.IdsByRarity();
            var pct = Percentages(config, ids);
            RateLabels = new string[4];
            for (var i = 0; i < 4; i++)
            {
                var rarity = (Rarity)i;
                var style = theme != null ? theme.Get(rarity) : null;
                rowSwatches[i].color = style != null ? style.frameColor : Color.white;
                rowNames[i].text = Localization.Get(style != null ? style.nameKey : "rarity." + rarity.ToString().ToLowerInvariant());
                RateLabels[i] = FormatPercent(pct[i]);
                rowRates[i].text = RateLabels[i];
                var names = new List<string>();
                foreach (var skin in catalog.ByRarity(rarity)) names.Add(Localization.Get(skin.nameKey));
                rowSkins[i].text = string.Join(", ", names);
            }
            guaranteeText.text = Localization.Format("gacha.rates_guarantee", FormatPercent(pct[(int)Rarity.Legendary]).TrimEnd('%'), config.PityPulls);
            refundText.text = Localization.Format("gacha.rates_refund", Mathf.RoundToInt(config.RefundRatio * 100f));
            animator.Open();
        }

        public void Close()
        {
            Wire();
            animator.Close();
        }

        public static string FormatPercent(float value) =>
            value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "%";
    }
}
