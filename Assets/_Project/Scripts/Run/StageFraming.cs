namespace Poinpy.Run
{
    /// <summary>
    /// Khung camera + KillZone của một ải đã dựng (thuần, test được). Ải luôn dịch để chân player xuất phát ở y = 0
    /// (<see cref="StageBuilder"/>), nên đáy giữ như màn thử; đỉnh theo Portal của ải.
    /// Rơi vực theo camera do FallDeathLine xử lý.
    /// </summary>
    public readonly struct StageFraming
    {
        /// <summary>Đáy vùng camera / KillZone dưới sàn xuất phát (−6).</summary>
        public const float BottomBelowStart = 6f;
        /// <summary>Khoảng trống phía trên Portal để camera còn thấy đỉnh ải (hàng đỉnh 59 → bounds 66).</summary>
        public const float TopAbovePortal = 7f;
        /// <summary>Bề ngang dư của bounds: camera cố định X, confiner chỉ kẹp trục Y.</summary>
        public const float HalfWidth = 40f;

        public readonly float CameraBottom;
        public readonly float CameraTop;
        public readonly float KillZoneY;
        /// <summary>Độ cao cần leo (chân player từ start tới Portal), cho thanh tiến độ.</summary>
        public readonly float TargetHeight;

        public StageFraming(float cameraBottom, float cameraTop, float killZoneY, float targetHeight)
        {
            CameraBottom = cameraBottom;
            CameraTop = cameraTop;
            KillZoneY = killZoneY;
            TargetHeight = targetHeight;
        }

        public static StageFraming For(float startY, float portalY, float worldMaxY, float topAbovePortal = TopAbovePortal)
        {
            var bottom = startY - BottomBelowStart;
            var top = System.Math.Max(portalY + topAbovePortal, worldMaxY);
            var target = System.Math.Max(0f, portalY - startY);
            return new StageFraming(bottom, top, bottom, target);
        }

        public static StageFraming For(StageBuildResult result, float topAbovePortal = TopAbovePortal) =>
            For(result.PlayerStart.y, result.PortalPosition.y, result.WorldMaxY, topAbovePortal);
    }
}
