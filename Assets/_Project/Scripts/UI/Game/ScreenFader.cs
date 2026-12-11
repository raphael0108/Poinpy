using System.Collections;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>
    /// Cửa vào chuyển cảnh trong scene (giữa các ải, hồi sinh Tutorial): uỷ quyền cho <see cref="SceneTransition"/> để mọi nơi dùng CÙNG một kiểu wipe.
    /// Thời lượng lấy từ <c>FeelConfig.wipeSeconds</c> (tham số giây của lời gọi cũ bị bỏ qua). Dùng thời gian thật.
    /// Component giữ lại để scene cũ không phải dựng lại; lớp phủ đen cũ luôn trong suốt.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ScreenFader : MonoBehaviour
    {
        private CanvasGroup group;

        public bool IsBlack => SceneTransition.Existing != null && SceneTransition.Existing.IsClosed;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
        }

        public void SetBlack(bool black) => SceneTransition.Ensure().SetClosed(black);

        public IEnumerator FadeTo(float targetAlpha, float seconds) =>
            SceneTransition.Ensure().Animate(targetAlpha >= 0.5f ? 1f : 0f, FeelConfig.Current.wipeSeconds);

        public IEnumerator FadeOut(float seconds) => FadeTo(1f, seconds);

        public IEnumerator FadeIn(float seconds) => FadeTo(0f, seconds);
    }
}
