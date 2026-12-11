using System.Collections.Generic;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Tests.PlayMode
{
    /// <summary>
    /// Nguồn input giả lập cho <see cref="PlayerLauncher"/>: bot nhấn / kéo / thả như ngón tay thật.
    /// Mẫu Began/Ended được xếp hàng và phát đúng thứ tự; khi còn giữ, mỗi frame phát một mẫu Moved (launcher yêu cầu).
    /// </summary>
    public class ScriptedPointerSource : IPointerSource
    {
        public const int FingerId = 7;

        private readonly List<PointerSample> queue = new List<PointerSample>();
        private Vector2 position;

        public bool Held { get; private set; }
        private bool divePending;

        /// <summary>Launcher đọc thuộc tính này ngay đầu Update: trả true đúng một lần sau <see cref="PressDiveKey"/>.</summary>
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

        /// <summary>Bấm phím Dậm (S) ở frame kế tiếp.</summary>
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
