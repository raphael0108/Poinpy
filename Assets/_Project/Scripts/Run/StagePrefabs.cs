using System;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>Prefab đối tượng dùng chung mọi biome khi dựng ải (quả, coin, checkpoint, Portal). Quái/bẫy lấy từ <see cref="BiomeConfig"/>.</summary>
    [Serializable]
    public class StagePrefabs
    {
        [Tooltip("Theo thứ tự enum FruitType: Strawberry, Grape, Orange, Watermelon.")]
        public GameObject[] fruits;
        public GameObject fruitCoin;
        public GameObject checkpoint;
        [Tooltip("Prefab Portal (sprite đổi theo BiomeConfig.portalIdle/Active). Để trống: StageBuilder dựng hình placeholder không có trigger.")]
        public GameObject portal;

        public GameObject FruitOf(Core.FruitType type)
        {
            var index = (int)type;
            return fruits != null && index >= 0 && index < fruits.Length ? fruits[index] : null;
        }
    }
}
