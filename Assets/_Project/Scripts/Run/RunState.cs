using Poinpy.Core;
using Poinpy.Meta;

namespace Poinpy.Run
{
    public class RunState
    {
        public int BiomeIndex { get; }
        public int Seed { get; }
        public int StageCount { get; }
        public RunBuffs Buffs { get; }
        public SkinLoadout Skin { get; }

        public int StageIndex { get; private set; }
        public int CompletedCoins { get; private set; }
        public int SpentCoins { get; private set; }
        public double CompletedScore { get; private set; }
        public bool Finished { get; private set; }
        public bool Won { get; private set; }

        public RunState(int biomeIndex, int seed, int stageCount, BuffRules buffRules, SkinLoadout skin = default)
        {
            BiomeIndex = biomeIndex;
            Seed = seed;
            StageCount = stageCount;
            Buffs = new RunBuffs(buffRules);
            Skin = skin;
        }

        public StageType CurrentStageType => (StageType)StageIndex;
        public bool IsLastStage => StageIndex >= StageCount - 1;

        public int StageSeed(int index) => SeededRandom.SubSeed(Seed, index);

        public int CurrentStageSeed => StageSeed(StageIndex);

        public bool OffersBuffAfterCurrentStage => !IsLastStage;

        public bool CompleteStage(int stageCoins, double stageScore)
        {
            if (Finished) return false;
            CompletedCoins += stageCoins;
            CompletedScore += stageScore;
            if (IsLastStage)
            {
                Finished = true;
                Won = true;
                return false;
            }
            StageIndex++;
            return true;
        }

        public void DevStartAt(int stageIndex, int coins)
        {
            if (Finished) return;
            StageIndex = System.Math.Max(0, System.Math.Min(stageIndex, StageCount - 1));
            CompletedCoins = System.Math.Max(0, coins);
        }

        public bool TrySpend(int price)
        {
            if (Finished || price < 0 || price > CompletedCoins) return false;
            CompletedCoins -= price;
            SpentCoins += price;
            return true;
        }

        public void Fail()
        {
            if (Finished) return;
            Finished = true;
            Won = false;
        }

        public int TotalCoins(int currentStageCoins) => CompletedCoins + currentStageCoins;

        public double TotalScore(double currentStageScore) => CompletedScore + currentStageScore;
    }
}
