using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Vật sát thương của boss: khối chữ nhật chuyển động với vận tốc cố định (đạn mưa, thiên thạch, cú lao) hoặc đứng yên
    /// trong <c>lifetime</c> giây (cột lửa). Chạm player = chết (<see cref="DeathCause.BossProjectile"/>). Tự huỷ khi hết
    /// thời gian hoặc rơi xuống dưới đáy camera.
    /// </summary>
    public class BossStrike : MonoBehaviour
    {
        private const float DespawnBelowCamera = 2f;

        private PlayerLife life;
        private Collider2D playerCollider;
        private Camera cam;
        private Vector2 velocity;
        private Vector2 size;
        private float lifetime;

        public static BossStrike Spawn(Transform parent, Vector2 position, Vector2 velocity, Vector2 size, float lifetime,
            Camera camera, PlayerLife life, Color color, BossStrikeArtKind? art = null)
        {
            var sr = BossWarning.CreateBlock("BossStrike", parent, color, 20);
            var strike = sr.gameObject.AddComponent<BossStrike>();
            strike.life = life;
            strike.playerCollider = life != null ? life.GetComponent<Collider2D>() : null;
            strike.cam = camera;
            strike.velocity = velocity;
            strike.size = size;
            strike.lifetime = lifetime;
            sr.transform.localScale = new Vector3(size.x, size.y, 1f);
            sr.transform.position = new Vector3(position.x, position.y, 0f);
            if (art.HasValue)
            {
                // Hình ở object con; khối màu của cha tắt đi. Cha giữ nguyên scale/vị trí nên hộp va chạm không đổi.
                var rotation = art.Value == BossStrikeArtKind.Meteor ? ArtRotation(velocity) : 0f;
                BossStrikeArt.Attach(sr.transform, art.Value, size, sr.sortingOrder, rotation);
                sr.enabled = false;
            }
            return strike;
        }

        /// <summary>Góc xoay (độ) của hình vẽ mũi chỉ xuống để mũi trùng hướng bay.</summary>
        public static float ArtRotation(Vector2 velocity) =>
            velocity.sqrMagnitude < 0.0001f ? 0f : Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg + 90f;

        /// <summary>Hộp <paramref name="center"/>/<paramref name="size"/> có chạm collider player không (so 2D, bỏ trục z).</summary>
        public static bool TouchesPlayer(Collider2D playerCollider, Vector2 center, Vector2 size)
        {
            if (playerCollider == null) return false;
            var box = new Bounds(center, new Vector3(size.x, size.y, 1f));
            var pb = playerCollider.bounds;
            pb.center = new Vector3(pb.center.x, pb.center.y, 0f);
            pb.size = new Vector3(pb.size.x, pb.size.y, 1f);
            box.center = new Vector3(center.x, center.y, 0f);
            return box.Intersects(pb);
        }

        private void Update()
        {
            transform.position += (Vector3)(velocity * Time.deltaTime);
            lifetime -= Time.deltaTime;
            if (lifetime <= 0f || (cam != null && transform.position.y + size.y * 0.5f < cam.transform.position.y - cam.orthographicSize - DespawnBelowCamera))
            {
                Destroy(gameObject);
                return;
            }
            if (life == null || life.IsDead) return;
            if (TouchesPlayer(playerCollider, transform.position, size)) life.Die(DeathCause.BossProjectile);
        }
    }
}
