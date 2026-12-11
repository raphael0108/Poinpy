using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Vật nhặt bị nam châm buff hút (quả, Fruit Coin).</summary>
    public interface IMagnetic
    {
        Vector3 Position { get; }
        void PullTo(Vector3 position);
    }
}
