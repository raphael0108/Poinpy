using System;

namespace Poinpy.Gameplay
{
    public static class BossLanes
    {
        public static int SlotCount(float innerWidth, float slotWidth) =>
            slotWidth <= 0f ? 1 : Math.Max(1, (int)Math.Floor(innerWidth / slotWidth));

        public static float SlotCenterX(float centerX, float innerWidth, float slotWidth, int index)
        {
            var count = SlotCount(innerWidth, slotWidth);
            return centerX + (index - (count - 1) * 0.5f) * slotWidth;
        }

        public static int PickCount(int wanted, int slotCount, int minFree) =>
            Math.Max(1, Math.Min(wanted, slotCount - Math.Max(0, minFree)));

        public static int[] PickSlots(int slotCount, int count, Func<int, int> next)
        {
            count = Math.Max(0, Math.Min(count, slotCount));
            var pool = new int[slotCount];
            for (var i = 0; i < slotCount; i++) pool[i] = i;
            for (var i = 0; i < count; i++)
            {
                var j = i + next(slotCount - i);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            var picked = new int[count];
            Array.Copy(pool, picked, count);
            Array.Sort(picked);
            return picked;
        }

        public static float MeteorStartX(float targetX, float vx, float vy, float startY, float targetY) =>
            vy <= 0f ? targetX : targetX - vx * ((startY - targetY) / vy);

        public static float ClampLaneX(float x, float centerX, float innerWidth, float width)
        {
            var half = Math.Max(0f, innerWidth * 0.5f - width * 0.5f);
            return Math.Max(centerX - half, Math.Min(centerX + half, x));
        }
    }
}
