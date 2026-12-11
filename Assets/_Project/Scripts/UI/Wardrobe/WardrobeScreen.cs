using Poinpy.Core;
using Poinpy.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Tủ đồ: xem trước skin đang chọn chạy Idle + tên + độ hiếm + buff, nút Trang bị / nhãn Đang mặc / Chưa sở hữu,
    /// lưới 8 ô (chưa sở hữu = tối + khoá). Mở màn thì chọn sẵn skin đang mặc.
    /// </summary>
    public class WardrobeScreen : MonoBehaviour
    {
        [SerializeField] private SkinCardView[] cards;
        [SerializeField] private UiSpriteFlipbook previewFlipbook;
        [SerializeField] private Image previewImage;
        [SerializeField] private RarityFrame previewFrame;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text rarityText;
        [SerializeField] private SkinBuffPanel buffPanel;
        [SerializeField] private Button equipButton;
        [SerializeField] private GameObject statusRoot;
        [SerializeField] private TMP_Text statusText;
        [Header("Dự phòng khi mở thẳng scene Hub (không qua Boot)")]
        [SerializeField] private GameBalance balance;
        [SerializeField] private SkinCatalog catalog;
        [SerializeField] private RarityTheme theme;

        private static readonly Color EquippedColor = new Color(0.25f, 0.65f, 0.35f, 1f);
        private static readonly Color LockedPreview = new Color(SkinCardView.LockedBrightness, SkinCardView.LockedBrightness, SkinCardView.LockedBrightness, 1f);

        private string selectedId;
        private bool wired;

        public SkinCardView[] Cards => cards;
        public string SelectedSkinId => selectedId;
        public bool EquipButtonVisible => equipButton.gameObject.activeSelf;
        public string StatusLabel => statusRoot.activeSelf ? statusText.text : string.Empty;

        private GameBalance Balance => Bootstrap.Balance != null ? Bootstrap.Balance : balance;
        private SkinCatalog Catalog => Bootstrap.SkinCatalog != null ? Bootstrap.SkinCatalog : catalog;

        private void Wire()
        {
            if (wired) return;
            wired = true;
            var skins = Catalog;
            for (var i = 0; i < cards.Length; i++)
            {
                var skin = skins != null && i < skins.Count ? skins.Skins[i] : null;
                cards[i].gameObject.SetActive(skin != null);
                if (skin == null) continue;
                cards[i].Bind(skin, theme != null ? theme.Get(skin.rarity) : null);
                var captured = skin;
                cards[i].OnClick.AddListener(() => Select(captured.skinId));
            }
            equipButton.onClick.AddListener(EquipSelected);
        }

        private void OnEnable()
        {
            Wire();
            selectedId = SaveSystem.Instance != null ? SaveSystem.Instance.Data.equippedSkin : SaveData.DefaultSkinId;
            Refresh();
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed += Refresh;
        }

        private void OnDisable()
        {
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed -= Refresh;
        }

        public void Select(string skinId)
        {
            selectedId = skinId;
            Refresh();
        }

        public void Refresh()
        {
            var skins = Catalog;
            var b = Balance;
            var data = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            if (skins == null || b == null || data == null) return;
            var selected = skins.Find(selectedId) ?? skins.Find(data.equippedSkin) ?? skins.Default(b);
            if (selected == null) return;
            selectedId = selected.skinId;

            foreach (var card in cards)
            {
                var skin = card.Skin;
                if (skin == null) continue;
                var owned = SkinInventory.Owns(data, skin.skinId);
                card.SetLocked(!owned);
                card.SetSelected(skin.skinId == selectedId);
                if (owned && skin.skinId == data.equippedSkin) card.SetStatus(Localization.Get("wardrobe.equipped"), EquippedColor);
                else card.HideStatus();
            }

            var selectedOwned = SkinInventory.Owns(data, selected.skinId);
            previewFlipbook.Play(selected.idleFrames, selected.idleFps);
            previewImage.color = selectedOwned ? Color.white : LockedPreview;
            nameText.text = Localization.Get(selected.nameKey);
            var style = theme != null ? theme.Get(selected.rarity) : null;
            if (style != null)
            {
                rarityText.text = Localization.Get(style.nameKey);
                rarityText.color = style.frameColor;
                previewFrame.Apply(style);
            }
            buffPanel.Show(SkinLoadout.From(b, selected.skinId));

            var equipped = selectedOwned && selected.skinId == data.equippedSkin;
            equipButton.gameObject.SetActive(selectedOwned && !equipped);
            statusRoot.SetActive(!selectedOwned || equipped);
            statusText.text = Localization.Get(equipped ? "wardrobe.equipped" : "wardrobe.locked");
        }

        private void EquipSelected()
        {
            var save = SaveSystem.Instance;
            if (save == null || string.IsNullOrEmpty(selectedId)) return;
            save.TryEquipSkin(Catalog, selectedId); // Changed → Refresh + bệ Hub đổi ngay
        }
    }
}
