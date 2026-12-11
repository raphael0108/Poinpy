using UnityEngine;

namespace Poinpy.Gameplay
{
    public enum VfxShape { Square, Dot, Star }

    /// <summary>Mô tả một loạt hạt phát ra cùng lúc.</summary>
    public struct VfxBurst
    {
        public Vector3 Position;
        public int Count;
        public Color Color;
        public VfxShape Shape;
        public float Speed;
        public float Lifetime;
        public float Size;
        /// <summary>Hướng trung tâm (độ, 0 = sang phải, 90 = lên).</summary>
        public float AngleDegrees;
        /// <summary>Độ xoè quanh hướng trung tâm (độ, 360 = mọi hướng).</summary>
        public float SpreadDegrees;
        public float Gravity;
        /// <summary>Tốc độ thật của mỗi hạt dao động ±bấy nhiêu (tỉ lệ).</summary>
        public float SpeedJitter;
        /// <summary>Hạt phát ra rải ngang quanh Position trong bán kính này (vd. bụi hai bên chân).</summary>
        public float SpawnWidth;
    }

    /// <summary>
    /// Hạt 2D nhẹ cho juice (pool cố định, một Update cho tất cả; thời gian theo <c>Time.deltaTime</c> nên đứng khi hit-stop/Tạm dừng).
    /// Do <see cref="FeelDirector"/> tạo; gọi qua <see cref="Instance"/> (null-safe). Hạt là SpriteRenderer thường, không phải ParticleSystem
    /// (tránh vật liệu hồng của URP, chủ động màu/hình).
    /// </summary>
    public class VfxPool : MonoBehaviour
    {
        private const int Capacity = 160;
        private const int SortingOrder = 20;

        private struct Particle
        {
            public SpriteRenderer Renderer;
            public Vector2 Velocity;
            public float Gravity;
            public float Age;
            public float Life;
            public float StartSize;
            public float EndSize;
            public Color Color;
            public bool Active;
            public bool Ring;
            public float Drag;
        }

        private readonly Particle[] particles = new Particle[Capacity];
        private int cursor;

        public static VfxPool Instance { get; private set; }

        /// <summary>Số hạt/vòng đang hiện (test + debug).</summary>
        public int ActiveCount { get; private set; }

        /// <summary>Tổng số hạt đã phát từ lúc tạo (test).</summary>
        public int TotalEmitted { get; private set; }

        private void Awake()
        {
            Instance = this;
            for (var i = 0; i < Capacity; i++)
            {
                var go = new GameObject("Vfx");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = SortingOrder;
                go.SetActive(false);
                particles[i].Renderer = sr;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Emit(in VfxBurst burst)
        {
            var sprite = burst.Shape == VfxShape.Dot ? VfxSprites.Dot : burst.Shape == VfxShape.Star ? VfxSprites.Star : VfxSprites.Square;
            for (var i = 0; i < burst.Count; i++)
            {
                var angle = (burst.AngleDegrees + (Random.value - 0.5f) * burst.SpreadDegrees) * Mathf.Deg2Rad;
                var speed = burst.Speed * (1f + (Random.value * 2f - 1f) * burst.SpeedJitter);
                var offset = new Vector3((Random.value * 2f - 1f) * burst.SpawnWidth, 0f, 0f);
                var size = burst.Size * (0.7f + Random.value * 0.6f);
                Spawn(sprite, burst.Position + offset, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, burst.Gravity,
                    burst.Lifetime * (0.75f + Random.value * 0.5f), size, 0f, burst.Color, false, 2.2f);
            }
        }

        /// <summary>Vòng sóng nở từ đường kính nhỏ ra <paramref name="radius"/> rồi mờ dần.</summary>
        public void Ring(Vector3 position, Color color, float radius, float seconds) =>
            Spawn(VfxSprites.Ring, position, Vector2.zero, 0f, seconds, radius * 0.4f, radius * 2f, color, true, 0f);

        private void Spawn(Sprite sprite, Vector3 position, Vector2 velocity, float gravity, float life, float startSize, float endSize,
            Color color, bool ring, float drag)
        {
            // Vòng tròn quay: ghi đè hạt cũ nhất khi đầy (cũ nhất ≈ sắp tắt).
            var slot = cursor;
            cursor = (cursor + 1) % Capacity;
            ref var p = ref particles[slot];
            if (!p.Active) ActiveCount++;
            p.Active = true;
            p.Age = 0f;
            p.Life = Mathf.Max(0.05f, life);
            p.Velocity = velocity;
            p.Gravity = gravity;
            p.StartSize = startSize;
            p.EndSize = endSize > 0f ? endSize : startSize * 0.3f;
            p.Color = color;
            p.Ring = ring;
            p.Drag = drag;
            p.Renderer.sprite = sprite;
            p.Renderer.color = color;
            p.Renderer.transform.position = position;
            p.Renderer.transform.localScale = Vector3.one * startSize;
            p.Renderer.gameObject.SetActive(true);
            TotalEmitted++;
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            if (dt <= 0f || ActiveCount == 0) return;
            for (var i = 0; i < Capacity; i++)
            {
                ref var p = ref particles[i];
                if (!p.Active) continue;
                p.Age += dt;
                if (p.Age >= p.Life)
                {
                    p.Active = false;
                    ActiveCount--;
                    p.Renderer.gameObject.SetActive(false);
                    continue;
                }
                var t = p.Age / p.Life;
                var tr = p.Renderer.transform;
                if (!p.Ring)
                {
                    p.Velocity.y -= p.Gravity * dt;
                    p.Velocity *= Mathf.Max(0f, 1f - p.Drag * dt);
                    tr.position += (Vector3)(p.Velocity * dt);
                }
                var size = Mathf.Lerp(p.StartSize, p.EndSize, p.Ring ? 1f - (1f - t) * (1f - t) : t);
                tr.localScale = Vector3.one * size;
                var c = p.Color;
                c.a *= 1f - t * t;
                p.Renderer.color = c;
            }
        }

        /// <summary>Tắt mọi hạt (đổi ải / hồi sinh).</summary>
        public void Clear()
        {
            for (var i = 0; i < Capacity; i++)
            {
                if (!particles[i].Active) continue;
                particles[i].Active = false;
                particles[i].Renderer.gameObject.SetActive(false);
            }
            ActiveCount = 0;
        }
    }
}
