using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>Một dòng thành tựu: tên, mô tả, thanh tiến độ, thưởng xu, nút Nhận / nhãn "Đã nhận".</summary>
    public class AchievementRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private UiProgressBar progressBar;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text rewardText;
        [SerializeField] private Button claimButton;
        [SerializeField] private GameObject claimedLabel;

        public string Id { get; private set; }
        public Button ClaimButton => claimButton;
        public bool ClaimVisible => claimButton != null && claimButton.gameObject.activeSelf;
        public bool ClaimedVisible => claimedLabel != null && claimedLabel.activeSelf;
        public float Progress01 => progressBar != null ? progressBar.Value : 0f;
        public string Name => nameText != null ? nameText.text : string.Empty;
        public string RewardLabel => rewardText != null ? rewardText.text : string.Empty;

        public void Bind(string id, string title, string description, int progress, int threshold, int reward, bool unlocked, bool claimed,
            Action<string> onClaim)
        {
            Id = id;
            nameText.text = title;
            descriptionText.text = description;
            progressBar.Value = threshold > 0 ? Mathf.Clamp01((float)progress / threshold) : 1f;
            progressText.text = $"{progress}/{threshold}";
            rewardText.text = $"+{reward}";
            claimButton.onClick.RemoveAllListeners();
            claimButton.onClick.AddListener(() => onClaim?.Invoke(id));
            claimButton.gameObject.SetActive(unlocked && !claimed);
            claimedLabel.SetActive(claimed);
        }
    }
}
