using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Tests.PlayMode
{
    public interface ITestFinger
    {
        void Press(Vector2 screenPos);
        void MoveTo(Vector2 screenPos);
        void Release();
    }

    public class CssFinger : ITestFinger
    {
        public const int PointerId = 11;

        private readonly QueuedWebPointerFeed feed;
        private readonly Vector2 cssSize;
        private bool held;
        private Vector2 last;

        public CssFinger(QueuedWebPointerFeed feed, Vector2 cssSize)
        {
            this.feed = feed;
            this.cssSize = cssSize;
        }

        private Vector2 ToCss(Vector2 screenPos) =>
            new Vector2(screenPos.x / Screen.width * cssSize.x, (1f - screenPos.y / Screen.height) * cssSize.y);

        public void Press(Vector2 screenPos)
        {
            held = true;
            last = ToCss(screenPos);
            feed.Push(PointerId, PointerPhase.Began, last, cssSize);
        }

        public void MoveTo(Vector2 screenPos)
        {
            if (!held) return;
            last = ToCss(screenPos);
            feed.Push(PointerId, PointerPhase.Moved, last, cssSize);
        }

        public void Release()
        {
            if (!held) return;
            held = false;
            feed.Push(PointerId, PointerPhase.Ended, last, cssSize);
        }
    }
}
