using Poinpy.Core;
using Poinpy.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    public class ShopScreen : MonoBehaviour
    {
        private const float EquipBarReserve = 150f;

        [SerializeField] private SkinCardView[] cards;
        [SerializeField] private RectTransform viewport;
        [SerializeField] private GameObject equipNowBar;
        [SerializeField] private Button equipNowButton;
        [Header("Dự phòng khi mở thẳng scene Hub (không qua Boot)")]
        [SerializeField] private GameBalance balance;
        [SerializeField] private SkinCatalog catalog;
        [SerializeField] private RarityTheme theme;

        private static readonly Color OwnedColor = new Color(0.25f, 0.65f, 0.35f, 1f);

        private ShopService shop;
        private SkinDefinition lastBought;
        private bool wired;

        public SkinCardView[] Cards => cards;
        public bool EquipNowVisible => equipNowBar != null && equipNowBar.activeSelf;

        private GameBalance Balance => Bootstrap.Balance != null ? Bootstrap.Balance : balance;
        private SkinCatalog Catalog => Bootstrap.SkinCatalog != null ? Bootstrap.SkinCatalog : catalog;

        private void Wire()
        {
            if (wired) return;
            wired = true;
            var skins = Catalog;
            var style = theme;
            for (var i = 0; i < cards.Length; i++)
            {
                var skin = skins != null && i < skins.Count ? skins.Skins[i] : null;
                cards[i].gameObject.SetActive(skin != null);
                if (skin == null) continue;
                cards[i].Bind(skin, style != null ? style.Get(skin.rarity) : null);
                var captured = skin;
                cards[i].OnClick.AddListener(() => OnCardClicked(captured));
            }
            equipNowButton.onClick.AddListener(EquipLastBought);
        }

        private void OnEnable()
        {
            Wire();
            shop = Balance != null ? ShopService.FromBalance(Balance) : null;
            lastBought = null;
            Refresh();
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed += Refresh;
            Localization.LanguageChanged += Refresh;
        }

        private void OnDisable()
        {
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed -= Refresh;
            Localization.LanguageChanged -= Refresh;
        }

        public void Refresh()
        {
            foreach (var card in cards) card.RefreshTexts();
            var data = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            if (data == null || shop == null) return;
            foreach (var card in cards)
            {
                var skin = card.Skin;
                if (skin == null) continue;
                var owned = SkinInventory.Owns(data, skin.skinId);
                card.SetOwnedDim(owned);
                if (owned)
                {
                    card.HidePrice();
                    card.SetStatus(Localization.Get("shop.owned"), OwnedColor);
                }
                else
                {
                    card.HideStatus();
                    var price = shop.Price(skin.rarity);
                    card.SetPrice(price, data.coins >= price);
                }
            }
            var showBar = lastBought != null && data.equippedSkin != lastBought.skinId;
            equipNowBar.SetActive(showBar);
            viewport.offsetMin = new Vector2(viewport.offsetMin.x, showBar ? EquipBarReserve : 0f);
        }

        public void OnCardClicked(SkinDefinition skin)
        {
            var save = SaveSystem.Instance;
            var hub = HubController.Current;
            if (save == null || shop == null || skin == null || hub == null) return;
            if (SkinInventory.Owns(save.Data, skin.skinId)) return;

            var price = shop.Price(skin.rarity);
            var missing = price - save.Data.coins;
            if (missing > 0)
            {
                AudioManager.Play(SfxId.NotEnoughCoins);
                hub.Toast.Show(Localization.Format("shop.not_enough", CoinFormat.Short(missing)));
                return;
            }
            hub.Confirm.Show(Localization.Format("shop.confirm", Localization.Get(skin.nameKey), CoinFormat.Short(price)), () => Buy(skin));
        }

        private void Buy(SkinDefinition skin)
        {
            var save = SaveSystem.Instance;
            var hub = HubController.Current;
            if (save == null || hub == null) return;
            var result = save.TryBuySkin(shop, skin);
            if (result == ShopResult.Ok)
            {
                lastBought = skin;
                AudioManager.Play(SfxId.PurchaseSuccess);
                Refresh();
                hub.Toast.ShowKey("shop.bought");
            }
            else if (result == ShopResult.NotEnoughCoins)
            {
                AudioManager.Play(SfxId.NotEnoughCoins);
                hub.Toast.Show(Localization.Format("shop.not_enough", CoinFormat.Short(shop.Price(skin.rarity) - save.Data.coins)));
            }
        }

        private void EquipLastBought()
        {
            var save = SaveSystem.Instance;
            if (save == null || lastBought == null) return;
            if (save.TryEquipSkin(Catalog, lastBought.skinId)) lastBought = null;
            Refresh();
        }
    }
}
