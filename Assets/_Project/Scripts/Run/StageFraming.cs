namespace Poinpy.Run
{
    public readonly struct StageFraming
    {
        public const float BottomBelowStart = 6f;
        public const float TopAbovePortal = 7f;
        public const float HalfWidth = 40f;

        public readonly float CameraBottom;
        public readonly float CameraTop;
        public readonly float KillZoneY;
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
