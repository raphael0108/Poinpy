using Poinpy.Core;

namespace Poinpy.Gameplay
{
    public interface IDeathGuard
    {
        bool TryBlock(DeathCause cause);
    }
}
