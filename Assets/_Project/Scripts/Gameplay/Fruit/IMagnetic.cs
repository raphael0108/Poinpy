using UnityEngine;

namespace Poinpy.Gameplay
{
    public interface IMagnetic
    {
        Vector3 Position { get; }
        void PullTo(Vector3 position);
    }
}
