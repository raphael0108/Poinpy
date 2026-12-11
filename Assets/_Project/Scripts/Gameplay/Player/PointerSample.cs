using UnityEngine;

namespace Poinpy.Gameplay
{
    public enum PointerPhase { Began, Moved, Ended, Canceled }

    /// <summary>Một mẫu con trỏ (ngón/chuột) – đầu ra của <see cref="IPointerSource"/>.</summary>
    public readonly struct PointerSample
    {
        public readonly int Id;
        public readonly PointerPhase Phase;
        public readonly Vector2 ScreenPos;

        public PointerSample(int id, PointerPhase phase, Vector2 screenPos)
        {
            Id = id;
            Phase = phase;
            ScreenPos = screenPos;
        }
    }
}
