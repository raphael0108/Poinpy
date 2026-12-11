using System;

namespace Poinpy.Run
{
    /// <summary>Một yêu cầu của luật hoàn thành: nhận <see cref="count"/> tín hiệu khớp.</summary>
    [Serializable]
    public struct TutorialRequirement
    {
        public TutorialSignalKind kind;
        public int count;
        /// <summary>-1 = mọi zone.</summary>
        public int zoneId;
        public int minValue;
        public int maxValue;
        /// <summary>Chết/đặt lại bước không xoá bộ đếm này (quả/coin đã ăn không hồi lại).</summary>
        public bool keepOnReset;

        public static TutorialRequirement Of(TutorialSignalKind kind, int count = 1, int zoneId = -1,
            int minValue = int.MinValue, int maxValue = int.MaxValue, bool keepOnReset = false) =>
            new TutorialRequirement
            {
                kind = kind, count = Math.Max(1, count), zoneId = zoneId,
                minValue = minValue, maxValue = maxValue, keepOnReset = keepOnReset
            };

        public bool Matches(in TutorialSignal s) =>
            s.Kind == kind && (zoneId < 0 || s.ZoneId == zoneId) && s.Value >= minValue && s.Value <= maxValue;
    }
}
