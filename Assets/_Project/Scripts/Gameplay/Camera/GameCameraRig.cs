using Cinemachine;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Camera Solo: X cố định ở giữa màn chơi, chỉ theo player theo trục Y (vcam bám một target phụ có x cố định);
    /// cỡ ortho tính từ bề rộng màn chơi + aspect (<see cref="CameraFraming"/>), cập nhật khi đổi kích thước màn hình.
    /// Chỉ đi lên: giữ độ cao cao nhất đã đạt, reset khi hồi sinh/sang ải. Khi hồi sinh báo Cinemachine biết target vừa dịch chuyển (không lướt qua).
    /// </summary>
    [DefaultExecutionOrder(100)] // trước CinemachineBrain (200) để target phụ đã cập nhật trong frame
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
            vcam.m_Lens.OrthographicSize = CameraFraming.OrthoSize(balance.levelWidth, balance.cameraWidthMargin, aspect);
        }

        /// <summary>Tỉ lệ khung đang dùng để tính cỡ ortho (ép bằng <see cref="SetAspectOverride"/> hoặc theo màn hình).</summary>
        public float Aspect => aspectOverride ?? (Screen.height > 0 ? (float)Screen.width / Screen.height : 9f / 16f);

        /// <summary>Test: ép tỉ lệ khung (vd. dọc 9:16 khi chạy batch với cửa sổ ngang). <c>null</c> = theo màn hình.</summary>
        public void SetAspectOverride(float? aspect)
        {
            aspectOverride = aspect;
            ApplySize();
        }

        /// <summary>Đặt vị trí dọc của player trên màn (0..1); <c>null</c> = trả về giá trị mặc định của scene (ải Boss đặt thấp hơn để xa thân boss).</summary>
        public void SetPlayerScreenY(float? screenY)
        {
            if (vcam == null) return;
            if (framing == null) framing = vcam.GetCinemachineComponent<CinemachineFramingTransposer>();
            if (framing == null) return;
            if (defaultScreenY < 0f) defaultScreenY = framing.m_ScreenY;
            framing.m_ScreenY = screenY ?? defaultScreenY;
        }

        /// <summary>Gọi sau khi dịch chuyển player (sang ải mới): camera nhảy tới ngay, không lướt.</summary>
        public void Warp() => OnRespawned();

        private void OnRespawned()
        {
            if (vcam == null || target == null) return;
            highestY = target.position.y; // hồi sinh/sang ải: camera theo player ở vị trí mới, kể cả thấp hơn
            SyncProxy();
            vcam.OnTargetObjectWarped(followProxy, followProxy.position - lastProxyPosition);
            lastProxyPosition = followProxy.position;
        }
    }
}
