using System.Collections.Generic;

namespace Poinpy.Gameplay
{
    public interface IPointerSource
    {
        int GetSamples(List<PointerSample> buffer);

        bool DivePressed { get; }
    }
}
