using System;
using Poinpy.Core;

namespace Poinpy.Run
{
    public readonly struct RunRequest
    {
        public readonly int BiomeIndex;
        public readonly int Seed;
        public readonly string SkinId;

        public RunRequest(int biomeIndex, int seed, string skinId = null)
        {
            BiomeIndex = biomeIndex;
            Seed = seed;
            SkinId = skinId;
        }
    }

    public static class RunLauncher
    {
        private static RunRequest? pending;

        public static bool HasPending => pending.HasValue;

        public static RunRequest Prepare(int unlockedCount, int lastBiomeIndex, int noRepeatMinUnlocked, int runSeed)
        {
            var biome = BiomeSelector.Pick(unlockedCount, lastBiomeIndex, noRepeatMinUnlocked, new SeededRandom(runSeed));
            return new RunRequest(biome, runSeed);
        }

        public static RunRequest Begin(GameBalance balance, int? debugSeed = null, int? biomeIndex = null)
        {
            var save = SaveSystem.Instance;
            var seed = debugSeed ?? NewSeed();
            var request = biomeIndex.HasValue
                ? new RunRequest(biomeIndex.Value, seed)
                : Prepare(
                    save != null ? save.Data.unlockedBiomeCount : 1,
                    save != null ? save.Data.lastBiomeIndex : -1,
                    balance != null ? balance.noRepeatBiomeMinUnlocked : 2,
                    seed);
            request = new RunRequest(request.BiomeIndex, request.Seed, save != null ? save.Data.equippedSkin : null);
            pending = request;
            if (save != null) save.SetLastBiome(request.BiomeIndex);
            return request;
        }

        public static void Queue(RunRequest request) => pending = request;

        public static bool TryConsume(out RunRequest request)
        {
            request = pending ?? default;
            var had = pending.HasValue;
            pending = null;
            return had;
        }

        public static void Clear() => pending = null;

        public static int NewSeed()
        {
            unchecked
            {
                var t = DateTime.UtcNow.Ticks;
                return (int)(t ^ (t >> 32)) & int.MaxValue;
            }
        }
    }
}
