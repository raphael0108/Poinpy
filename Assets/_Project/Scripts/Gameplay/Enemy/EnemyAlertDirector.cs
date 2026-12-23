using System;
using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Gameplay
{
    public class EnemyAlertDirector : MonoBehaviour
    {
        private const int SortingOrder = 22;
        private const float MarkGap = 0.15f;

        [SerializeField] private Camera viewCamera;
        [SerializeField] private Sprite[] alertFrames;
        [SerializeField] private EnemyEdgeArrows arrows;
        [SerializeField] private EnemyFirstLineView firstLine;
        [Tooltip("Tắt ở Tutorial: chỉ hiện \"!\", không hiện dòng lần đầu gặp và không ghi save.")]
        [SerializeField] private bool announceFirstKinds = true;

        private sealed class Mark
        {
            public SpriteRenderer Renderer;
            public EnemyBase Enemy;
            public float Age;
        }

        private struct ArrowCandidate
        {
            public Vector2 Viewport;
            public float Distance;
        }

        private readonly EnemyAlertTracker tracker = new EnemyAlertTracker();
        private readonly List<Mark> marks = new List<Mark>();
        private readonly List<ArrowCandidate> candidates = new List<ArrowCandidate>();
        private readonly HashSet<string> announced = new HashSet<string>();
        private readonly List<EnemyBase> scratch = new List<EnemyBase>();

        public event Action<EnemyBase> Alerted;
        public event Action<string> FirstSighting;

        public int AlertedCount => tracker.Count;
        public int ActiveMarkCount => marks.Count;
        public int ActiveArrowCount => arrows != null ? arrows.ActiveCount : 0;
        public bool AnnounceFirstKinds => announceFirstKinds;

        public bool HasAlerted(EnemyBase enemy) => enemy != null && tracker.HasAlerted(enemy.GetInstanceID());

        private void LateUpdate()
        {
            var cam = viewCamera != null ? viewCamera : Camera.main;
            if (cam == null || !cam.orthographic)
            {
                if (arrows != null) arrows.Show(0);
                return;
            }

            var feel = FeelConfig.Current;
            var half = new Vector2(cam.orthographicSize * cam.aspect, cam.orthographicSize);
            var view = new Rect((Vector2)cam.transform.position - half, half * 2f);

            candidates.Clear();
            scratch.Clear();
            scratch.AddRange(EnemyRegistry.Items);
            foreach (var enemy in scratch)
            {
                if (enemy == null || enemy.IsDead) continue;
                var point = AlertPoint(enemy);
                var viewport = EnemyAlertRules.ToViewport(view, point);
                if (tracker.TryEnter(enemy.GetInstanceID(), viewport, feel.enemyAlertViewportMargin))
                {
                    SpawnMark(enemy);
                    Alerted?.Invoke(enemy);
                    Announce(enemy);
                }
                else if (!tracker.HasAlerted(enemy.GetInstanceID())
                         && EnemyAlertRules.WantsArrow(enemy.Behavior, view, point, feel.enemyArrowLookAhead))
                {
                    candidates.Add(new ArrowCandidate { Viewport = viewport, Distance = EnemyAlertRules.DistanceOutside(view, point) });
                }
            }

            UpdateArrows(feel);
            UpdateMarks(feel, StageGoalBanner.Blocking ? 0f : Time.deltaTime);
        }

        public float MarkAge(EnemyBase enemy)
        {
            foreach (var mark in marks)
                if (mark.Enemy == enemy) return mark.Age;
            return -1f;
        }

        private Rect? ViewportBounds(EnemyBase enemy)
        {
            if (enemy == null || enemy.IsDead) return null;
            var cam = viewCamera != null ? viewCamera : Camera.main;
            if (cam == null) return null;
            var body = enemy.GetComponent<Collider2D>();
            var bounds = body != null && body.enabled ? body.bounds : new Bounds(enemy.transform.position, Vector3.one);
            var min = cam.WorldToViewportPoint(bounds.min);
            var markTop = bounds.max.y + MarkGap + FeelConfig.Current.enemyAlertSize;
            var max = cam.WorldToViewportPoint(new Vector3(bounds.max.x, markTop, 0f));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static Vector2 AlertPoint(EnemyBase enemy)
        {
            var body = enemy.GetComponent<Collider2D>();
            return body != null && body.enabled ? (Vector2)body.bounds.center : (Vector2)enemy.transform.position;
        }

        private void UpdateArrows(FeelConfig feel)
        {
            if (arrows == null) return;
            candidates.Sort((a, b) => a.Distance.CompareTo(b.Distance));
            var count = Mathf.Min(candidates.Count, Mathf.Max(0, feel.enemyArrowMax));
            var safe = feel.enemyArrowSafeViewport;
            for (var i = 0; i < count; i++)
            {
                var pos = EnemyAlertRules.ArrowPosition(candidates[i].Viewport, safe);
                arrows.Set(i, pos, EnemyAlertRules.ArrowAngle(pos, candidates[i].Viewport));
            }
            arrows.Show(count);
        }

        private void Announce(EnemyBase enemy)
        {
            var kindId = enemy.KindId;
            if (string.IsNullOrEmpty(kindId) || announced.Contains(kindId)) return;
            var save = SaveSystem.Instance;
            var seen = save != null && save.Data != null ? save.Data.seenEnemyKinds : null;
            if (!EnemyAlertRules.IsFirstSighting(kindId, seen, announceFirstKinds)) return;
            announced.Add(kindId);
            if (firstLine != null)
                firstLine.Show(Localization.Get(EnemyAlertRules.FirstLineKey(kindId)), () => ViewportBounds(enemy),
                    () => MarkSeen(kindId), () => announced.Remove(kindId));
            else MarkSeen(kindId);
            FirstSighting?.Invoke(kindId);
        }

        private static void MarkSeen(string kindId)
        {
            var save = SaveSystem.Instance;
            if (save != null) save.MarkEnemySeen(kindId);
        }

        private void OnEnable() => GameEvents.StageStarted += OnStageStarted;

        private void OnStageStarted(int index, int total, StageType type, int biome)
        {
            if (firstLine != null) firstLine.Clear();
        }

        private void SpawnMark(EnemyBase enemy)
        {
            if (alertFrames == null || alertFrames.Length == 0 || alertFrames[0] == null) return;
            var go = new GameObject("EnemyAlert");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = alertFrames[0];
            sr.sortingOrder = SortingOrder;
            var mark = new Mark { Renderer = sr, Enemy = enemy };
            marks.Add(mark);
            Apply(mark, FeelConfig.Current);
        }

        private void UpdateMarks(FeelConfig feel, float dt)
        {
            for (var i = marks.Count - 1; i >= 0; i--)
            {
                var mark = marks[i];
                mark.Age += dt;
                if (mark.Enemy == null || mark.Enemy.IsDead || mark.Age >= feel.enemyAlertSeconds || mark.Renderer == null)
                {
                    if (mark.Renderer != null) Destroy(mark.Renderer.gameObject);
                    marks.RemoveAt(i);
                    continue;
                }
                Apply(mark, feel);
            }
        }

        private static void Apply(Mark mark, FeelConfig feel)
        {
            var sr = mark.Renderer;
            var life = Mathf.Max(0.01f, feel.enemyAlertSeconds);
            var t = mark.Age / life;
            var pop = t < 0.2f ? Mathf.Lerp(0f, feel.enemyAlertPopScale, t / 0.2f)
                : t < 0.4f ? Mathf.Lerp(feel.enemyAlertPopScale, 1f, (t - 0.2f) / 0.2f)
                : 1f;
            var native = Mathf.Max(0.0001f, Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y));
            var scale = feel.enemyAlertSize / native * pop;
            sr.transform.localScale = new Vector3(scale, scale, 1f);
            sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - t) / 0.3f));

            var body = mark.Enemy.GetComponent<Collider2D>();
            var top = body != null ? new Vector2(body.bounds.center.x, body.bounds.max.y) : (Vector2)mark.Enemy.transform.position;
            sr.transform.position = new Vector3(top.x, top.y + MarkGap + feel.enemyAlertSize * 0.5f, 0f);
        }

        private void OnDisable()
        {
            GameEvents.StageStarted -= OnStageStarted;
            foreach (var mark in marks)
                if (mark.Renderer != null) Destroy(mark.Renderer.gameObject);
            marks.Clear();
            if (arrows != null) arrows.Show(0);
        }
    }
}
