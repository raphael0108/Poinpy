using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>
    /// Không khí sảnh: mây trôi chậm + hạt lấp lánh nhẹ quanh bệ. Tự dựng bằng sprite vẽ bằng code (<see cref="VfxSprites"/>), không cần art.
    /// Chất lượng đồ hoạ Thấp: tắt cả mây lẫn hạt (hạt phụ). Props Khu Vườn cố định do <c>HubSceneBuilder</c> đặt (không nằm ở đây).
    /// Số liệu ở <see cref="FeelConfig"/>. Chạy theo thời gian thật (sảnh không có timeScale).
    /// </summary>
    public class HubAmbience : MonoBehaviour
    {
        private const int CloudSortingOrder = 1;
        private const int SparkleSortingOrder = 12;

        [Tooltip("Tâm vùng lấp lánh (thường = giữa bệ).")]
        [SerializeField] private Vector2 sparkleCenter = new Vector2(0f, -1f);
        [SerializeField] private Vector2 sparkleExtent = new Vector2(2.4f, 2.6f);
        private struct Cloud
        {
            public Transform Root;
            public float Speed;
        }

        private struct Sparkle
        {
            public SpriteRenderer Renderer;
            public Vector3 Velocity;
            public float Age;
            public float Life;
            public bool Active;
        }

        private Transform cloudRoot;
        private Transform sparkleRoot;
        private Cloud[] clouds;
        private Sparkle[] sparkles;
        private float nextSparkle;
        private float halfWidth = 4f;
        private Camera cam;

        /// <summary>Số mây / hạt đang hiện (test: Thấp = 0, Vừa/Cao &gt; 0).</summary>
        public int VisibleClouds { get; private set; }
        public int VisibleSparkles { get; private set; }

        private static int Quality => GraphicsQualityService.Current;

        private void Awake()
        {
            cam = Camera.main;
            var feel = FeelConfig.Current;
            cloudRoot = new GameObject("Clouds").transform;
            cloudRoot.SetParent(transform, false);
            sparkleRoot = new GameObject("Sparkles").transform;
            sparkleRoot.SetParent(transform, false);

            clouds = new Cloud[Mathf.Max(0, feel.hubCloudCount)];
            for (var i = 0; i < clouds.Length; i++) clouds[i] = BuildCloud(i, clouds.Length);

            sparkles = new Sparkle[Mathf.Max(0, feel.hubSparkleMax)];
            for (var i = 0; i < sparkles.Length; i++)
            {
                var go = new GameObject("Sparkle");
                go.transform.SetParent(sparkleRoot, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = i % 2 == 0 ? VfxSprites.Star : VfxSprites.Dot;
                sr.sortingOrder = SparkleSortingOrder;
                go.SetActive(false);
                sparkles[i].Renderer = sr;
            }
            ApplyQuality();
        }

        private Cloud BuildCloud(int index, int count)
        {
            // Mây pixel-art (Point, cạnh cứng) – một sprite mỗi đám, 2 kiểu xen kẽ, lật ngang cho đỡ lặp.
            var feel = FeelConfig.Current;
            var root = new GameObject("Cloud" + index).transform;
            root.SetParent(cloudRoot, false);
            var rng = new System.Random(1000 + index); // cố định: sảnh luôn trông giống nhau
            var go = new GameObject("Puff");
            go.transform.SetParent(root, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = VfxSprites.PixelCloud(index);
            sr.color = new Color(1f, 1f, 1f, feel.hubCloudAlpha);
            sr.sortingOrder = CloudSortingOrder;
            var scale = feel.hubCloudScale * (0.8f + (float)rng.NextDouble() * 0.4f);
            go.transform.localScale = new Vector3(index % 3 == 1 ? -scale : scale, scale, 1f);

            // Dải cao: trên đầu nhân vật, dưới thanh trên cùng (theo cỡ camera, không đè bệ / bảng tên).
            var camY = cam != null ? cam.transform.position.y : 0f;
            var ortho = cam != null ? cam.orthographicSize : 6f;
            var low = camY + ortho * feel.hubCloudBand.x;
            var high = camY + ortho * feel.hubCloudBand.y;
            var height = Mathf.Lerp(low, high, count <= 1 ? 0.5f : index / (float)(count - 1));
            var x = Mathf.Lerp(-halfWidth, halfWidth, ((index * 0.37f) + 0.1f) % 1f);
            root.localPosition = new Vector3(x, height, 0f);
            return new Cloud { Root = root, Speed = (0.7f + (float)rng.NextDouble() * 0.6f) };
        }

        private void ApplyQuality()
        {
            var on = VfxQuality.ExtrasEnabled(Quality);
            if (cloudRoot.gameObject.activeSelf != on) cloudRoot.gameObject.SetActive(on);
            if (sparkleRoot.gameObject.activeSelf != on) sparkleRoot.gameObject.SetActive(on);
            if (!on)
            {
                VisibleClouds = VisibleSparkles = 0;
                for (var i = 0; i < sparkles.Length; i++)
                {
                    sparkles[i].Active = false;
                    sparkles[i].Renderer.gameObject.SetActive(false);
                }
            }
        }

        private void Update()
        {
            ApplyQuality();
            if (!cloudRoot.gameObject.activeSelf) return;

            if (cam == null) cam = Camera.main;
            if (cam != null) halfWidth = cam.orthographicSize * Mathf.Max(0.3f, cam.aspect) + 3f;
            var feel = FeelConfig.Current;
            var dt = Time.unscaledDeltaTime;

            for (var i = 0; i < clouds.Length; i++)
            {
                var tr = clouds[i].Root;
                var p = tr.localPosition;
                p.x += feel.hubCloudSpeed * clouds[i].Speed * dt;
                if (p.x > halfWidth) p.x = -halfWidth; // trôi hết màn thì quay lại bên trái
                tr.localPosition = p;
            }
            VisibleClouds = clouds.Length;

            nextSparkle -= dt;
            if (nextSparkle <= 0f)
            {
                nextSparkle = Mathf.Max(0.05f, feel.hubSparkleInterval);
                SpawnSparkle(feel);
            }

            var active = 0;
            for (var i = 0; i < sparkles.Length; i++)
            {
                ref var s = ref sparkles[i];
                if (!s.Active) continue;
                s.Age += dt;
                if (s.Age >= s.Life)
                {
                    s.Active = false;
                    s.Renderer.gameObject.SetActive(false);
                    continue;
                }
                active++;
                var t = s.Age / s.Life;
                s.Renderer.transform.position += s.Velocity * dt;
                var c = feel.hubSparkleColor;
                c.a *= Mathf.Sin(t * Mathf.PI); // sáng lên rồi tắt
                s.Renderer.color = c;
            }
            VisibleSparkles = active;
        }

        private void SpawnSparkle(FeelConfig feel)
        {
            for (var i = 0; i < sparkles.Length; i++)
            {
                ref var s = ref sparkles[i];
                if (s.Active) continue;
                s.Active = true;
                s.Age = 0f;
                s.Life = feel.hubSparkleLifetime * (0.7f + Random.value * 0.6f);
                s.Velocity = new Vector3((Random.value - 0.5f) * 0.3f, 0.25f + Random.value * 0.3f, 0f);
                var size = 0.16f + Random.value * 0.14f;
                var tr = s.Renderer.transform;
                tr.position = (Vector3)sparkleCenter + transform.position
                              + new Vector3((Random.value * 2f - 1f) * sparkleExtent.x, (Random.value * 2f - 1f) * sparkleExtent.y, 0f);
                tr.localScale = Vector3.one * size;
                s.Renderer.color = new Color(1f, 1f, 1f, 0f);
                s.Renderer.gameObject.SetActive(true);
                return;
            }
        }
    }
}
