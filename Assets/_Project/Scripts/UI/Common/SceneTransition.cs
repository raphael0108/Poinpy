using System;
using System.Collections;
using Poinpy.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Kiểu chuyển cảnh DUY NHẤT của game: hai tấm màn tím có viền kem trượt từ trái/phải vào giữa rồi mở ra.
    /// Dùng cho Hub ↔ Game ↔ Tutorial (<see cref="SceneLoader"/>) và giữa các ải / hồi sinh Tutorial (<see cref="ScreenFader"/> uỷ quyền vào đây).
    /// Sống qua scene (tự tạo lúc cần, không cần dựng scene), chạy theo thời gian thật. Mỗi chiều <c>FeelConfig.wipeSeconds</c> (~0.2s → tổng ~0.4s);
    /// chỉ chặn chạm trong lúc màn còn che, mở xong là thả ngay.
    /// Bàn giao: sau khi scene mới load, 2 frame đầu để Director của scene "nhận" màn (SetClosed/Animate) – không ai nhận thì mở màn ra.
    /// </summary>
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
        private float progress; // 0 = mở hẳn, 1 = che kín

        /// <summary>Tiến độ che màn 0..1 (test).</summary>
        public float Progress => progress;

        public bool IsClosed => progress >= 0.999f;

        /// <summary>Đã tạo chưa (không tự tạo).</summary>
        public static SceneTransition Existing => instance;

        /// <summary>Lấy (tạo nếu chưa có) bộ chuyển cảnh.</summary>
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

        /// <summary>Đặt ngay (không chạy): che kín / mở hẳn. Hủy mọi chuyển động đang chạy (nhận quyền).</summary>
        public void SetClosed(bool closed)
        {
            version++;
            progress = closed ? 1f : 0f;
            Apply();
        }

        /// <summary>Chạy tới <paramref name="target"/> (0 mở, 1 che) trong <paramref name="seconds"/> giây thời gian thật. Chuyển động mới huỷ chuyển động cũ.</summary>
        public IEnumerator Animate(float target, float seconds)
        {
            var mine = ++version;
            var start = progress;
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

        /// <summary>Đóng màn → load scene → bàn giao 2 frame → mở màn (nếu scene mới không nhận). <paramref name="loaded"/> gọi khi scene đã load xong.</summary>
        public void LoadScene(SceneId id, Action loaded, Action failed)
        {
            StartCoroutine(LoadRoutine(id, loaded, failed));
        }

        private IEnumerator LoadRoutine(SceneId id, Action loaded, Action failed)
        {
            var seconds = FeelConfig.Current.wipeSeconds;
            // Boot không có gì để che: đóng ngay để Hub "mở ra" từ màn kín.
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
            if (version == claimed) yield return Animate(0f, seconds); // scene không nhận màn → mở ra
        }

        private void Apply()
        {
            if (root == null) return;
            var open = progress <= 0.0005f;
            left.gameObject.SetActive(!open);
            right.gameObject.SetActive(!open);
            group.blocksRaycasts = !open;
            if (open) return;

            var eased = progress * progress * (3f - 2f * progress); // smoothstep
            var half = root.rect.width * 0.5f + Overlap + FeelConfig.Current.wipeEdgeSize;
            var slide = (1f - eased) * half;
            // Viền kem chỉ thấy lúc tấm màn đang trượt; che kín thì mờ đi (không để vạch kem giữa màn hình).
            var edgeColor = FeelConfig.Current.wipeEdgeColor;
            edgeColor.a *= Mathf.Clamp01((1f - progress) * 12f);
            leftEdge.color = rightEdge.color = edgeColor;
            left.anchoredPosition = new Vector2(-slide, 0f);
            right.anchoredPosition = new Vector2(slide, 0f);
        }
    }
}
