namespace Poinpy.Core
{
    /// <summary>Nguồn ngẫu nhiên có thể thay thế (test inject giá trị cố định cho Gacha).</summary>
    public interface IRandom
    {
        /// <summary>Số thực trong [0, 1).</summary>
        float Value { get; }

        /// <summary>Số nguyên trong [min, maxExclusive).</summary>
        int Range(int min, int maxExclusive);
    }
}
