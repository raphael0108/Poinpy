using System;
using Poinpy.Core;

namespace Poinpy.Gameplay
{
    public static class EnergyRules
    {
        public static float HeightFactor(int energy, GameBalance balance)
        {
            if (balance == null) return 1f;
            return energy >= balance.energyCostPerLaunch ? 1f : balance.energyLowHeightFactor;
        }

        public static float MaxHeight(float maxHeight, float factor, float minHeight) =>
            Math.Max(minHeight, maxHeight * factor);

        public static bool IsLow(LaunchEnergy energy, GameBalance balance) =>
            energy != null && balance != null && energy.Ratio <= balance.energyLowWarnRatio;

        public static int RespawnFloor(GameBalance balance) =>
            balance == null ? 0 : (int)Math.Ceiling(balance.energyMax * balance.energyRespawnMinRatio);

        public static float ExpectedDemand(float height, GameBalance balance) =>
            balance.energyExpectedClimbPerLaunch <= 0f
                ? float.PositiveInfinity
                : height / balance.energyExpectedClimbPerLaunch * balance.energyCostPerLaunch;

        public static float ExpectedSupply(int fruits, int checkpoints, GameBalance balance) =>
            (balance.energyRefillOnStageStart ? balance.energyMax : 0)
            + checkpoints * balance.energyPerCheckpoint
            + fruits * balance.energyExpectedFruitPickupRatio * balance.energyPerFruit;

        // Số quả ít nhất để ExpectedSupply ≥ demandRatio × ExpectedDemand; không đủ dù giữ hết maxFruits thì trả maxFruits + 1.
        public static int MinFruits(float height, int checkpoints, int maxFruits, GameBalance balance, float demandRatio = 1f)
        {
            var demand = ExpectedDemand(height, balance) * demandRatio;
            for (var fruits = 0; fruits <= maxFruits; fruits++)
                if (ExpectedSupply(fruits, checkpoints, balance) >= demand) return fruits;
            return maxFruits + 1;
        }
    }
}
