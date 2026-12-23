using Poinpy.Core;
using Poinpy.Meta;
using TMPro;
using UnityEngine;

namespace Poinpy.UI
{
    public class HubSkinInfo : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text rarityText;
        [SerializeField] private RarityFrame rarityFrame;
        [SerializeField] private SkinBuffPanel buffPanel;
        [Header("Dự phòng khi mở thẳng scene Hub (không qua Boot)")]
        [SerializeField] private GameBalance balance;
        [SerializeField] private SkinCatalog catalog;
        [SerializeField] private RarityTheme theme;

        public string NameLabel => nameText.text;
        public string RarityLabel => rarityText.text;

        private void OnEnable()
        {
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
            var b = Bootstrap.Balance != null ? Bootstrap.Balance : balance;
            if (b == null) return;
            var skins = Bootstrap.SkinCatalog != null ? Bootstrap.SkinCatalog : catalog;
            var equipped = SaveSystem.Instance != null ? SaveSystem.Instance.Data.equippedSkin : SaveData.DefaultSkinId;
            var loadout = SkinLoadout.From(b, equipped);
            var def = skins != null ? skins.Find(loadout.SkinId) : null;

            nameText.text = def != null ? Localization.Get(def.nameKey) : loadout.SkinId;
            var style = theme != null ? theme.Get(loadout.Rarity) : null;
            if (style != null)
            {
                rarityText.text = Localization.Get(style.nameKey);
                rarityText.color = style.frameColor;
                rarityFrame.Apply(style);
            }
            buffPanel.Show(loadout);
        }
    }
}
