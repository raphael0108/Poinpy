using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>Chạy một dải sprite lặp vòng trên <see cref="Image"/> (preview Idle trong Tủ đồ). Dùng giờ không scale.</summary>
    [RequireComponent(typeof(Image))]
    public class UiSpriteFlipbook : MonoBehaviour
    {
        private Image image;
        private Sprite[] frames;
        private float fps;
        private float elapsed;

        public int FrameIndex { get; private set; }
        public int FrameCount => frames != null ? frames.Length : 0;
        public Sprite[] Frames => frames;

        /// <summary>Chỉ số frame tại thời điểm <paramref name="time"/> (giây) của dải lặp vòng; 0 nếu thiếu dữ liệu.</summary>
        public static int FrameAt(float time, float fps, int count)
        {
            if (count <= 0 || fps <= 0f || time < 0f) return 0;
            return (int)(time * fps) % count;
        }

        /// <summary>Bắt đầu dải mới. Gọi lại với đúng dải + fps đang chạy thì không khởi động lại.</summary>
        public void Play(Sprite[] value, float framesPerSecond)
        {
            if (ReferenceEquals(frames, value) && Mathf.Approximately(fps, framesPerSecond)) return;
            frames = value;
            fps = framesPerSecond;
            elapsed = 0f;
            Apply();
        }

        private void Awake() => image = GetComponent<Image>();

        private void OnEnable()
        {
            elapsed = 0f;
            Apply();
        }

        private void Update()
        {
            if (FrameCount < 2) return;
            elapsed += Time.unscaledDeltaTime;
            Apply();
        }

        private void Apply()
        {
            if (image == null) image = GetComponent<Image>();
            FrameIndex = FrameAt(elapsed, fps, FrameCount);
            image.enabled = FrameCount > 0;
            if (FrameCount > 0) image.sprite = frames[FrameIndex];
        }
    }
}
