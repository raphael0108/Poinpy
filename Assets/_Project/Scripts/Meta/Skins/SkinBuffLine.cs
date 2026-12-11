namespace Poinpy.Meta
{
    /// <summary>Một dòng buff: <see cref="Value"/> là số thay cho {0}: phần trăm cho Coin/Height, số nguyên cho Launch/Shield.</summary>
    public readonly struct SkinBuffLine
    {
        public readonly SkinBuffKind Kind;
        public readonly int Value;

        public SkinBuffLine(SkinBuffKind kind, int value)
        {
            Kind = kind;
            Value = value;
        }

        public string LocalizationKey
        {
            get
            {
                switch (Kind)
                {
                    case SkinBuffKind.Coin: return "buff.skin.coin";
                    case SkinBuffKind.Height: return "buff.skin.height";
                    case SkinBuffKind.Launch: return "buff.skin.launch";
                    default: return "buff.skin.shield";
                }
            }
        }
    }
}
