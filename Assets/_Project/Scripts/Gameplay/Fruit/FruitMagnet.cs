using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Buff Nam châm: hút quả + Fruit Coin trong <see cref="Radius"/> về phía player. Được <c>RunBuffApplier</c> thêm vào
    /// player khi chọn buff; bán kính/tốc độ lấy từ GameBalance. Nhặt vẫn qua trigger của quả/coin khi chúng bay tới.
    /// </summary>
    public class FruitMagnet : MonoBehaviour
    {
        private PlayerLife life;
        private Collider2D body;

        public float Radius { get; private set; }
        public float PullSpeed { get; private set; }

        public void Configure(float radius, float pullSpeed)
        {
            Radius = radius;
            PullSpeed = pullSpeed;
        }

        private void Awake()
        {
            life = GetComponent<PlayerLife>();
            body = GetComponent<Collider2D>();
        }

        private void Update()
        {
            if (Radius <= 0f || life == null || life.IsDead || TimeScaleService.Paused) return;
            Vector2 target = body != null ? body.bounds.center : transform.position;
            var items = MagnetRegistry.Items;
            for (var i = items.Count - 1; i >= 0; i--)
            {
                var item = items[i];
                var from = (Vector2)item.Position;
                var to = MagnetMath.Step(from, target, Radius, PullSpeed, Time.deltaTime);
                if (to != from) item.PullTo(to);
            }
        }
    }
}
