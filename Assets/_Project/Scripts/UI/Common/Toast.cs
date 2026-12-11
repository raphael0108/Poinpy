using System.Collections;
using Poinpy.Core;
using TMPro;
using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>Thông báo nổi ngắn ("Sắp ra mắt", "Không đủ xu"): hiện rồi mờ dần, không chặn bấm.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class Toast : MonoBehaviour
    {
        private const float HoldSeconds = 1.4f;
        private const float FadeSeconds = 0.3f;

        [SerializeField] private TMP_Text label;

        private CanvasGroup group;
        private Coroutine running;

        public bool IsShowing => gameObject.activeSelf;
        public string CurrentText => label != null ? label.text : string.Empty;

        public void ShowKey(string key) => Show(Localization.Get(key));

        public void Show(string message)
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            label.text = message;
            gameObject.SetActive(true);
            if (running != null) StopCoroutine(running);
            running = StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            group.alpha = 1f;
            var t = 0f;
            while (t < HoldSeconds) { t += Time.unscaledDeltaTime; yield return null; }
            t = 0f;
            while (t < FadeSeconds) { t += Time.unscaledDeltaTime; group.alpha = 1f - t / FadeSeconds; yield return null; }
            running = null;
            gameObject.SetActive(false);
        }
    }
}
