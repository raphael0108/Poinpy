using System.Collections.Generic;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    public static class EnemyAlertRules
    {
        public static bool InView(Vector2 viewport, float margin) =>
            viewport.x >= margin && viewport.x <= 1f - margin && viewport.y >= margin && viewport.y <= 1f - margin;

        public static float DistanceOutside(Rect view, Vector2 point)
        {
            var dx = Mathf.Max(view.xMin - point.x, 0f, point.x - view.xMax);
            var dy = Mathf.Max(view.yMin - point.y, 0f, point.y - view.yMax);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        public static bool WantsArrow(EnemyBehavior behavior, Rect view, Vector2 point, float lookAhead)
        {
            if (behavior != EnemyBehavior.Flyer || view.Contains(point) || point.y < view.yMin) return false;
            return DistanceOutside(view, point) <= lookAhead;
        }

        public static Vector2 ToViewport(Rect view, Vector2 point) =>
            new Vector2((point.x - view.xMin) / view.width, (point.y - view.yMin) / view.height);

        public static Vector2 ArrowPosition(Vector2 enemyViewport, Rect safe)
        {
            var c = safe.center;
            var d = enemyViewport - c;
            if (d.sqrMagnitude < 1e-8f) return c;
            var t = 1f;
            if (d.x > 0f) t = Mathf.Min(t, (safe.xMax - c.x) / d.x);
            else if (d.x < 0f) t = Mathf.Min(t, (safe.xMin - c.x) / d.x);
            if (d.y > 0f) t = Mathf.Min(t, (safe.yMax - c.y) / d.y);
            else if (d.y < 0f) t = Mathf.Min(t, (safe.yMin - c.y) / d.y);
            var p = c + d * t;
            return new Vector2(Mathf.Clamp(p.x, safe.xMin, safe.xMax), Mathf.Clamp(p.y, safe.yMin, safe.yMax));
        }

        public static float ArrowAngle(Vector2 from, Vector2 to)
        {
            var d = to - from;
            return d.sqrMagnitude < 1e-8f ? 90f : Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        }

        public static bool IsFirstSighting(string kindId, ICollection<string> seenKinds, bool announce) =>
            announce && !string.IsNullOrEmpty(kindId) && (seenKinds == null || !seenKinds.Contains(kindId));

        public static string FirstLineKey(string kindId) => $"enemy.first.{kindId.ToLowerInvariant()}";
    }

    public sealed class EnemyAlertTracker
    {
        private readonly HashSet<int> alerted = new HashSet<int>();

        public int Count => alerted.Count;

        public bool HasAlerted(int id) => alerted.Contains(id);

        public bool TryEnter(int id, Vector2 viewport, float margin) =>
            EnemyAlertRules.InView(viewport, margin) && alerted.Add(id);

        public void Clear() => alerted.Clear();
    }
}
