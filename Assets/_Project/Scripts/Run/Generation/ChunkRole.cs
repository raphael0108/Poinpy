namespace Poinpy.Run
{
    public enum ChunkRole
    {
        /// <summary>Đoạn đầu ải: sàn + điểm xuất phát (marker PlayerStart).</summary>
        Start = 0,
        Normal = 1,
        /// <summary>Đoạn có Checkpoint (marker Checkpoint), chèn ~mỗi <c>checkpointSpacing</c>.</summary>
        Checkpoint = 2,
        /// <summary>Đoạn cuối: platform đỉnh + Portal (marker Portal).</summary>
        Top = 3,
    }
}
