using System.Collections.Generic;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Tests.PlayMode
{
    public class ScriptedPointerSource : IPointerSource, ITestFinger
    {
        public const int FingerId = 7;

        private readonly List<PointerSample> queue = new List<PointerSample>();
        private Vector2 position;

        public bool Held { get; private set; }
        private bool divePending;

        public bool DivePressed
        {
            get
            {
                var pressed = divePending;
                divePending = false;
                return pressed;
            }
        }

        public void Press(Vector2 screenPos)
        {
            position = screenPos;
            Held = true;
            queue.Add(new PointerSample(FingerId, PointerPhase.Began, screenPos));
        }

        public void MoveTo(Vector2 screenPos) => position = screenPos;

        public void Release()
        {
            if (!Held) return;
            Held = false;
            queue.Add(new PointerSample(FingerId, PointerPhase.Ended, position));
        }

        public void Cancel()
        {
            if (!Held) return;
            Held = false;
            queue.Add(new PointerSample(FingerId, PointerPhase.Canceled, position));
        }

        public void PressDiveKey() => divePending = true;

        public int GetSamples(List<PointerSample> buffer)
        {
            var start = buffer.Count;
            foreach (var sample in queue) buffer.Add(sample);
            if (Held && queue.Count == 0) buffer.Add(new PointerSample(FingerId, PointerPhase.Moved, position));
            queue.Clear();
            return buffer.Count - start;
        }
    }
}
