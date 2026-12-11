using System.Collections.Generic;
using Poinpy.Core;

namespace Poinpy.Run
{
    /// <summary>Rút N buff khác nhau cho màn chọn 1/3 sau ải. Thuần logic, seed tái lập.</summary>
    public static class BuffPool
    {
        /// <returns>Tối đa <paramref name="count"/> buff khác nhau (ít hơn nếu không đủ hợp lệ).</returns>
        public static List<RoguelikeBuff> Draw(IReadOnlyList<RoguelikeBuff> all, RunBuffs owned, BuffMode mode,
            int count, SeededRandom rng)
        {
            var candidates = new List<RoguelikeBuff>();
            foreach (var buff in all)
            {
                if (buff != null && buff.AllowedIn(mode) && buff.weight > 0f && owned.CanOffer(buff.effect))
                    candidates.Add(buff);
            }

            var result = new List<RoguelikeBuff>();
            while (result.Count < count && candidates.Count > 0)
            {
                var weights = new float[candidates.Count];
                for (var i = 0; i < weights.Length; i++) weights[i] = candidates[i].weight;
                var index = rng.PickWeighted(weights);
                if (index < 0) break;
                result.Add(candidates[index]);
                candidates.RemoveAt(index);
            }
            return result;
        }
    }
}
