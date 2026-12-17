using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    [RequireComponent(typeof(Portal))]
    public class PortalSwirl : MonoBehaviour
    {
        private const int SortingOrder = 21;
        private const float CycleSeconds = 1.6f;
        private const float ReachedSpeedup = 2.5f;

        private Portal portal;
        private SpriteRenderer[] dots;
        private float clock;

        public int DotCount => dots != null ? dots.Length : 0;

        private void Awake()
        {
            portal = GetComponent<Portal>();
            var feel = FeelConfig.Current;
            var count = Mathf.Max(1, feel.portalSwirlDots);
            dots = new SpriteRenderer[count];
            for (var i = 0; i < count; i++)
            {
                var go = new GameObject("SwirlDot");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = VfxSprites.Dot;
                sr.sortingOrder = SortingOrder;
                dots[i] = sr;
            }
        }

        private void Update()
        {
            var on = VfxQuality.ExtrasEnabled(GraphicsQualityService.Current);
            if (dots[0].gameObject.activeSelf != on)
                foreach (var dot in dots) dot.gameObject.SetActive(on);
            if (!on) return;

            var feel = FeelConfig.Current;
            var speed = portal.Reached ? ReachedSpeedup : 1f;
            clock += Time.deltaTime * speed;
            var center = portal.Center;
            var parentScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
            for (var i = 0; i < dots.Length; i++)
            {
                var phase = Mathf.Repeat(clock / CycleSeconds + (float)i / dots.Length, 1f);
                var angle = (feel.portalSwirlSpeed * clock * Mathf.Deg2Rad) + phase * 5f + i * (Mathf.PI * 2f / dots.Length);
                var radius = feel.portalSwirlRadius * (1f - phase);
                var tr = dots[i].transform;
                tr.position = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
                tr.localScale = Vector3.one * (feel.portalDotSize * Mathf.Lerp(1.2f, 0.4f, phase) / parentScale);
                var c = feel.portalSwirlColor;
                c.a *= Mathf.Sin(phase * Mathf.PI);
                dots[i].color = c;
            }
        }
    }
}
