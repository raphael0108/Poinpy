using System;
using System.Collections;
using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Run;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    public class BuffChoicePanel : MonoBehaviour
    {
        [Serializable]
        public class CardView
        {
            public Button button;
            public Image icon;
            public TMP_Text title;
            public TMP_Text description;
            public TMP_Text price;
        }

        private static readonly Color PriceColor = new Color(1f, 0.85f, 0.3f);
        private static readonly Color ShortColor = new Color(1f, 0.5f, 0.45f);
        private static readonly Color FreeColor = new Color(0.55f, 1f, 0.55f);

        [SerializeField] private CardView[] cards;
        [Tooltip("Mọi buff có thể rút (RunDirector lọc theo chế độ + buff đã đủ).")]
        [SerializeField] private RoguelikeBuff[] pool;
        [Tooltip("Cửa hàng: dòng \"Bạn có N coin\".")]
        [SerializeField] private TMP_Text coinsLabel;
        [Tooltip("Cửa hàng: nút Bỏ qua (luôn bấm được, ghi số coin giữ lại).")]
        [SerializeField] private Button skipButton;
        [SerializeField] private TMP_Text skipLabel;

        private readonly List<RoguelikeBuff> shown = new List<RoguelikeBuff>();
        private readonly List<BuffPrice> prices = new List<BuffPrice>();
        private Action<RoguelikeBuff> onPicked;
        private Action onSkipped;
        private float[] restAlpha;
        private Coroutine pickRoutine;
        private Color[] baseColors;

        public int PickedIndex { get; private set; } = -1;

        public float CardAlpha(int index) => cards[index].button.TryGetComponent<CanvasGroup>(out var group) ? group.alpha : 1f;

        public float CardScale(int index) => cards[index].button.transform.localScale.x;

        public IReadOnlyList<RoguelikeBuff> Pool => pool;
        public IReadOnlyList<RoguelikeBuff> Shown => shown;
        public IReadOnlyList<BuffPrice> Prices => prices;
        public int CardCount => cards.Length;
        public int Coins { get; private set; } = -1;
        public bool SkipVisible => skipButton != null && skipButton.gameObject.activeSelf;
        public bool SkipInteractable => SkipVisible && skipButton.interactable;
        public string SkipText => skipLabel != null ? skipLabel.text : string.Empty;
        public string CoinsText => coinsLabel != null && coinsLabel.gameObject.activeSelf ? coinsLabel.text : string.Empty;
        public string PriceText(int index) => cards[index].price != null && cards[index].price.gameObject.activeSelf ? cards[index].price.text : string.Empty;
        public bool CardInteractable(int index) => cards[index].button.interactable;
        public bool CanPick(int index) => index >= 0 && index < shown.Count && (index >= prices.Count || prices[index].Affordable);

        private readonly AchievementPopupLayer.HoldToken popupHold = new AchievementPopupLayer.HoldToken();

        private void OnEnable()
        {
            transform.SetAsLastSibling();
            popupHold.Set(true);
        }

        private void OnDisable() => popupHold.Set(false);

        private void Awake()
        {
            for (var i = 0; i < cards.Length; i++)
            {
                var index = i;
                cards[i].button.onClick.AddListener(() => Pick(index));
            }
            if (skipButton != null) skipButton.onClick.AddListener(Skip);
        }

        public void Show(IReadOnlyList<RoguelikeBuff> choices, BuffRules rules, Action<RoguelikeBuff> picked) =>
            Show(choices, rules, null, -1, picked, null);

        public void Show(IReadOnlyList<RoguelikeBuff> choices, BuffRules rules, IReadOnlyList<BuffPrice> cardPrices, int coins,
            Action<RoguelikeBuff> picked, Action skipped)
        {
            onPicked = picked;
            onSkipped = skipped;
            Coins = coins;
            ResetCards();
            shown.Clear();
            shown.AddRange(choices);
            prices.Clear();
            for (var i = 0; i < shown.Count; i++)
                prices.Add(cardPrices != null && i < cardPrices.Count ? cardPrices[i] : BuffPrice.Gratis);
            var shop = cardPrices != null;
            var locked = FeelConfig.Current.buffLockedAlpha;
            for (var i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                var has = i < shown.Count;
                card.button.gameObject.SetActive(has);
                if (!has) continue;
                var buff = shown[i];
                card.icon.sprite = buff.icon;
                card.icon.enabled = buff.icon != null;
                card.title.text = Localization.Get(buff.nameKey);
                card.description.text = BuffText.Description(buff, rules);
                ShowPrice(card, prices[i], shop, coins);
                var canBuy = prices[i].Affordable;
                card.button.interactable = canBuy;
                restAlpha[i] = canBuy ? 1f : locked;
                Group(i).alpha = restAlpha[i];
            }
            if (coinsLabel != null)
            {
                coinsLabel.gameObject.SetActive(coins >= 0);
                if (coins >= 0) coinsLabel.text = Localization.Format("buff.shop.coins", coins);
            }
            if (skipButton != null)
            {
                skipButton.gameObject.SetActive(skipped != null);
                skipButton.interactable = true;
                if (skipLabel != null) skipLabel.text = Localization.Format("buff.shop.skip", Mathf.Max(0, coins));
            }
            gameObject.SetActive(true);
        }

        private static void ShowPrice(CardView card, BuffPrice price, bool shop, int coins)
        {
            if (card.price == null) return;
            card.price.gameObject.SetActive(shop);
            if (!shop) return;
            var amount = Localization.Format("buff.shop.price", price.Amount);
            if (price.Free)
            {
                card.price.text = $"<s>{amount}</s>  {Localization.Get("buff.shop.free")}";
                card.price.color = FreeColor;
            }
            else if (!price.Affordable)
            {
                card.price.text = $"{amount} – {Localization.Format("buff.shop.not_enough", price.Missing(Mathf.Max(0, coins)))}";
                card.price.color = ShortColor;
            }
            else
            {
                card.price.text = amount;
                card.price.color = PriceColor;
            }
        }

        private CanvasGroup Group(int index)
        {
            var go = cards[index].button.gameObject;
            return go.TryGetComponent<CanvasGroup>(out var existing) ? existing : go.AddComponent<CanvasGroup>();
        }

        public void Hide()
        {
            onPicked = null;
            onSkipped = null;
            if (pickRoutine != null) StopCoroutine(pickRoutine);
            pickRoutine = null;
            gameObject.SetActive(false);
        }

        private void ResetCards()
        {
            PickedIndex = -1;
            if (pickRoutine != null) StopCoroutine(pickRoutine);
            pickRoutine = null;
            if (baseColors == null) baseColors = new Color[cards.Length];
            if (restAlpha == null) restAlpha = new float[cards.Length];
            for (var i = 0; i < cards.Length; i++)
            {
                var graphic = cards[i].button.targetGraphic;
                if (graphic != null)
                {
                    if (baseColors[i].a > 0f) graphic.color = baseColors[i];
                    else baseColors[i] = graphic.color;
                }
                cards[i].button.transform.localScale = Vector3.one;
                cards[i].button.interactable = true;
                restAlpha[i] = 1f;
                if (cards[i].button.TryGetComponent<CanvasGroup>(out var group)) group.alpha = 1f;
            }
        }

        public void Pick(int index)
        {
            var callback = onPicked;
            if (callback == null || !CanPick(index)) return;
            onPicked = null;
            onSkipped = null;
            if (skipButton != null) skipButton.interactable = false;
            AudioManager.Play(SfxId.BuffPick);
            PickedIndex = index;
            pickRoutine = StartCoroutine(PickRoutine(index, callback));
        }

        public void Skip()
        {
            var callback = onSkipped;
            if (callback == null || onPicked == null) return;
            onPicked = null;
            onSkipped = null;
            callback();
        }

        private IEnumerator PickRoutine(int index, Action<RoguelikeBuff> callback)
        {
            var feel = FeelConfig.Current;
            var seconds = Mathf.Max(0.01f, feel.buffPickSeconds);
            var groups = new CanvasGroup[cards.Length];
            for (var i = 0; i < cards.Length; i++) groups[i] = Group(i);

            var t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                Animate(index, groups, Mathf.Clamp01(t / seconds), feel);
                yield return null;
            }
            Animate(index, groups, 1f, feel);
            pickRoutine = null;
            callback(shown[index]);
        }

        private void Animate(int picked, CanvasGroup[] groups, float u, FeelConfig feel)
        {
            for (var i = 0; i < cards.Length; i++)
            {
                if (!cards[i].button.gameObject.activeSelf) continue;
                var chosen = i == picked;
                groups[i].alpha = chosen ? 1f : Mathf.Lerp(restAlpha[i], Mathf.Min(restAlpha[i], feel.buffDimAlpha), u);
                cards[i].button.transform.localScale = Vector3.one * (chosen ? Mathf.Lerp(1f, feel.buffPickScale, u) : 1f);
                var graphic = cards[i].button.targetGraphic;
                if (chosen && graphic != null) graphic.color = Color.Lerp(baseColors[i], Color.white, 0.5f * u);
            }
        }
    }
}
