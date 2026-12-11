namespace Poinpy.Run
{
    public readonly struct TutorialRequest
    {
        public readonly TutorialMode Mode;
        /// <summary>Chỉ số bài (0-based) khi <see cref="Mode"/> = Lesson, ngược lại -1.</summary>
        public readonly int Lesson;

        public TutorialRequest(TutorialMode mode, int lesson = -1)
        {
            Mode = mode;
            Lesson = mode == TutorialMode.Lesson ? lesson : -1;
        }
    }

    /// <summary>
    /// Chuyển tham số từ Hub/Boot sang scene Tutorial (static handoff như <see cref="RunLauncher"/>).
    /// Mở thẳng scene Tutorial (không qua Begin) → <see cref="TryConsume"/> trả false, director dùng mode Ftue.
    /// </summary>
    public static class TutorialLauncher
    {
        private static TutorialRequest? pending;

        public static bool HasPending => pending.HasValue;

        public static TutorialRequest Begin(TutorialMode mode, int lesson = -1)
        {
            var request = new TutorialRequest(mode, lesson);
            pending = request;
            return request;
        }

        public static bool TryConsume(out TutorialRequest request)
        {
            request = pending ?? new TutorialRequest(TutorialMode.Ftue);
            var had = pending.HasValue;
            pending = null;
            return had;
        }

        public static void Clear() => pending = null;
    }
}
