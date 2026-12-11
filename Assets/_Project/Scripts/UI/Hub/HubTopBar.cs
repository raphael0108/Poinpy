using Poinpy.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>Thanh trên Hub: Fruit Coin, Huy hiệu (chỉ hiển thị số), nút Cài đặt. Nghe <see cref="SaveSystem.Changed"/>.</summary>
    public class HubTopBar : MonoBehaviour
    {
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text badgesText;
        [SerializeField] private Button settingsButton;

        private bool frozen;

        /// <summary>Giữ nguyên số đang hiện (Gacha đang quay: không lộ kết quả qua số xu); tắt thì làm tươi ngay.</summary>
        public bool Frozen
        {
            get => frozen;
            set
            {
                if (frozen == value) return;
                frozen = value;
                if (!frozen) Refresh();
            }
        }

        public Button SettingsButton => settingsButton;
        public string CoinsLabel => coinsText.text;

        private void OnEnable()
        {
            Refresh();
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed += Refresh;
        }

        private void OnDisable()
        {
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed -= Refresh;
        }

        public void Refresh()
        {
            if (frozen) return;
            var data = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            coinsText.text = CoinFormat.Short(data != null ? data.coins : 0);
            badgesText.text = CoinFormat.Short(data != null ? data.badges : 0);
        }
    }
}
