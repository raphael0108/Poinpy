using System.Collections.Generic;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.UI
{
    public class EnemyEdgeArrows : MonoBehaviour
    {
        [Tooltip("Mẫu một mũi tên (tắt sẵn); nhân bản tới FeelConfig.enemyArrowMax.")]
        [SerializeField] private RectTransform template;
        [Tooltip("Mũi tam giác nằm cách tâm bấy nhiêu px canvas, theo hướng quái.")]
        [SerializeField] private float pointerRadius = 62f;

        private sealed class Item
        {
            public RectTransform Root;
            public RectTransform Pointer;
            public CanvasGroup Group;
            public Vector2 Viewport;
            public float Angle;
        }

        private readonly List<Item> items = new List<Item>();

        public int ActiveCount { get; private set; }

        public Vector2 ViewportOf(int index) => items[index].Viewport;
        public float AngleOf(int index) => items[index].Angle;

        public void Set(int index, Vector2 viewport, float angleDegrees)
        {
            var item = Get(index);
            if (item == null) return;
            item.Viewport = viewport;
            item.Angle = angleDegrees;
            item.Root.anchorMin = item.Root.anchorMax = viewport;
            item.Root.anchoredPosition = Vector2.zero;
            var rad = angleDegrees * Mathf.Deg2Rad;
            item.Pointer.anchoredPosition = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * pointerRadius;
            item.Pointer.localEulerAngles = new Vector3(0f, 0f, angleDegrees - 90f);
        }

        public void Show(int count)
        {
            ActiveCount = Mathf.Min(count, items.Count);
            for (var i = 0; i < items.Count; i++)
            {
                var on = i < ActiveCount;
                if (items[i].Root.gameObject.activeSelf != on) items[i].Root.gameObject.SetActive(on);
            }
        }

        private Item Get(int index)
        {
            if (template == null || index < 0 || index >= Mathf.Max(0, FeelConfig.Current.enemyArrowMax)) return null;
            while (items.Count <= index)
            {
                var root = (RectTransform)Instantiate(template.gameObject, template.parent, false).transform;
                root.name = $"EnemyArrow{items.Count}";
                root.gameObject.SetActive(false);
                var group = root.GetComponent<CanvasGroup>();
                if (group == null) group = root.gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;
                items.Add(new Item { Root = root, Pointer = (RectTransform)root.Find("Pointer"), Group = group });
            }
            return items[index];
        }

        private void Update()
        {
            if (ActiveCount == 0) return;
            var hz = FeelConfig.Current.enemyArrowBlinkHz;
            var on = hz <= 0f || Mathf.Repeat(Time.unscaledTime * hz, 1f) < 0.65f;
            var alpha = on ? 1f : 0.35f;
            for (var i = 0; i < ActiveCount; i++) items[i].Group.alpha = alpha;
        }
    }
}
