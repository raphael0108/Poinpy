using Poinpy.Core;

namespace Poinpy.Gameplay
{
    /// <summary>Chặn cái chết trước khi <see cref="PlayerLife"/> ghi nhận (khiên). Trả true = đã chặn, player không chết.</summary>
    public interface IDeathGuard
    {
        bool TryBlock(DeathCause cause);
    }
}
