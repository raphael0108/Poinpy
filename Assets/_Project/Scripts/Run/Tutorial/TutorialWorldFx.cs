using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Hiệu ứng thế giới của scene Tutorial, vẽ bằng strip của gói Tutorial, chạy theo thời gian thật
    /// (vẫn nhấp nháy khi khung dừng cảnh báo bẫy làm timeScale ≈ 0):
    /// <b>TUT_Hazard_Warning</b> nhấp trên từng bẫy suốt bước Bẫy; <b>TUT_Fruit_Collect</b> khi ăn quả; <b>TUT_Stage_Clear</b> khi chạm Cổng.
    /// <see cref="TutorialDirector"/> gọi <see cref="Bind"/> sau khi tạo <see cref="TutorialFlow"/>. Đây là hiệu ứng hướng dẫn nên
    /// KHÔNG bị tắt theo Chất lượng đồ hoạ. Số liệu ở <see cref="FeelConfig"/>.
    /// </summary>
    public class TutorialWorldFx : MonoBehaviour
    {
        private const int SortingOrder = 22;

        [SerializeField] private Sprite[] hazardWarning;
        [SerializeField] private Sprite[] fruitCollect;
        [SerializeField] private Sprite[] stageClear;

        private sealed class Flip
        {
            public SpriteRenderer Renderer;
            public Sprite[] Frames;
            public float Fps;
            public float Age;
            public float Life;          // <= 0: lặp tới khi bị gỡ
            public float Size;          // cạnh lớn nhất của hình trong thế giới (đơn vị)
            public Transform Follow;    // bám theo (bẫy di động)
            public Collider2D FollowBounds;
        }

        private readonly List<Flip> active = new List<Flip>();
        private readonly List<Flip> warnings = new List<Flip>();
        private TutorialFlow flow;

        /// <summary>Số hình cảnh báo bẫy đang hiện (test).</summary>
        public int WarningCount => warnings.Count;

        /// <summary>Tổng số hiệu ứng đang chạy (cảnh báo + quả + Cổng).</summary>
        public int ActiveCount => active.Count;

        /// <summary>Tổng số lần đã phát từng loại (test): quả, Cổng.</summary>
        public int FruitFxCount { get; private set; }
        public int ClearFxCount { get; private set; }

        public void Bind(TutorialFlow tutorialFlow)
        {
            Unbind();
            flow = tutorialFlow;
            if (flow == null) return;
            flow.StepStarted += OnStepStarted;
            flow.StepCompleted += OnStepEnded;
            flow.Finished += OnFinished;
        }

        private void Unbind()
        {
            if (flow == null) return;
            flow.StepStarted -= OnStepStarted;
            flow.StepCompleted -= OnStepEnded;
            flow.Finished -= OnFinished;
            flow = null;
        }

        private void OnEnable()
        {
            GameEvents.FruitCollected += OnFruit;
            GameEvents.PortalReached += OnPortal;
        }

        private void OnDisable()
        {
            GameEvents.FruitCollected -= OnFruit;
            GameEvents.PortalReached -= OnPortal;
        }

        private void OnDestroy() => Unbind();

        private void OnStepStarted(TutorialStepSpec step)
        {
            ClearWarnings();
            if (step.id == TutorialStepId.Hazard) ShowHazardWarnings();
        }

        private void OnStepEnded(TutorialStepSpec step) => ClearWarnings();

        private void OnFinished(bool skipped) => ClearWarnings();

        private void ShowHazardWarnings()
        {
            var feel = FeelConfig.Current;
            foreach (var hazard in FindObjectsOfType<Hazard>())
            {
                var bounds = hazard.GetComponent<Collider2D>();
                var size = bounds != null ? Mathf.Max(bounds.bounds.size.x, bounds.bounds.size.y) : 1f;
                var flip = Spawn(hazardWarning, hazard.transform.position, Mathf.Max(0.6f, size * feel.tutorialWarnScale), 0f, feel.tutorialWarnFps);
                if (flip == null) continue;
                flip.Follow = hazard.transform;
                flip.FollowBounds = bounds;
                warnings.Add(flip);
            }
        }

        private void ClearWarnings()
        {
            foreach (var flip in warnings) Remove(flip);
            warnings.Clear();
        }

        private void OnFruit(FruitType type, Vector3 position) =>
            Spawn(fruitCollect, position, 1.1f, FeelConfig.Current.tutorialFxSeconds, 12f, countFruit: true);

        private void OnPortal()
        {
            var portal = FindObjectOfType<Portal>();
            if (portal == null) return;
            Spawn(stageClear, portal.Center, 2.2f, FeelConfig.Current.tutorialFxSeconds * 1.6f, 10f, countClear: true);
        }

        private Flip Spawn(Sprite[] frames, Vector3 position, float size, float life, float fps, bool countFruit = false, bool countClear = false)
        {
            if (frames == null || frames.Length == 0) return null;
            if (countFruit) FruitFxCount++;
            if (countClear) ClearFxCount++;
            var go = new GameObject("TutorialFx");
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = SortingOrder;
            var flip = new Flip { Renderer = sr, Frames = frames, Fps = fps, Life = life, Size = size };
            Apply(flip);
            active.Add(flip);
            return flip;
        }

        private void Remove(Flip flip)
        {
            if (flip.Renderer != null) Destroy(flip.Renderer.gameObject);
            active.Remove(flip);
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            for (var i = active.Count - 1; i >= 0; i--)
            {
                var flip = active[i];
                flip.Age += dt;
                if (flip.Life > 0f && flip.Age >= flip.Life)
                {
                    Remove(flip);
                    continue;
                }
                Apply(flip);
            }
        }

        private static void Apply(Flip flip)
        {
            if (flip.Renderer == null) return;
            var count = flip.Frames.Length;
            var index = flip.Life > 0f
                ? Mathf.Min(count - 1, (int)(flip.Age * flip.Fps)) // chạy một lần rồi giữ frame cuối tới khi hết hạn
                : (int)(flip.Age * flip.Fps) % count;
            var sprite = flip.Frames[index];
            flip.Renderer.sprite = sprite;
            if (flip.Follow != null)
                flip.Renderer.transform.position = flip.FollowBounds != null ? flip.FollowBounds.bounds.center : flip.Follow.position;

            var native = Mathf.Max(0.0001f, Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
            var scale = flip.Size / native;
            if (flip.Life > 0f)
            {
                var fade = Mathf.Clamp01((flip.Life - flip.Age) / (flip.Life * 0.35f));
                flip.Renderer.color = new Color(1f, 1f, 1f, fade);
            }
            flip.Renderer.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
