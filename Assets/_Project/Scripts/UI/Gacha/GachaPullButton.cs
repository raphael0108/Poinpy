using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>Nút quay: nhãn + giá. Không đủ xu → mờ, không bấm được, giá đỏ.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class GachaPullButton : MonoBehaviour
    {
        private const float DisabledAlpha = 0.6f; // nút mờ nhưng vẫn đọc được tên + giá
        private static readonly Color PriceOk = Color.white;
        private static readonly Color PriceShort = new Color(1f, 0.35f, 0.35f, 1f);

        [SerializeField] private Button button;
        [SerializeField] private TMP_Text priceText;

        private CanvasGroup group;

        public Button Button => button;
        public bool Affordable { get; private set; } = true;
        public string PriceLabel => priceText.text;
        public Color PriceColor => priceText.color;

        public event Action Clicked;

        private void Awake() => button.onClick.AddListener(() => Clicked?.Invoke());

        public void SetCost(int cost, bool affordable)
        {
            Affordable = affordable;
            priceText.text = CoinFormat.Short(cost);
            priceText.color = affordable ? PriceOk : PriceShort;
            if (group == null) group = GetComponent<CanvasGroup>();
            group.alpha = affordable ? 1f : DisabledAlpha;
        }

        /// <summary>Bấm được khi đủ xu và màn không bận.</summary>
        public void SetInteractable(bool value) => button.interactable = value && Affordable;
    }
}
