using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Màu hạt/chữ theo loại quả.</summary>
    public static class FruitColors
    {
        public static Color For(FruitType type)
        {
            switch (type)
            {
                case FruitType.Strawberry: return new Color(1f, 0.25f, 0.35f);
                case FruitType.Grape: return new Color(0.7f, 0.35f, 0.95f);
                case FruitType.Orange: return new Color(1f, 0.6f, 0.15f);
                case FruitType.Watermelon: return new Color(0.35f, 0.9f, 0.4f);
                default: return Color.white;
            }
        }
    }
}
