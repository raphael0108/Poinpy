using System.Collections;
using System.Collections.Generic;
using Poinpy.Core;
using TMPro;
using UnityEngine;

namespace Poinpy.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public class EnemyFirstLineView : MonoBehaviour
    {
        private const float FadeSeconds = 0.3f;

        [SerializeField] private TMP_Text label;

        private readonly Queue<string> pending = new Queue<string>();
        private CanvasGroup group;
        private Coroutine running;

        public bool IsShowing => gameObject.activeSelf;
        public string CurrentText => label != null ? label.text : string.Empty;
        public int PendingCount => pending.Count;

        public void Show(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            pending.Enqueue(message);
            if (running != null) return;
            gameObject.SetActive(true);
            running = StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            while (pending.Count > 0)
            {
                label.text = pending.Dequeue();
                group.alpha = 1f;
                var hold = FeelConfig.Current.enemyFirstLineSeconds;
                var t = 0f;
                while (t < hold) { t += Time.unscaledDeltaTime; yield return null; }
                t = 0f;
                while (t < FadeSeconds) { t += Time.unscaledDeltaTime; group.alpha = 1f - t / FadeSeconds; yield return null; }
            }
            running = null;
            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            running = null;
            pending.Clear();
        }
    }
}
