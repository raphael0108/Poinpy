using System;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    public class PausePanel : MonoBehaviour
    {
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button homeButton;
        [Tooltip("Popup Cài đặt dùng chung (không có 'Xem lại hướng dẫn' trong trận). Nằm sau bảng này trong thứ tự sibling để phủ lên.")]
        [SerializeField] private PopupAnimator settingsPopup;
        [SerializeField] private Button settingsCloseButton;

        public event Action ResumeClicked;
        public event Action RestartClicked;
        public event Action HomeClicked;

        public bool IsSettingsOpen => settingsPopup != null && settingsPopup.IsOpen;

        private void Awake()
        {
            resumeButton.onClick.AddListener(() => ResumeClicked?.Invoke());
            restartButton.onClick.AddListener(() => RestartClicked?.Invoke());
            homeButton.onClick.AddListener(() => HomeClicked?.Invoke());
            if (settingsPopup == null) return;
            settingsButton.onClick.AddListener(settingsPopup.Open);
            settingsCloseButton.onClick.AddListener(settingsPopup.Close);
        }

        private void OnDisable() => CloseSettings();

        public void Show() => gameObject.SetActive(true);

        public void Hide() => gameObject.SetActive(false);

        public bool CloseSettings()
        {
            if (!IsSettingsOpen) return false;
            settingsPopup.Close();
            return true;
        }
    }
}
