using Poinpy.Core;

namespace Poinpy.Run
{
    public class GenerationRules
    {
        public StageType StageType = StageType.SpeedRush;
        public int ChunkWidthCells = 10;
        public float MaxPlatformGap = 5f;
        public float WallBounceEveryHeight = 60f;
        public int SafeLandingCells = 3;
        public float SafeStartHeight;
        public int ItemClearance = 1;
        public float CheckpointSpacing = 50f;
        public float HeightToPortal = 150f;
        public float FruitRate = 100f;
        public float EnemyRate;
        public float HazardRate;
        public float CoinRate;
        public float FruitSkipPercent;
        public float FruitFillPercent;
        // Có giá trị → bỏ quả không được kéo nguồn năng lượng dự kiến xuống dưới mức cần (EnergyRules). Chỉ FromBalance gán.
        public GameBalance EnergyFloorBalance;
        public float MovingHazardShare;
        public int MovingHazardTravelCells = 2;
        public int StationaryExtraLandingCells = 1;

        public EnemyBehavior[] EnemyBehaviors;

        public float MaxAirLaunchGap;
        public System.Collections.Generic.List<(int From, int To)> AirLaunchGaps = new System.Collections.Generic.List<(int From, int To)>();

        public float MaxGapFor(int fromSurface, int toSurface)
        {
            foreach (var gap in AirLaunchGaps)
                if (gap.From == fromSurface && gap.To == toSurface) return MaxAirLaunchGap;
            return MaxPlatformGap;
        }

        public bool InSafeStart(float startY, float y) => SafeStartHeight > 0f && !float.IsNaN(startY) && y - startY < SafeStartHeight;

        public int MinX => -(ChunkWidthCells / 2);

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
                SafeStartHeight = balance.safeStartHeight,
                ItemClearance = balance.itemClearance,
                CheckpointSpacing = balance.checkpointSpacing,
                HeightToPortal = stage.heightToPortal,
                FruitRate = stage.fruitRate,
                EnemyRate = stage.enemyRate,
                HazardRate = stage.hazardRate,
                CoinRate = stage.coinRate,
                FruitSkipPercent = stage.fruitSkipPercent,
                FruitFillPercent = stage.fruitFillPercent,
                EnergyFloorBalance = balance,
                MovingHazardShare = balance.GetMovingHazardShare(type),
                MovingHazardTravelCells = balance.movingHazardTravelCells,
                StationaryExtraLandingCells = balance.stationaryExtraLandingCells,
            };
        }
    }
}
