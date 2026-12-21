using System;
using System.Collections;
using Poinpy.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Poinpy.UI
{
    public sealed class SceneTransition : MonoBehaviour
    {
        private const int SortingOrder = 5000;
        private const int HandOverFrames = 2;
        private const float Overlap = 4f;

        private static SceneTransition instance;

        private RectTransform root;
        private RectTransform left;
        private RectTransform right;
        private Image leftEdge;
        private Image rightEdge;
        private CanvasGroup group;
        private int version;
        private float progress;
        private bool opening;

        public float Progress => progress;

        public bool IsClosed => progress >= 0.999f;

        public static SceneTransition Existing => instance;

        public static SceneTransition Ensure()
        {
            if (instance != null) return instance;
            var go = new GameObject("SceneTransition", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SceneTransition>();
            instance.Build();
            return instance;
        }

        private void Build()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            group = GetComponent<CanvasGroup>();
            root = (RectTransform)transform;

            var feel = FeelConfig.Current;
            left = BuildCurtain("Left", true, feel, out leftEdge);
            right = BuildCurtain("Right", false, feel, out rightEdge);
            Apply();
        }

        private RectTransform BuildCurtain(string name, bool isLeft, FeelConfig feel, out Image edgeImage)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(transform, false);
            rt.anchorMin = new Vector2(isLeft ? 0f : 0.5f, 0f);
            rt.anchorMax = new Vector2(isLeft ? 0.5f : 1f, 1f);
            rt.offsetMin = new Vector2(isLeft ? 0f : -Overlap, 0f);
            rt.offsetMax = new Vector2(isLeft ? Overlap : 0f, 0f);
            var image = go.GetComponent<Image>();
            image.color = feel.wipeColor;
            image.raycastTarget = true;

            var edge = new GameObject("Edge", typeof(RectTransform), typeof(Image));
            var ert = (RectTransform)edge.transform;
            ert.SetParent(rt, false);
            ert.anchorMin = new Vector2(isLeft ? 1f : 0f, 0f);
            ert.anchorMax = new Vector2(isLeft ? 1f : 0f, 1f);
            ert.pivot = new Vector2(isLeft ? 1f : 0f, 0.5f);
            ert.sizeDelta = new Vector2(feel.wipeEdgeSize, 0f);
            ert.anchoredPosition = Vector2.zero;
            edgeImage = edge.GetComponent<Image>();
            edgeImage.color = feel.wipeEdgeColor;
            edgeImage.raycastTarget = false;
            return rt;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        public void SetClosed(bool closed)
        {
            version++;
            opening = false;
            progress = closed ? 1f : 0f;
            Apply();
        }

        public IEnumerator Animate(float target, float seconds)
        {
            var mine = ++version;
            var start = progress;
            opening = target < start;
            var t = 0f;
            seconds = Mathf.Max(0.01f, seconds);
            while (t < seconds)
            {
                if (mine != version) yield break;
                t += Time.unscaledDeltaTime;
                progress = Mathf.Lerp(start, target, Mathf.Clamp01(t / seconds));
                Apply();
                yield return null;
            }
            if (mine != version) yield break;
            progress = target;
            Apply();
        }

        public void LoadScene(SceneId id, Action loaded, Action failed)
        {
            StartCoroutine(LoadRoutine(id, loaded, failed));
        }

        private IEnumerator LoadRoutine(SceneId id, Action loaded, Action failed)
        {
            var seconds = FeelConfig.Current.wipeSeconds;
            if (SceneManager.GetActiveScene().name == nameof(SceneId.Boot)) SetClosed(true);
            else yield return Animate(1f, seconds);

            var claimed = version;
            var op = SceneManager.LoadSceneAsync(SceneLoader.GetSceneName(id), LoadSceneMode.Single);
            if (op == null)
            {
                SetClosed(false);
                failed?.Invoke();
                yield break;
            }
            while (!op.isDone) yield return null;
            loaded?.Invoke();

            for (var i = 0; i < HandOverFrames; i++) yield return null;
            if (version == claimed) yield return Animate(0f, seconds);
        }

        private void Apply()
        {
            if (root == null) return;
            var open = progress <= 0.0005f;
            left.gameObject.SetActive(!open);
            right.gameObject.SetActive(!open);
            group.blocksRaycasts = !open && !opening;
            if (open) return;

            var eased = progress * progress * (3f - 2f * progress);
            var half = root.rect.width * 0.5f + Overlap + FeelConfig.Current.wipeEdgeSize;
            var slide = (1f - eased) * half;
            var edgeColor = FeelConfig.Current.wipeEdgeColor;
            edgeColor.a *= Mathf.Clamp01((1f - progress) * 12f);
            leftEdge.color = rightEdge.color = edgeColor;
            left.anchoredPosition = new Vector2(-slide, 0f);
            right.anchoredPosition = new Vector2(slide, 0f);
        }
    }
}
