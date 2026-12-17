namespace Poinpy.Run
{
    public readonly struct TutorialRequest
    {
        public readonly TutorialMode Mode;
        public readonly int Lesson;

        public TutorialRequest(TutorialMode mode, int lesson = -1)
        {
            Mode = mode;
            Lesson = mode == TutorialMode.Lesson ? lesson : -1;
        }
    }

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
