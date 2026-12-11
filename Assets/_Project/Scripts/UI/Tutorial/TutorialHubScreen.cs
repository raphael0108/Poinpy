using Poinpy.Core;
using Poinpy.Run;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Tutorial Hub: 5 bài luyện tập + "Chơi toàn bộ". Bài/Replay chạy scene Tutorial ở mode Lesson/Replay (không ghi save)
    /// rồi quay về Hub mở lại màn này. Dấu OK = bài đã xong trong phiên (không lưu).
    /// </summary>
    public class TutorialHubScreen : MonoBehaviour
    {
        [SerializeField] private Button[] lessonButtons;
        [Tooltip("Dấu OK của từng bài (cùng thứ tự lessonButtons).")]
        [SerializeField] private GameObject[] doneBadges;
        [SerializeField] private Button playAllButton;

        private bool wired;

        public Button[] LessonButtons => lessonButtons;
        public Button PlayAllButton => playAllButton;

        private void Wire()
        {
            if (wired) return;
            wired = true;
            for (var i = 0; i < lessonButtons.Length; i++)
            {
                var lesson = i;
                lessonButtons[i].onClick.AddListener(() => Begin(TutorialMode.Lesson, lesson));
            }
            playAllButton.onClick.AddListener(() => Begin(TutorialMode.Replay, -1));
        }

        private void OnEnable()
        {
            Wire();
            for (var i = 0; i < doneBadges.Length; i++) doneBadges[i].SetActive(TutorialProgress.IsLessonDone(i));
            SetInteractable(true);
        }

        private void SetInteractable(bool value)
        {
            foreach (var button in lessonButtons) button.interactable = value;
            playAllButton.interactable = value;
        }

        private void Begin(TutorialMode mode, int lesson)
        {
            SetInteractable(false); // chặn bấm đúp khi đang load
            TutorialLauncher.Begin(mode, lesson);
            if (SceneLoader.Load(SceneId.Tutorial)) return;
            TutorialLauncher.Clear();
            SetInteractable(true);
        }
    }
}
