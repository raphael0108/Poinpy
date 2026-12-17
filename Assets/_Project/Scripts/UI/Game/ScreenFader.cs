using System.Collections;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.UI
{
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
