using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Sóng dậm của King_Slime: dải ngang cao <c>height</c> quét từ boss sang phía bên kia ở <c>speed</c> u/s,
    /// chạm người chơi = chết (<see cref="DeathCause.BossProjectile"/>). Tự huỷ khi qua <c>endX</c>.
    /// </summary>
    public class BossShockwave : MonoBehaviour
    {
        private PlayerLife life;
        private Collider2D playerCollider;
        private float speed;
        private float direction;
        private float endX;
        private float height;
        private float width;

        public static BossShockwave Spawn(Transform parent, float startX, float endX, float y, float height, float speed,
            PlayerLife life, Color color)
        {
            var sr = BossWarning.CreateBlock("BossShockwave", parent, color, 20);
            var wave = sr.gameObject.AddComponent<BossShockwave>();
            wave.life = life;
            wave.playerCollider = life != null ? life.GetComponent<Collider2D>() : null;
            wave.speed = speed;
            wave.direction = Mathf.Sign(endX - startX);
            wave.endX = endX;
            wave.height = height;
            wave.width = 1f;
            sr.transform.localScale = new Vector3(wave.width, height, 1f);
            sr.transform.position = new Vector3(startX, y, 0f);
            BossStrikeArt.Attach(sr.transform, BossStrikeArtKind.Shockwave, new Vector2(wave.width, height), sr.sortingOrder, 0f, wave.direction < 0f);
            sr.enabled = false;
            return wave;
        }

        private void Update()
        {
            var p = transform.position;
            p.x += direction * speed * Time.deltaTime;
            transform.position = p;

            if ((p.x - endX) * direction >= 0f)
            {
                Destroy(gameObject);
                return;
            }
            if (life == null || life.IsDead || playerCollider == null) return;
            if (BossStrike.TouchesPlayer(playerCollider, p, new Vector2(width, height))) life.Die(DeathCause.BossProjectile);
        }
    }
}
