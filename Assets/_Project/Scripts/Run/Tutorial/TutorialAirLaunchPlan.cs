using System;
using System.Collections;
using System.Collections.Generic;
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

        public const float HandAngleError = 8f;
        public const float HandLengthError = 0.15f;
        public const float ApexClearance = 0.4f;

        public static readonly float[] AngleOffsets = { -1f, -0.75f, -0.5f, -0.25f, 0f, 0.25f, 0.5f, 0.75f, 1f };
        public static readonly float[] LengthOffsets = { -1f, -2f / 3f, -1f / 3f, 0f, 1f / 3f, 2f / 3f, 1f };
        private static readonly float[] HopTilts = { 10f, 18f, 26f };
        private static readonly float[] HopLengths = { 1f, 0.9f };

        public static IEnumerable<Vector2> HandErrors(Vector2 drag, float maxDrag)
        {
            var angle = Mathf.Atan2(drag.y, drag.x) * Mathf.Rad2Deg;
            var mag = drag.magnitude;
            foreach (var da in AngleOffsets)
            foreach (var dl in LengthOffsets)
            {
                var a = (angle + da * HandAngleError) * Mathf.Deg2Rad;
                var m = Mathf.Min(mag * (1f + dl * HandLengthError), maxDrag);
                yield return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * m;
            }
        }

        public static bool SurvivesHandError(PlannerWorld world, Vector2 feet, Vector2 drag, Func<PlannerOutcome, bool> accept)
        {
            var ph = world.Physics;
            if (drag.magnitude * (1f - HandLengthError) < ph.MinDrag + 0.05f) return false;
            foreach (var d in HandErrors(drag, ph.MaxDrag))
                if (!accept(TutorialLaunchPlanner.Simulate(world, feet, d))) return false;
            return true;
        }

        public sealed class AirShotPlan
        {
            public bool Found;
            public Vector2 Drag;
            public PlannerOutcome Landing;
            public bool Robust;
        }

        public sealed class HopPlan
        {
            public bool Found;
            public Vector2 Hop;
        }

        public static bool TryPlanAirShot(PlannerWorld world, Vector2 feet, int surface, float x0, float x1, float maxApexFeet,
            out Vector2 drag, out PlannerOutcome landing, out bool robust, bool coarse = false)
        {
            var plan = new AirShotPlan();
            Drain(PlanAirShot(world, feet, surface, x0, x1, maxApexFeet, coarse, plan));
            drag = plan.Drag;
            landing = plan.Landing;
            robust = plan.Robust;
            return plan.Found;
        }

        private static void Drain(IEnumerator steps)
        {
            while (steps.MoveNext()) { }
        }

        public static IEnumerator PlanAirShot(PlannerWorld world, Vector2 feet, int surface, float x0, float x1, float maxApexFeet,
            bool coarse, AirShotPlan result)
        {
            result.Found = false;
            result.Drag = Vector2.zero;
            result.Landing = default;
            result.Robust = false;
            if (surface < 0) yield break;
            var ph = world.Physics;
            var bodyCenter = ph.BodyCenter;
            var minApexFeet = world.Surfaces[surface].S + ApexClearance;
            bool Accept(PlannerOutcome o) => AirLaunchLands(o, surface, x0, x1, maxApexFeet, bodyCenter) && o.Apex.y - bodyCenter >= minApexFeet;

            var angleStep = coarse ? 3f : 1f;
            var magStep = coarse ? 0.3f : 0.1f;
            var min = ph.MinDrag + 0.05f;
            var max = ph.MaxDrag;
            var angles = Mathf.FloorToInt(174f / angleStep) + 1;
            var mags = Mathf.FloorToInt((max - min + 1e-4f) / magStep) + 1;
            var ok = new bool[angles, mags];
            var outcomes = new PlannerOutcome[angles, mags];
            var any = false;
            var towardLeft = (x0 + x1) * 0.5f < feet.x;
            for (var a = 0; a < angles; a++)
            {
                var deg = 3f + a * angleStep;
                if (coarse && (towardLeft ? deg < 87f : deg > 93f)) continue;
                var dir = Dir(a, angleStep);
                for (var m = 0; m < mags; m++)
                {
                    var o = TutorialLaunchPlanner.Simulate(world, feet, dir * (max - magStep * m));
                    outcomes[a, m] = o;
                    ok[a, m] = Accept(o);
                    any |= ok[a, m];
                }
                yield return null;
            }
            if (!any) yield break;

            var center = (x0 + x1) * 0.5f;
            var ranked = new List<(int A, int M, int Hits, float Score)>();
            for (var a = 0; a < angles; a++)
            for (var m = 0; m < mags; m++)
            {
                if (!ok[a, m]) continue;
                var mag = max - magStep * m;
                var hits = 0;
                foreach (var da in AngleOffsets)
                foreach (var dl in LengthOffsets)
                {
                    var na = a + Mathf.RoundToInt(da * HandAngleError / angleStep);
                    var nmag = Mathf.Min(mag * (1f + dl * HandLengthError), max);
                    var nm = Mathf.RoundToInt((max - nmag) / magStep);
                    if (na >= 0 && na < angles && nm >= 0 && nm < mags && nmag >= min - 1e-4f && ok[na, nm]) hits++;
                }
                var o = outcomes[a, m];
                ranked.Add((a, m, hits, -Mathf.Abs(o.LandX - center) - 0.05f * o.LandTime));
            }
            ranked.Sort((p, q) => p.Hits != q.Hits ? q.Hits.CompareTo(p.Hits) : q.Score.CompareTo(p.Score));

            var full = AngleOffsets.Length * LengthOffsets.Length;
            var pick = ranked[0];
            var robust = pick.Hits == full;
            if (!coarse && robust)
            {
                robust = false;
                for (var i = 0; i < ranked.Count && i < 16 && ranked[i].Hits == full; i++)
                {
                    var r = ranked[i];
                    var survives = SurvivesHandError(world, feet, Dir(r.A, angleStep) * (max - magStep * r.M), Accept);
                    yield return null;
                    if (!survives) continue;
                    pick = r;
                    robust = true;
                    break;
                }
            }
            result.Found = true;
            result.Drag = Dir(pick.A, angleStep) * (max - magStep * pick.M);
            result.Landing = outcomes[pick.A, pick.M];
            result.Robust = robust;
        }

        private static Vector2 Dir(int index, float step)
        {
            var rad = (3f + index * step) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        }

        public static bool TryPlanHop(PlannerWorld world, Vector2 feet, int surface, float x0, float x1, float maxApexFeet,
            float freezeRiseSpeed, float freezeMinFeetY, out Vector2 hop)
        {
            var plan = new HopPlan();
            Drain(PlanHop(world, feet, surface, x0, x1, maxApexFeet, freezeRiseSpeed, freezeMinFeetY, plan));
            hop = plan.Hop;
            return plan.Found;
        }

        public static IEnumerator PlanHop(PlannerWorld world, Vector2 feet, int surface, float x0, float x1, float maxApexFeet,
            float freezeRiseSpeed, float freezeMinFeetY, HopPlan result)
        {
            result.Found = false;
            result.Hop = Vector2.zero;
            if (surface < 0) yield break;
            var hop = Vector2.zero;
            var shot = new AirShotPlan();
            var ph = world.Physics;
            var center = (x0 + x1) * 0.5f;
            var side = center < feet.x ? 1f : -1f;
            var bestRobust = -1;
            var bestScore = float.NegativeInfinity;
            foreach (var tilt in HopTilts)
            foreach (var length in HopLengths)
            {
                var rad = (90f + side * tilt) * Mathf.Deg2Rad;
                var candidate = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * (ph.MaxDrag * length);
                var robustPoints = 0;
                var score = float.NaN;
                var reachable = true;
                foreach (var d in Corners(candidate, ph.MaxDrag))
                {
                    var f = TutorialLaunchPlanner.SimulateToFreeze(world, feet, d, freezeRiseSpeed, freezeMinFeetY);
                    shot.Found = false;
                    if (f.Stopped && f.StopFeet.y <= maxApexFeet)
                    {
                        var steps = PlanAirShot(world, f.StopFeet, surface, x0, x1, maxApexFeet, true, shot);
                        while (steps.MoveNext()) yield return null;
                    }
                    if (!shot.Found)
                    {
                        reachable = false;
                        break;
                    }
                    if (shot.Robust) robustPoints++;
                    if (float.IsNaN(score)) score = -Mathf.Abs(shot.Landing.LandX - center) + tilt * 0.01f;
                }
                if (!reachable) continue;
                if (robustPoints < bestRobust || robustPoints == bestRobust && score <= bestScore) continue;
                bestRobust = robustPoints;
                bestScore = score;
                hop = candidate;
            }
            result.Found = bestRobust >= 0;
            result.Hop = hop;
        }

        private static IEnumerable<Vector2> Corners(Vector2 drag, float maxDrag)
        {
            yield return drag;
            var angle = Mathf.Atan2(drag.y, drag.x) * Mathf.Rad2Deg;
            foreach (var da in new[] { -HandAngleError, HandAngleError })
            foreach (var dl in new[] { -HandLengthError, HandLengthError })
            {
                var a = (angle + da) * Mathf.Deg2Rad;
                yield return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Mathf.Min(drag.magnitude * (1f + dl), maxDrag);
            }
        }
    }
}
