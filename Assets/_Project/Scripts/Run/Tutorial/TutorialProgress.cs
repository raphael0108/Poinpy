using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>Bài luyện tập đã xong trong lượt chạy này (không lưu save) – Tutorial Hub hiện dấu OK.</summary>
    public static class TutorialProgress
    {
        private static readonly bool[] done = new bool[TutorialSteps.Lessons.Length];

        public static bool IsLessonDone(int lesson) => lesson >= 0 && lesson < done.Length && done[lesson];

        public static void MarkLessonDone(int lesson)
        {
            if (lesson >= 0 && lesson < done.Length) done[lesson] = true;
        }

        public static void Clear() => System.Array.Clear(done, 0, done.Length);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Clear();
    }
}
