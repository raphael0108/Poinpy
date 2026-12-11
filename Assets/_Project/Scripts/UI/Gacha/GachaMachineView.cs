using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Máy Gacha: 3 sprite đơn (Idle/Shake/Spin) khác kích thước. Mọi sprite dùng CÙNG tỉ lệ pixel→UI và neo đáy giữa trong
    /// khung cố định nên đổi trạng thái không làm máy nhảy kích thước. Idle nảy nhẹ, Shake lắc ±góc, Spin nảy + xoay nhẹ.
    /// Dùng giờ không scale.
    /// </summary>
    public class GachaMachineView : MonoBehaviour
    {
        public enum State { Idle, Shake, Spin }

        public const float ShakeAngle = 8f;

        [SerializeField] private RectTransform frame;
        [SerializeField] private Image body;
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite shakeSprite;
        [SerializeField] private Sprite spinSprite;

        private float stateTime;

        public State Current { get; private set; }

        /// <summary>Kích thước (px UI) của sprite trong khung: cùng tỉ lệ cho cả 3 sprite, sprite cao nhất vừa chiều cao khung.</summary>
        public static Vector2 SizeFor(Vector2 spritePixels, float maxSpriteHeight, float frameHeight)
        {
            if (maxSpriteHeight <= 0f) return spritePixels;
            return spritePixels * (frameHeight / maxSpriteHeight);
        }

        private void OnEnable() => SetState(State.Idle);

        public void SetState(State state)
        {
            Current = state;
            stateTime = 0f;
            var sprite = state == State.Shake ? shakeSprite : state == State.Spin ? spinSprite : idleSprite;
            if (sprite == null || body == null) return;
            body.sprite = sprite;
            var maxH = Mathf.Max(Height(idleSprite), Height(shakeSprite), Height(spinSprite));
            var size = SizeFor(sprite.rect.size, maxH, frame.rect.height);
            var rt = body.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f); // neo đáy giữa
            rt.sizeDelta = size;
            Pose(0f, 0f);
        }

        private static float Height(Sprite s) => s != null ? s.rect.height : 0f;

        private void Update()
        {
            stateTime += Time.unscaledDeltaTime;
            switch (Current)
            {
                case State.Idle:
                    Pose(Mathf.Sin(stateTime * 2.2f) * 6f, 0f);
                    break;
                case State.Shake:
                    Pose(0f, Mathf.Sin(stateTime * 55f) * ShakeAngle);
                    break;
                case State.Spin:
                    Pose(Mathf.Abs(Mathf.Sin(stateTime * 9f)) * 22f, Mathf.Sin(stateTime * 14f) * 4f);
                    break;
            }
        }

        private void Pose(float y, float angle)
        {
            if (body == null) return;
            var rt = body.rectTransform;
            rt.anchoredPosition = new Vector2(0f, y);
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
