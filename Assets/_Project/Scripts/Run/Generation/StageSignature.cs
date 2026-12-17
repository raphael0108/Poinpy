using System.Text;

namespace Poinpy.Run
{
    public static class StageSignature
    {
        public static string Of(StageLayout layout)
        {
            var sb = new StringBuilder();
            foreach (var p in layout.Placements) sb.Append(p.Chunk.Id).Append('@').Append(p.OriginY).Append(';');
            foreach (var s in layout.Spawns)
                sb.Append((int)s.Kind).Append(',').Append(s.Cell.x).Append(',').Append(s.Cell.y).Append(',')
                  .Append((int)s.Fruit).Append(',').Append(s.Travel.x).Append(',').Append(s.Travel.y).Append(';');

            unchecked
            {
                var hash = 2166136261u;
                foreach (var c in sb.ToString()) hash = (hash ^ c) * 16777619u;
                return hash.ToString("x8");
            }
        }
    }
}
