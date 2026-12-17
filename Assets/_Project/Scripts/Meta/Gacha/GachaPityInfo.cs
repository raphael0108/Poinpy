using System;

namespace Poinpy.Meta
{
    public readonly struct GachaPityInfo
    {
        public readonly int Current;
        public readonly int Max;

        public GachaPityInfo(int pity, int pityPulls)
        {
            Max = Math.Max(0, pityPulls);
            Current = Max > 0 ? Math.Min(Math.Max(0, pity), Max) : 0;
        }

        public bool Enabled => Max > 0;

        public float Fill => Enabled ? (float)Current / Max : 0f;

        public bool NextIsGuaranteed => Enabled && Current + 1 >= Max;
    }
}
