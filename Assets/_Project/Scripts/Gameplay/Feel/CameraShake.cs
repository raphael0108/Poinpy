using Poinpy.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Rung màn hình CHỈ Ở LỚP HIỂN THỊ: độ lệch được cộng vào <c>transform</c> camera ngay trước khi camera render và
    /// trả lại đúng vị trí cũ ngay sau đó. Mọi code logic (<see cref="FallDeathLine"/>, <see cref="BossController"/>, <see cref="GameCameraRig"/>…)
    /// chạy trong Update/LateUpdate nên luôn đọc vị trí camera KHÔNG rung → rung không làm chết oan, không lệch boss/hitbox.
    /// (Cách này thay cho CinemachineImpulse: Impulse ghi vào transform camera nên mọi code đọc <c>Camera.main</c> sẽ thấy vị trí rung.)
    /// Công tắc "Rung màn hình" trong Cài đặt (<see cref="SaveSettings.screenShake"/>) tắt hẳn: xung bị bỏ, offset = 0.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraShake : MonoBehaviour
    {
        private readonly ShakeTrauma trauma = new ShakeTrauma();
        private Camera cam;
        private Vector3 savedPosition;
        private bool applied;

        public static CameraShake Instance { get; private set; }

        /// <summary>Công tắc người chơi (mặc định bật nếu chưa có save).</summary>
        public static bool Enabled
        {
            get
            {
                var save = SaveSystem.Instance;
                return save == null || save.Data == null || save.Data.settings == null || save.Data.settings.screenShake;
            }
        }

        public float Trauma => trauma.Trauma;

        /// <summary>Độ lệch đã cộng ở lần render gần nhất (test: chứng minh rung có ra hình).</summary>
        public Vector2 LastRenderOffset { get; private set; }

        /// <summary>Số lần camera này được render (test: biết có render thật không).</summary>
        public int RenderCount { get; private set; }

        /// <summary>Độ lệch đang cộng vào transform (khác 0 chỉ trong khoảng render; ngoài đó luôn 0).</summary>
        public Vector3 AppliedOffset { get; private set; }

        private void Awake()
        {
            cam = GetComponent<Camera>();
            Instance = this;
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginSrp;
            RenderPipelineManager.endCameraRendering += OnEndSrp;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginSrp;
            RenderPipelineManager.endCameraRendering -= OnEndSrp;
            Restore();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Thêm một cú rung (trauma 0..1). Bỏ qua khi người chơi tắt rung.</summary>
        public static void Add(float amount)
        {
            if (Instance == null || !Enabled) return;
            Instance.trauma.Add(amount);
        }

        public void Clear()
        {
            trauma.Clear();
            Restore();
        }

        private void Update()
        {
            if (TimeScaleService.Paused) return;
            trauma.Decay(Time.unscaledDeltaTime, FeelConfig.Current.shakeDecayPerSecond);
        }

        // URP: sự kiện bắn trước/sau khi dựng camera. KHÔNG đặt tên OnPreCull/OnPostRender (Unity coi là message MonoBehaviour và báo lỗi nếu có tham số).
        private void OnBeginSrp(ScriptableRenderContext context, Camera rendering) => Apply(rendering);

        private void OnEndSrp(ScriptableRenderContext context, Camera rendering) => Restore(rendering);

        private void Apply(Camera rendering)
        {
            if (rendering != cam || applied) return;
            RenderCount++;
            var offset = Vector2.zero;
            if (Enabled && !TimeScaleService.Paused)
            {
                var feel = FeelConfig.Current;
                offset = trauma.Offset(feel.shakeMaxOffset, feel.shakeFrequency, Time.unscaledTime);
            }
            LastRenderOffset = offset;
            if (offset == Vector2.zero) return;
            savedPosition = transform.position;
            AppliedOffset = new Vector3(offset.x, offset.y, 0f);
            transform.position = savedPosition + AppliedOffset;
            applied = true;
        }

        private void Restore(Camera rendering)
        {
            if (rendering == cam) Restore();
        }

        private void Restore()
        {
            if (!applied) return;
            transform.position = savedPosition; // trả đúng giá trị đã lưu (không cộng/trừ → không trôi số học)
            AppliedOffset = Vector3.zero;
            applied = false;
        }
    }
}
