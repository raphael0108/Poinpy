using Poinpy.Core;
using Poinpy.Meta;

namespace Poinpy.Run
{
    /// <summary>
    /// Trạng thái một run: 1 biome, <c>stagesPerRun</c> ải liên tiếp, buff và điểm/coin cộng dồn.
    /// Thuần logic; <c>RunDirector</c> điều khiển.
    /// </summary>
    public class RunState
    {
        public int BiomeIndex { get; }
        public int Seed { get; }
        public int StageCount { get; }
        public RunBuffs Buffs { get; }
        /// <summary>Buff skin chụp lúc bắt đầu run (đổi skin giữa run không ảnh hưởng).</summary>
        public SkinLoadout Skin { get; }

        public int StageIndex { get; private set; }
        public int CompletedCoins { get; private set; }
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

        /// <summary>Seed riêng của ải <paramref name="index"/> (tái lập, độc lập giữa các ải).</summary>
        public int StageSeed(int index) => SeededRandom.SubSeed(Seed, index);

        public int CurrentStageSeed => StageSeed(StageIndex);

        /// <summary>Sau ải 1..N−1 hiện màn chọn buff, sau ải cuối thì không.</summary>
        public bool OffersBuffAfterCurrentStage => !IsLastStage;

        /// <summary>Qua Portal: cộng điểm/coin ải vào tổng; ải cuối → thắng run.</summary>
        /// <returns>true nếu còn ải kế (đã chuyển <see cref="StageIndex"/>).</returns>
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

        /// <summary>Thua / thoát giữa chừng.</summary>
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
