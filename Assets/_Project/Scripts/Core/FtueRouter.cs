namespace Poinpy.Core
{
    public static class FtueRouter
    {
        internal static SceneId? TestOverride;

        public const string EditorForceKey = "Poinpy.Debug.ForceFtue";

        public static bool ForceFtue { get; internal set; }

        public static bool HasProgress(SaveData data, string defaultSkinId)
        {
            if (data == null) return false;
            if (data.lastBiomeIndex >= 0 || data.coins > 0 || data.badges > 0) return true;
            if (data.ownedSkins == null) return false;
            foreach (var id in data.ownedSkins)
                if (!string.IsNullOrEmpty(id) && id != defaultSkinId) return true;
            return false;
        }

        public static bool ShouldAutoComplete(SaveData data, string defaultSkinId) =>
            !ForceFtue && data != null && !data.ftueCompleted && HasProgress(data, defaultSkinId);

        public static bool NeedsFtue(SaveData data, string defaultSkinId) =>
            data != null && !data.ftueCompleted && !HasProgress(data, defaultSkinId);

        public static SceneId FirstScene(SaveData data, string defaultSkinId, SceneId afterFtue = SceneId.Hub)
        {
            if (TestOverride.HasValue) return TestOverride.Value;
            if (ForceFtue && data != null && !data.ftueCompleted) return SceneId.Tutorial;
            return NeedsFtue(data, defaultSkinId) ? SceneId.Tutorial : afterFtue;
        }
    }
}
