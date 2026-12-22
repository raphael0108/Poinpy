using System;
using UnityEngine;

namespace Poinpy.Core
{
    public readonly struct DevLaunch
    {
        public readonly int StageIndex;
        public readonly int BiomeIndex;
        public readonly int Coins;

        public DevLaunch(int stageIndex, int biomeIndex, int coins)
        {
            StageIndex = stageIndex;
            BiomeIndex = biomeIndex;
            Coins = coins;
        }
    }

    public static class DevShortcuts
    {
        public const string StageParam = "devStage";
        public const string BiomeParam = "devBiome";
        public const string CoinsParam = "devCoins";

        public static readonly bool IsDevelopmentBuild =
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
            true;
#else
            false;
#endif

        internal static bool? TestEnabled;

        public static bool Enabled => TestEnabled ?? IsDevelopmentBuild;

        public static bool TryReadLaunch(int stageCount, out DevLaunch launch) =>
            TryRead(Application.absoluteURL, Enabled, stageCount, out launch);

        public static bool TryRead(string url, bool developmentBuild, int stageCount, out DevLaunch launch)
        {
            launch = default;
            return developmentBuild && TryParse(url, stageCount, out launch);
        }

        public static bool TryParse(string url, int stageCount, out DevLaunch launch)
        {
            launch = default;
            if (string.IsNullOrEmpty(url)) return false;
            var q = url.IndexOf('?');
            if (q < 0) return false;
            var hash = url.IndexOf('#', q);
            var query = hash < 0 ? url.Substring(q + 1) : url.Substring(q + 1, hash - q - 1);

            int? stage = null, biome = null, coins = null;
            foreach (var pair in query.Split('&'))
            {
                var eq = pair.IndexOf('=');
                if (eq <= 0) continue;
                var key = pair.Substring(0, eq);
                if (!int.TryParse(Uri.UnescapeDataString(pair.Substring(eq + 1)), out var value)) continue;
                if (string.Equals(key, StageParam, StringComparison.OrdinalIgnoreCase)) stage = value;
                else if (string.Equals(key, BiomeParam, StringComparison.OrdinalIgnoreCase)) biome = value;
                else if (string.Equals(key, CoinsParam, StringComparison.OrdinalIgnoreCase)) coins = value;
            }
            if (!stage.HasValue && !biome.HasValue && !coins.HasValue) return false;

            var stageIndex = Mathf.Clamp((stage ?? 1) - 1, 0, Math.Max(0, stageCount - 1));
            launch = new DevLaunch(stageIndex, Math.Max(0, biome ?? 0), Math.Max(0, coins ?? 0));
            return true;
        }
    }
}
