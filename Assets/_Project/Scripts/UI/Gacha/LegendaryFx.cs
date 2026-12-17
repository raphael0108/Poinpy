using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    public class LegendaryFx : MonoBehaviour
    {
        private const float RaySpin = 40f;
        private const float RayFadeIn = 0.8f;
        private const float StarSeconds = 1.1f;
        private const float TitleSeconds = 0.35f;

        [SerializeField] private CanvasGroup rays;
        [SerializeField] private RectTransform raysRoot;
        [SerializeField] private Image flash;
        [SerializeField] private RectTransform shakeTarget;
        [SerializeField] private RectTransform[] stars;
        [SerializeField] private TMP_Text title;

        private Coroutine running;
        private float raysTime;
        private bool raysOn;
        private Vector2 shakeOrigin;
        private bool shakeOriginKnown;

        public bool IsPlaying => raysOn;
        private Vector2 ShakeOrigin
        {
            get
            {
                if (!shakeOriginKnown && shakeTarget != null)
                {
                    shakeOrigin = shakeTarget.anchoredPosition;
                    shakeOriginKnown = true;
                }
                return shakeOrigin;
            }
        }

        public bool TitleVisible => title != null && title.gameObject.activeSelf;

        private void Update()
        {
            if (!raysOn) return;
            raysTime += Time.unscaledDeltaTime;
            raysRoot.localRotation = Quaternion.Euler(0f, 0f, raysTime * RaySpin);
            rays.alpha = Mathf.Clamp01(raysTime / RayFadeIn);
        }

        public void BeginBuild()
        {
            _ = ShakeOrigin;
            Stop();
            raysOn = true;
            raysTime = 0f;
            rays.gameObject.SetActive(true);
            rays.alpha = 0f;
        }

        public void Burst(bool instant)
        {
            _ = ShakeOrigin;
            if (running != null) StopCoroutine(running);
            if (instant)
            {
                ShowStatic();
                return;
            }
            running = StartCoroutine(BurstRoutine());
        }

        public void Settle()
        {
            if (running != null) StopCoroutine(running);
            running = null;
            flash.gameObject.SetActive(false);
            title.gameObject.SetActive(false);
            foreach (var star in stars) star.gameObject.SetActive(false);
            if (shakeTarget != null) shakeTarget.anchoredPosition = ShakeOrigin;
        }

        public void Stop()
        {
            if (running != null) StopCoroutine(running);
            running = null;
            raysOn = false;
            rays.gameObject.SetActive(false);
            flash.gameObject.SetActive(false);
            title.gameObject.SetActive(false);
            foreach (var star in stars) star.gameObject.SetActive(false);
            if (shakeTarget != null) shakeTarget.anchoredPosition = ShakeOrigin;
        }

        private void ShowStatic()
        {
            flash.gameObject.SetActive(false);
            title.gameObject.SetActive(true);
            title.rectTransform.localScale = Vector3.one;
            foreach (var star in stars) star.gameObject.SetActive(false);
        }

        private IEnumerator BurstRoutine()
        {
            var origin = ShakeOrigin;
            flash.gameObject.SetActive(true);
            title.gameObject.SetActive(true);
            title.rectTransform.localScale = Vector3.zero;
            foreach (var star in stars)
            {
                star.gameObject.SetActive(true);
                star.anchoredPosition = Vector2.zero;
            }

            var t = 0f;
            while (t < StarSeconds)
            {
                t += Time.unscaledDeltaTime;
                var k = Mathf.Clamp01(t / StarSeconds);

                var fa = Mathf.Clamp01(1f - t / 0.45f);
                var fc = flash.color;
                fc.a = fa;
                flash.color = fc;
                flash.gameObject.SetActive(fa > 0f);

                if (shakeTarget != null)
                {
                    var amp = Mathf.Clamp01(1f - t / 0.4f) * 18f;
                    shakeTarget.anchoredPosition = origin + new Vector2(Mathf.Sin(t * 70f), Mathf.Cos(t * 83f)) * amp;
                }

                var ts = Mathf.Clamp01(t / TitleSeconds);
                title.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(ts * Mathf.PI) * 0.25f) * ts;

                for (var i = 0; i < stars.Length; i++)
                {
                    var angle = (i / (float)stars.Length) * Mathf.PI * 2f + 0.3f * (i % 3);
                    var dist = Mathf.Lerp(80f, 520f + 90f * (i % 4), 1f - (1f - k) * (1f - k));
                    stars[i].anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * dist;
                    stars[i].localRotation = Quaternion.Euler(0f, 0f, t * (120f + 40f * (i % 3)));
                    stars[i].localScale = Vector3.one * Mathf.Lerp(1.2f, 0.4f, k);
                }
                yield return null;
            }
            ShowStatic();
            if (shakeTarget != null) shakeTarget.anchoredPosition = ShakeOrigin;
            running = null;
        }
    }
}
