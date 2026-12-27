using Cinemachine;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    [DefaultExecutionOrder(100)]
    public class GameCameraRig : MonoBehaviour
    {
        [SerializeField] private CinemachineVirtualCamera vcam;
        [SerializeField] private Transform target;
        [Tooltip("X giữa màn chơi (giữa hai tường).")]
        [SerializeField] private float levelCenterX;

        private Transform followProxy;
        private Vector3 lastProxyPosition;
        private Vector2Int lastScreen;
        private float highestY;
        private CinemachineFramingTransposer framing;
        private float defaultScreenY = -1f;
        private float? aspectOverride;

        private void Awake()
        {
            followProxy = new GameObject("CameraFollowY").transform;
            followProxy.SetParent(transform, false);
            if (target != null) highestY = target.position.y;
            SyncProxy();
            lastProxyPosition = followProxy.position;
            if (vcam != null) vcam.Follow = followProxy;
        }

        private void Start() => ApplySize();

        private void OnEnable() => GameEvents.PlayerRespawned += OnRespawned;

        private void OnDisable() => GameEvents.PlayerRespawned -= OnRespawned;

        private void LateUpdate()
        {
            if (Screen.width != lastScreen.x || Screen.height != lastScreen.y) ApplySize();
            lastProxyPosition = followProxy.position;
            SyncProxy();
        }

        private void SyncProxy()
        {
            if (target == null) return;
            highestY = FallRules.RiseOnly(highestY, target.position.y);
            followProxy.position = new Vector3(levelCenterX, highestY, target.position.z);
        }

        private void ApplySize()
        {
            lastScreen = new Vector2Int(Screen.width, Screen.height);
            var balance = GameContext.Balance;
            if (vcam == null || balance == null) return;
            if (aspectOverride == null && Screen.height <= 0) return;
            var aspect = aspectOverride ?? (float)Screen.width / Screen.height;
            var size = CameraFraming.OrthoSize(balance.levelWidth, balance.cameraWidthMargin, aspect);
            if (Mathf.Approximately(vcam.m_Lens.OrthographicSize, size)) return;
            vcam.m_Lens.OrthographicSize = size;
            // Confiner2D tính sẵn vùng cho cỡ camera cũ; không xoá thì camera bị kẹp như còn khung dọc (mép dưới cao hơn chân mèo → báo rơi).
            if (vcam.TryGetComponent(out CinemachineConfiner2D confiner)) confiner.InvalidateCache();
        }

        public float Aspect => aspectOverride ?? (Screen.height > 0 ? (float)Screen.width / Screen.height : 9f / 16f);

        public void SetAspectOverride(float? aspect)
        {
            aspectOverride = aspect;
            ApplySize();
        }

        public void SetPlayerScreenY(float? screenY)
        {
            if (vcam == null) return;
            if (framing == null) framing = vcam.GetCinemachineComponent<CinemachineFramingTransposer>();
            if (framing == null) return;
            if (defaultScreenY < 0f) defaultScreenY = framing.m_ScreenY;
            framing.m_ScreenY = screenY ?? defaultScreenY;
        }

        public void Warp() => OnRespawned();

        private void OnRespawned()
        {
            if (vcam == null || target == null) return;
            highestY = target.position.y;
            SyncProxy();
            vcam.OnTargetObjectWarped(followProxy, followProxy.position - lastProxyPosition);
            lastProxyPosition = followProxy.position;
        }
    }
}
