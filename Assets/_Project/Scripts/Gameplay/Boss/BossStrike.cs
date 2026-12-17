using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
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
                var rotation = art.Value == BossStrikeArtKind.Meteor ? ArtRotation(velocity) : 0f;
                BossStrikeArt.Attach(sr.transform, art.Value, size, sr.sortingOrder, rotation);
                sr.enabled = false;
            }
            return strike;
        }

        public static float ArtRotation(Vector2 velocity) =>
            velocity.sqrMagnitude < 0.0001f ? 0f : Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg + 90f;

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
