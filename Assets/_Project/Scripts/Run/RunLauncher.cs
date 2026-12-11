using System;
using Poinpy.Core;

namespace Poinpy.Run
{
    /// <summary>Tham số một run: biome + seed gốc (ải i dùng <see cref="RunState.StageSeed"/>).</summary>
    public readonly struct RunRequest
    {
        public readonly int BiomeIndex;
        public readonly int Seed;
        /// <summary>Skin đang mặc chụp lúc bắt đầu run; null/rỗng = đọc save lúc vào Game.</summary>
        public readonly string SkinId;

        public RunRequest(int biomeIndex, int seed, string skinId = null)
        {
            BiomeIndex = biomeIndex;
            Seed = seed;
            SkinId = skinId;
        }
    }

    /// <summary>
    /// Chuyển tham số run từ Hub sang scene Game (static handoff, không singleton mới).
    /// Hub/Chơi lại gọi <see cref="Begin"/> rồi load scene Game; <c>RunDirector</c> gọi <see cref="TryConsume"/>.
    /// Mở thẳng scene Game (không qua Hub) thì director tự tạo run Khu Vườn.
    /// </summary>
    public static class RunLauncher
    {
        private static RunRequest? pending;

        public static bool HasPending => pending.HasValue;

        /// <summary>Chọn biome kế tiếp (thuần logic) rồi đóng gói cùng seed.</summary>
        public static RunRequest Prepare(int unlockedCount, int lastBiomeIndex, int noRepeatMinUnlocked, int runSeed)
        {
            var biome = BiomeSelector.Pick(unlockedCount, lastBiomeIndex, noRepeatMinUnlocked, new SeededRandom(runSeed));
            return new RunRequest(biome, runSeed);
        }

        /// <summary>
        /// Chuẩn bị run kế từ save hiện tại; ghi biome vừa chọn vào save.
        /// <paramref name="biomeIndex"/> có giá trị = giữ biome đó (Chơi lại sau khi thua), không chọn lại theo luật biome kế tiếp.
        /// </summary>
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

        /// <summary>Đặt sẵn request cho lần vào Game kế (Chunk Play Test).</summary>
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
