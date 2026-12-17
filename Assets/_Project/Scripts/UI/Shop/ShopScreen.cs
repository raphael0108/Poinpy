using Poinpy.Core;
using Poinpy.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Shop: lưới 8 skin theo giá độ hiếm. Đã sở hữu → nhãn "Đã sở hữu"; thiếu xu → giá đỏ, bấm vẫn báo thiếu (Toast);
    /// đủ xu → hộp xác nhận → mua (một giao dịch save) → Toast "Đã mua!" + nút "Trang bị ngay" (không tự trang bị).
    /// </summary>
    public class ShopScreen : MonoBehaviour
    {
        private const float EquipBarReserve = 150f; // chừa chỗ dưới danh sách khi thanh "Trang bị ngay" hiện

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
        }

        private void OnDisable()
        {
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed -= Refresh;
        }

        public void Refresh()
        {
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
            // Thanh "Trang bị ngay" chỉ khi skin vừa mua còn chưa được mặc.
            var showBar = lastBought != null && data.equippedSkin != lastBought.skinId;
            equipNowBar.SetActive(showBar);
            viewport.offsetMin = new Vector2(viewport.offsetMin.x, showBar ? EquipBarReserve : 0f);
        }

        /// <summary>Chạm ô skin: đã sở hữu → không làm gì; thiếu xu → Toast (không trừ); đủ → hỏi xác nhận.</summary>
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
            var result = save.TryBuySkin(shop, skin); // Ok → save đã ghi + Changed → top bar/ô cập nhật ngay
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
