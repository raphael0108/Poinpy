namespace Poinpy.Core
{
    /// <summary>
    /// Chọn scene đầu tiên sau Boot: chưa xong FTUE → Tutorial; đã xong → Hub.
    /// Save đã có tiến trình thì coi như đã xong FTUE (không ép người chơi cũ).
    /// </summary>
    public static class FtueRouter
    {
        /// <summary>Test đặt để Boot đi thẳng scene này (fixture cũ không muốn vào Tutorial).</summary>
        internal static SceneId? TestOverride;

        /// <summary>Khoá SessionState do menu Poinpy/Debug/Reset FTUE ghi: lần Boot kế vào Tutorial dù save đã có tiến trình.</summary>
        public const string EditorForceKey = "Poinpy.Debug.ForceFtue";

        /// <summary>Boot đặt từ <see cref="EditorForceKey"/> (chỉ Editor); true → không tự đánh dấu xong và đi thẳng Tutorial.</summary>
        public static bool ForceFtue { get; internal set; }

        /// <summary>Từng chơi run, có coin/huy hiệu, hoặc sở hữu skin ngoài skin mặc định.</summary>
        public static bool HasProgress(SaveData data, string defaultSkinId)
        {
            if (data == null) return false;
            if (data.lastBiomeIndex >= 0 || data.coins > 0 || data.badges > 0) return true;
            if (data.ownedSkins == null) return false;
            foreach (var id in data.ownedSkins)
                if (!string.IsNullOrEmpty(id) && id != defaultSkinId) return true;
            return false;
        }

        /// <summary>Người chơi cũ chưa đánh dấu FTUE → true (gọi <c>SetFtueCompleted(true)</c>).</summary>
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
