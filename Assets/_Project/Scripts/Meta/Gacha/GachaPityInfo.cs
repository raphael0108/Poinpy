using System;

namespace Poinpy.Meta
{
    /// <summary>Số hiển thị của thanh pity ("37/50") và nhãn "lượt sau chắc chắn Huyền thoại". Thuần, không Unity.</summary>
    public readonly struct GachaPityInfo
    {
        public readonly int Current;
        public readonly int Max;

        public GachaPityInfo(int pity, int pityPulls)
        {
            Max = Math.Max(0, pityPulls);
            Current = Max > 0 ? Math.Min(Math.Max(0, pity), Max) : 0;
        }

        /// <summary>pityPulls ≤ 0 = tắt pity → ẩn thanh.</summary>
        public bool Enabled => Max > 0;

        public float Fill => Enabled ? (float)Current / Max : 0f;

        /// <summary>Lượt kế tiếp bị ép Legendary (pity + 1 ≥ pityPulls, khớp <see cref="GachaService"/>).</summary>
        public bool NextIsGuaranteed => Enabled && Current + 1 >= Max;
    }
}
