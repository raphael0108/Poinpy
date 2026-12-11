using Poinpy.Core;

namespace Poinpy.Run
{
    /// <summary>
    /// Tham số sinh màn của một ải, chép từ <see cref="GameBalance"/> (quy tắc 5) để lớp thuần không phụ thuộc asset.
    /// Giá trị mặc định = giá trị khởi đầu của GameBalance (dùng trong test).
    /// </summary>
    public class GenerationRules
    {
        public StageType StageType = StageType.SpeedRush;
        public int ChunkWidthCells = 10;
        public float MaxPlatformGap = 5f;
        public float WallBounceEveryHeight = 60f;
        public int SafeLandingCells = 3;
        public int ItemClearance = 1;
        public float CheckpointSpacing = 50f;
        public float HeightToPortal = 150f;
        public float FruitRate = 100f;
        public float EnemyRate;
        public float HazardRate;
        public float MovingHazardShare;
        public int MovingHazardTravelCells = 2;
        /// <summary>Ô trống đáp tối thiểu thêm cho đoạn platform có quái đứng yên (Flower).</summary>
        public int StationaryExtraLandingCells = 1;

        /// <summary>
        /// Hành vi của từng prefab quái của biome (cùng thứ tự <c>BiomeConfig.enemyPrefabs</c>). Null/rỗng = không biết → coi mọi quái là đi tuần
        /// (test, Tutorial). Có giá trị thì <see cref="SpawnResolver"/> chọn quái theo ô và tránh đặt quái đứng yên ở chỗ chật.
        /// </summary>
        public EnemyBehavior[] EnemyBehaviors;

        /// <summary>x nhỏ nhất của lòng màn; tường trái ở <c>MinX − 1</c>.</summary>
        public int MinX => -(ChunkWidthCells / 2);

        /// <summary>x lớn nhất của lòng màn; tường phải ở <c>MaxX + 1</c>.</summary>
        public int MaxX => MinX + ChunkWidthCells - 1;

        public static GenerationRules FromBalance(GameBalance balance, StageType type)
        {
            var stage = balance.GetStage(type);
            return new GenerationRules
            {
                StageType = type,
                ChunkWidthCells = balance.chunkWidthCells,
                MaxPlatformGap = balance.maxPlatformGap,
                WallBounceEveryHeight = balance.wallBounceEveryHeight,
                SafeLandingCells = balance.safeLandingCells,
                ItemClearance = balance.itemClearance,
                CheckpointSpacing = balance.checkpointSpacing,
                HeightToPortal = stage.heightToPortal,
                FruitRate = stage.fruitRate,
                EnemyRate = stage.enemyRate,
                HazardRate = stage.hazardRate,
                MovingHazardShare = balance.GetMovingHazardShare(type),
                MovingHazardTravelCells = balance.movingHazardTravelCells,
                StationaryExtraLandingCells = balance.stationaryExtraLandingCells,
            };
        }
    }
}
