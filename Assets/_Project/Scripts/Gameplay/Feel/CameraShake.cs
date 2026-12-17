using Poinpy.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Poinpy.Gameplay
{
    [RequireComponent(typeof(Camera))]
    public class CameraShake : MonoBehaviour
    {
        private readonly ShakeTrauma trauma = new ShakeTrauma();
        private Camera cam;
        private Vector3 savedPosition;
        private bool applied;

        public static CameraShake Instance { get; private set; }

        public static bool Enabled
        {
            get
            {
                var save = SaveSystem.Instance;
                return save == null || save.Data == null || save.Data.settings == null || save.Data.settings.screenShake;
            }
        }

        public float Trauma => trauma.Trauma;

        public Vector2 LastRenderOffset { get; private set; }

        public int RenderCount { get; private set; }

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
            transform.position = savedPosition;
            AppliedOffset = Vector3.zero;
            applied = false;
        }
    }
}
