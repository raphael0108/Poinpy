using System;
using System.Collections.Generic;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
    public class TutorialZone : MonoBehaviour
    {
        public const float BottomMargin = 0.25f;

        private static readonly List<TutorialZone> all = new List<TutorialZone>();

        [SerializeField] private int zoneId;
        [SerializeField] private Vector2 halfSize;

        public int ZoneId => zoneId;
        public static IReadOnlyList<TutorialZone> All => all;

        public static event Action<int> Entered;

        public Rect WorldRect
        {
            get
            {
                var p = transform.position;
                return new Rect(p.x - halfSize.x, p.y - BottomMargin, halfSize.x * 2f, halfSize.y * 2f);
            }
        }

        public Vector3 RespawnPoint => transform.position;

        public static TutorialZone Create(Transform parent, Vector3 localBottomCenter, int id, Vector2Int travel)
        {
            var go = new GameObject($"Zone{id}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localBottomCenter;
            var zone = go.AddComponent<TutorialZone>();
            zone.zoneId = id;
            zone.halfSize = new Vector2(travel.x + 0.5f, (travel.y + BottomMargin) * 0.5f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(zone.halfSize.x * 2f, zone.halfSize.y * 2f);
            box.offset = new Vector2(0f, zone.halfSize.y - BottomMargin);
            return zone;
        }

        private void OnEnable() => all.Add(this);

        private void OnDisable() => all.Remove(this);

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerLife>() != null) Entered?.Invoke(zoneId);
        }

        public bool ContainsFeet(Vector2 feet, float xTolerance = 0.1f)
        {
            var r = WorldRect;
            return feet.x >= r.xMin - xTolerance && feet.x <= r.xMax + xTolerance && feet.y >= r.yMin && feet.y <= r.yMax;
        }

        public static TutorialZone Find(int id)
        {
            foreach (var z in all)
                if (z != null && z.zoneId == id) return z;
            return null;
        }

        public static bool AnyContainsFeet(int id, Vector2 feet)
        {
            foreach (var z in all)
                if (z != null && z.zoneId == id && z.ContainsFeet(feet)) return true;
            return false;
        }
    }
}
