using UnityEngine;

namespace Poinpy.Run
{
    public readonly struct AirLaunchPlan
    {
        public readonly Vector2 Hop;
        public readonly Vector2 AirDrag;
        public readonly Vector2 HopApexFeet;
        public readonly PlannerOutcome Landing;

        public AirLaunchPlan(Vector2 hop, Vector2 airDrag, Vector2 hopApexFeet, PlannerOutcome landing)
        {
            Hop = hop;
            AirDrag = airDrag;
            HopApexFeet = hopApexFeet;
            Landing = landing;
        }
    }

    public static class TutorialAirLaunchPlanner
    {
        public static readonly float[] HopMagnitudes = { 3f, 2.4f, 1.8f, 1.4f, 1f };

        public static int SurfaceIndex(PlannerWorld world, TutorialChunkLibrary.Platform p)
        {
            for (var i = 0; i < world.Surfaces.Count; i++)
            {
                var s = world.Surfaces[i];
                if (Mathf.Abs(s.S - p.S) < 0.01f && s.X0 <= p.MinX + 0.01f && s.X1 >= p.MaxX - 0.01f) return i;
            }
            return -1;
        }

        public static Vector2 ZoneFeet(StageLayout layout, int zoneId)
        {
            foreach (var s in layout.Spawns)
                if (s.Kind == SpawnKind.TutorialZone && s.Tag == zoneId) return new Vector2(s.Position.x, s.Position.y - layout.StartY);
            return Vector2.zero;
        }

        public static bool AirLaunchLands(PlannerOutcome o, int surface, float x0, float x1, float maxApexFeet, float bodyCenter) =>
            o.Landed && o.Surface == surface && o.LandX >= x0 && o.LandX <= x1 && !o.HitAvoid && o.Apex.y - bodyCenter <= maxApexFeet;

        public static bool TryPlan(PlannerWorld world, Vector2 feet, int surface, float x0, float x1, float maxApexFeet, out AirLaunchPlan plan,
            float hopAngleSpread = 30f, float goodEnoughMargin = float.PositiveInfinity)
        {
            plan = default;
            if (surface < 0) return false;
            var ph = world.Physics;
            var bestScore = float.NegativeInfinity;
            var found = false;

            for (var angle = 90f - hopAngleSpread; angle <= 90f + hopAngleSpread; angle += 6f)
            foreach (var mag in HopMagnitudes)
            {
                if (found && TutorialLaunchPlanner.Margin(plan.Landing.LandX, x0, x1) >= goodEnoughMargin) return true;
                var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                var hop = TutorialLaunchPlanner.Simulate(world, feet, dir * mag);
                if (hop.Apex.y < feet.y + ph.BodyCenter + 1f) continue;
                var apexFeet = new Vector2(hop.Apex.x, hop.Apex.y - ph.BodyCenter);
                if (apexFeet.y > maxApexFeet) continue;

                for (var a2 = 4f; a2 <= 176f; a2 += 4f)
                {
                    var d2 = new Vector2(Mathf.Cos(a2 * Mathf.Deg2Rad), Mathf.Sin(a2 * Mathf.Deg2Rad));
                    for (var m2 = ph.MaxDrag; m2 >= ph.MinDrag + 0.05f - 1e-4f; m2 -= 0.25f)
                    {
                        var o = TutorialLaunchPlanner.Simulate(world, apexFeet, d2 * m2);
                        if (!AirLaunchLands(o, surface, x0, x1, maxApexFeet, ph.BodyCenter)) continue;
                        var score = TutorialLaunchPlanner.Margin(o.LandX, x0, x1) - Mathf.Abs(angle - 90f) * 0.01f - 0.05f * o.LandTime;
                        if (score <= bestScore) continue;
                        bestScore = score;
                        plan = new AirLaunchPlan(dir * mag, d2 * m2, apexFeet, o);
                        found = true;
                    }
                }
            }
            return found;
        }
    }
}
