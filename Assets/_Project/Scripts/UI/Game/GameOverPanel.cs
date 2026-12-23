using System;
using Poinpy.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    public class GameOverPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button homeButton;
        [Tooltip("Ruy băng 'Kỷ lục mới!' – chỉ hiện khi run vừa chơi phá kỷ lục điểm.")]
        [SerializeField] private GameObject newRecordBadge;

        private readonly AchievementPopupLayer.HoldToken popupHold = new AchievementPopupLayer.HoldToken();

        public event Action RestartClicked;
        public event Action HomeClicked;

        public bool NewRecordVisible => newRecordBadge != null && newRecordBadge.activeSelf;

        private void Awake()
        {
            restartButton.onClick.AddListener(() => RestartClicked?.Invoke());
            homeButton.onClick.AddListener(() => HomeClicked?.Invoke());
        }

        public void Show(int score, int coins, bool newRecord = false)
        {
            scoreText.text = $"{Localization.Get("gameover.score")}: {CoinFormat.Short(score)}";
            coinsText.text = $"{Localization.Get("gameover.coins")}: {CoinFormat.Short(coins)}";
            if (newRecordBadge != null) newRecordBadge.SetActive(newRecord);
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        private void OnEnable() => popupHold.Set(true);

        private void OnDisable() => popupHold.Set(false);
    }
}
