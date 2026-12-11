using System.Collections.Generic;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Đọc <see cref="Input"/> (touch ưu tiên, không có thì chuột trái). Cảm giác y như code gốc của PlayerLauncher.</summary>
    public class LegacyPointerSource : IPointerSource
    {
        public const int MouseId = -1;
        private bool mouseDown;

        public bool DivePressed =>
            Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow) || Input.GetMouseButtonDown(1);

        public int GetSamples(List<PointerSample> buffer)
        {
            var start = buffer.Count;
            if (Input.touchCount > 0)
            {
                mouseDown = false;
                for (var i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    buffer.Add(new PointerSample(t.fingerId, Map(t.phase), t.position));
                }
                return buffer.Count - start;
            }

            if (Input.GetMouseButtonDown(0))
            {
                mouseDown = true;
                buffer.Add(new PointerSample(MouseId, PointerPhase.Began, Input.mousePosition));
            }
            else if (mouseDown)
            {
                var up = Input.GetMouseButtonUp(0) || !Input.GetMouseButton(0);
                if (up) mouseDown = false;
                buffer.Add(new PointerSample(MouseId, up ? PointerPhase.Ended : PointerPhase.Moved, Input.mousePosition));
            }
            return buffer.Count - start;
        }

        private static PointerPhase Map(TouchPhase phase)
        {
            switch (phase)
            {
                case TouchPhase.Began: return PointerPhase.Began;
                case TouchPhase.Ended: return PointerPhase.Ended;
                case TouchPhase.Canceled: return PointerPhase.Canceled;
                default: return PointerPhase.Moved;
            }
        }
    }
}
