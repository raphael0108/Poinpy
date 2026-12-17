namespace Poinpy.Gameplay
{
    public enum GestureKind
    {
        None,
        Tap,
        Launch,
    }

    public static class PointerGesture
    {
        public static GestureKind Classify(float heldSeconds, float dragDistance, float tapMaxDuration, float minDragDistance)
        {
            if (dragDistance >= minDragDistance) return GestureKind.Launch;
            return heldSeconds <= tapMaxDuration ? GestureKind.Tap : GestureKind.None;
        }

        public static bool ShouldShowAim(float heldSeconds, float dragDistance, float tapMaxDuration, float minDragDistance) =>
            dragDistance >= minDragDistance || heldSeconds > tapMaxDuration;
    }
}
