using System;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Hình học thuần của các skill "làn dọc" (Bat_King DiveStrike/ProjectileRain, Lava_Golem FireColumn/MeteorRain):
    /// chia lòng màn thành các làn đều nhau, chọn làn sao cho luôn còn chỗ trống để né. Không phụ thuộc Unity.
    /// </summary>
    public static class BossLanes
    {
        /// <summary>Số làn trong lòng màn (ít nhất 1).</summary>
        public static int SlotCount(float innerWidth, float slotWidth) =>
            slotWidth <= 0f ? 1 : Math.Max(1, (int)Math.Floor(innerWidth / slotWidth));

        /// <summary>Tâm X của làn <paramref name="index"/> (0 = trái nhất); các làn căn giữa quanh <paramref name="centerX"/>.</summary>
        public static float SlotCenterX(float centerX, float innerWidth, float slotWidth, int index)
        {
            var count = SlotCount(innerWidth, slotWidth);
            return centerX + (index - (count - 1) * 0.5f) * slotWidth;
        }

        /// <summary>Số làn bị bắn thực tế: ≥1, và luôn chừa ≥ <paramref name="minFree"/> làn trống để né.</summary>
        public static int PickCount(int wanted, int slotCount, int minFree) =>
            Math.Max(1, Math.Min(wanted, slotCount - Math.Max(0, minFree)));

        /// <summary>
        /// Chọn <paramref name="count"/> làn khác nhau (Fisher–Yates một phần). <paramref name="next"/>(n) trả số nguyên trong [0, n).
        /// Kết quả sắp tăng dần.
        /// </summary>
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

        /// <summary>X xuất phát của thiên thạch để tới đúng (targetY) tại <paramref name="targetX"/> khi bay với vận tốc ngang <paramref name="vx"/>, rơi <paramref name="vy"/> (>0).</summary>
        public static float MeteorStartX(float targetX, float vx, float vy, float startY, float targetY) =>
            vy <= 0f ? targetX : targetX - vx * ((startY - targetY) / vy);

        /// <summary>Giới hạn X để mép làn (rộng <paramref name="width"/>) nằm trong lòng màn.</summary>
        public static float ClampLaneX(float x, float centerX, float innerWidth, float width)
        {
            var half = Math.Max(0f, innerWidth * 0.5f - width * 0.5f);
            return Math.Max(centerX - half, Math.Min(centerX + half, x));
        }
    }
}
