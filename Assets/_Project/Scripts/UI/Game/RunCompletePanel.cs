using System;
using Poinpy.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>Thắng trọn run: tổng điểm, coin nhận (đã ×2), Huy hiệu, Chơi lại / Về sảnh.</summary>
    public class RunCompletePanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text badgesText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button homeButton;
        [Tooltip("Ruy băng 'Kỷ lục mới!'.")]
        [SerializeField] private GameObject newRecordBadge;

        private bool holdingPopups;

        public event Action RestartClicked;
        public event Action HomeClicked;

        public bool NewRecordVisible => newRecordBadge != null && newRecordBadge.activeSelf;

        private void Awake()
        {
            restartButton.onClick.AddListener(() => RestartClicked?.Invoke());
            homeButton.onClick.AddListener(() => HomeClicked?.Invoke());
        }

        public void Show(int score, int coins, int badges, bool newRecord = false)
        {
            scoreText.text = Localization.Format("runcomplete.score", CoinFormat.Short(score));
            coinsText.text = Localization.Format("runcomplete.coins", CoinFormat.Short(coins));
            badgesText.text = Localization.Format("runcomplete.badges", badges);
            if (newRecordBadge != null) newRecordBadge.SetActive(newRecord);
            gameObject.SetActive(true);
            HoldPopups(true);
        }

        public void Hide()
        {
            HoldPopups(false);
            gameObject.SetActive(false);
        }

        private void OnDisable() => HoldPopups(false);

        /// <summary>Popup thành tựu không được đè chữ "Hoàn thành!": chờ trong hàng đợi tới khi bảng đóng.</summary>
        private void HoldPopups(bool hold)
        {
            if (holdingPopups == hold) return;
            holdingPopups = hold;
            if (hold) AchievementPopupLayer.Hold(); else AchievementPopupLayer.Release();
        }
    }
}
