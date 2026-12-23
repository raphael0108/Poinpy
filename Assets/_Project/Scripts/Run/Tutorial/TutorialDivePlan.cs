using System;
using System.Collections.Generic;
using UnityEngine;

namespace Poinpy.Run
{
    public readonly struct DiveWindow
    {
        public readonly float X0;
        public readonly float X1;
        public readonly float MinFeetY;
        public readonly float MaxRise;

        public DiveWindow(float x0, float x1, float minFeetY, float maxRise)
        {
            X0 = x0;
            X1 = x1;
            MinFeetY = minFeetY;
            MaxRise = maxRise;
        }

        public bool Contains(Vector2 feet) => feet.x >= X0 && feet.x <= X1 && feet.y >= MinFeetY;
    }

    public struct DiveTrace
    {
        public bool Entered;
        public float Seconds;
        public Vector2 EnterFeet;
        public Vector2 Apex;
    }

    public enum DiveLaunchKind
    {
        None,
        StraightUp,
        Shot,
        Step,
        Fallback,
    }

    public readonly struct DiveLaunch
    {
        public readonly DiveLaunchKind Kind;
        public readonly Vector2 Drag;
        public readonly bool Robust;

        public DiveLaunch(DiveLaunchKind kind, Vector2 drag, bool robust)
        {
            Kind = kind;
            Drag = drag;
            Robust = robust;
        }
    }

    public sealed class DiveCourse
    {
        public PlannerWorld World;
        public DiveWindow Window;
        public float MinSeconds;
        public TutorialChunkLibrary.Platform Start;
        public TutorialChunkLibrary.Platform Goal;
        public int StartSurface = -1;
        public bool HasStepRange;
        public float StepX0;
        public float StepX1;
    }

    public static class TutorialDivePlanner
    {
        public const float EdgeInset = 0.15f;
        public const float Clearance = 0.15f;
        public const float WindowMargin = 1f;
        public const float StepEdgeInset = 0.1f;
        public const float StepScan = 0.1f;
        public const float OnSurfaceTolerance = 0.3f;
        public const float AngleStep = 2f;
        public const float MagStep = 0.1f;
        private const int VerifyCandidates = 48;
        private const int GridSlack = 4;

        public static DiveWindow Window(TutorialChunkLibrary.Platform goal, float maxRise) =>
            new DiveWindow(goal.MinX + EdgeInset, goal.MaxX - EdgeInset, goal.S + Clearance, maxRise);

        public static float MinWindowSeconds(float ringRealSeconds, float goalTimeScale) => ringRealSeconds * goalTimeScale * WindowMargin;

        public static DiveCourse Course(PlannerWorld world, TutorialChunkLibrary.Platform start, TutorialChunkLibrary.Platform goal,
            float maxRise, float minSeconds)
        {
            var course = new DiveCourse
            {
                World = world,
                Window = Window(goal, maxRise),
                MinSeconds = minSeconds,
                Start = start,
                Goal = goal,
                StartSurface = TutorialAirLaunchPlanner.SurfaceIndex(world, start),
            };
            FindStepRange(course);
            return course;
        }

        public static DiveTrace Trace(PlannerWorld world, Vector2 feet, Vector2 velocity, DiveWindow w)
        {
            var trace = new DiveTrace { Apex = feet };
            var inside = false;
            TutorialLaunchPlanner.Fly(world, feet, velocity, (f, v) =>
            {
                if (f.y > trace.Apex.y) trace.Apex = f;
                if (inside)
                {
                    if (!w.Contains(f)) return false;
                    trace.Seconds += TutorialLaunchPlanner.StepSeconds;
                    return true;
                }
                if (v.y < 0f && f.y < w.MinFeetY) return false;
                if (v.y > w.MaxRise || !w.Contains(f)) return true;
                inside = trace.Entered = true;
                trace.EnterFeet = f;
                trace.Seconds += TutorialLaunchPlanner.StepSeconds;
                return true;
            });
            return trace;
        }

        public static DiveTrace TraceDrag(DiveCourse c, Vector2 feet, Vector2 drag) =>
            Trace(c.World, feet, c.World.Physics.LaunchVelocity(drag, c.World.HeightBonus), c.Window);

        public static bool ApexOverGoal(DiveCourse c, DiveTrace t) =>
            t.Apex.x >= c.Window.X0 && t.Apex.x <= c.Window.X1 && t.Apex.y >= c.Window.MinFeetY;

        public static bool Reaches(DiveCourse c, Vector2 feet, Vector2 drag)
        {
            var t = TraceDrag(c, feet, drag);
            return t.Entered && t.Seconds >= c.MinSeconds;
        }

        public static bool OnGoal(DiveCourse c, Vector2 feet) => OnPlatform(c.Goal, feet, c.World.Physics.HalfWidth);

        public static bool OnStart(DiveCourse c, Vector2 feet) => OnPlatform(c.Start, feet, c.World.Physics.HalfWidth);

        private static bool OnPlatform(TutorialChunkLibrary.Platform p, Vector2 feet, float halfWidth) =>
            Mathf.Abs(feet.y - p.S) < OnSurfaceTolerance && feet.x >= p.MinX - halfWidth && feet.x <= p.MaxX + halfWidth;

        public static DiveLaunch PlanLaunch(DiveCourse c, Vector2 feet)
        {
            var up = new Vector2(0f, c.World.Physics.MaxDrag);
            if (OnGoal(c, feet) && Reaches(c, feet, up)) return new DiveLaunch(DiveLaunchKind.StraightUp, up, true);
            var hasShot = TryPlanShot(c, feet, out var shot, out var robust);
            if (hasShot && robust) return new DiveLaunch(DiveLaunchKind.Shot, shot, true);
            if (OnStart(c, feet) && !InStepRange(c, feet.x) && TryPlanStep(c, feet, out var step))
                return new DiveLaunch(DiveLaunchKind.Step, step, true);
            if (hasShot) return new DiveLaunch(DiveLaunchKind.Shot, shot, false);
            return new DiveLaunch(DiveLaunchKind.Fallback, up, false);
        }

        public static bool TryPlanShot(DiveCourse c, Vector2 feet, out Vector2 drag, out bool robust) =>
            PickRobust(c.World, d =>
            {
                var t = TraceDrag(c, feet, d);
                var ok = t.Entered && t.Seconds >= c.MinSeconds;
                var score = ok && ApexOverGoal(c, t) ? t.Seconds - 0.001f * Mathf.Abs(Vector2.Angle(Vector2.up, d)) : float.NaN;
                return (ok, score, t.Seconds);
            }, out drag, out robust);

        public static bool InStepRange(DiveCourse c, float x) => c.HasStepRange && x >= c.StepX0 && x <= c.StepX1;

        public static bool StepStaysOnStart(DiveCourse c, PlannerOutcome o) =>
            o.Landed && o.Surface == c.StartSurface && o.LandX <= c.Start.MaxX - StepEdgeInset && !o.HitAvoid;

        public static bool TryPlanStep(DiveCourse c, Vector2 feet, out Vector2 drag)
        {
            drag = Vector2.zero;
            if (!c.HasStepRange || c.StartSurface < 0) return false;
            var mid = (c.StepX0 + c.StepX1) * 0.5f;
            var found = PickRobust(c.World, d =>
            {
                var o = TutorialLaunchPlanner.Simulate(c.World, feet, d);
                if (!StepStaysOnStart(c, o)) return (false, float.NaN, 0f);
                var into = InStepRange(c, o.LandX);
                return (true, into ? -Mathf.Abs(o.LandX - mid) - 0.1f * o.LandTime : float.NaN, into ? 1f : 0f);
            }, out drag, out var robust);
            return found && robust;
        }

        private static void FindStepRange(DiveCourse c)
        {
            c.HasStepRange = false;
            if (c.StartSurface < 0) return;
            var hi = float.NaN;
            var lo = float.NaN;
            for (var x = c.Start.MaxX - StepEdgeInset; x >= c.Start.MinX + StepEdgeInset; x -= StepScan)
            {
                var robust = TryPlanShot(c, new Vector2(x, c.Start.S), out _, out var r) && r;
                if (!robust)
                {
                    if (!float.IsNaN(hi)) break;
                    continue;
                }
                if (float.IsNaN(hi)) hi = x;
                lo = x;
            }
            if (float.IsNaN(hi)) return;
            c.HasStepRange = true;
            c.StepX0 = Mathf.Min(hi, lo + StepScan * 0.5f);
            c.StepX1 = hi;
        }

        private static bool PickRobust(PlannerWorld world, Func<Vector2, (bool Ok, float Score, float Margin)> eval, out Vector2 drag, out bool robust)
        {
            drag = Vector2.zero;
            robust = false;
            var ph = world.Physics;
            var min = ph.MinDrag + 0.05f;
            var max = ph.MaxDrag;
            var angles = Mathf.FloorToInt(174f / AngleStep) + 1;
            var mags = Mathf.FloorToInt((max - min + 1e-4f) / MagStep) + 1;
            var ok = new bool[angles, mags];
            var scores = new float[angles, mags];
            var margins = new float[angles, mags];
            var any = false;
            for (var a = 0; a < angles; a++)
            for (var m = 0; m < mags; m++)
            {
                var (good, score, margin) = eval(Dir(a) * (max - MagStep * m));
                ok[a, m] = good;
                scores[a, m] = score;
                margins[a, m] = good ? margin : float.NegativeInfinity;
                any |= !float.IsNaN(score);
            }
            if (!any) return false;

            var ranked = new List<(int A, int M, int Hits, float Worst, float Score)>();
            for (var a = 0; a < angles; a++)
            for (var m = 0; m < mags; m++)
            {
                if (float.IsNaN(scores[a, m])) continue;
                var mag = max - MagStep * m;
                var hits = 0;
                var worst = float.PositiveInfinity;
                foreach (var da in TutorialAirLaunchPlanner.AngleOffsets)
                foreach (var dl in TutorialAirLaunchPlanner.LengthOffsets)
                {
                    var na = a + Mathf.RoundToInt(da * TutorialAirLaunchPlanner.HandAngleError / AngleStep);
                    var nmag = Mathf.Min(mag * (1f + dl * TutorialAirLaunchPlanner.HandLengthError), max);
                    var nm = Mathf.RoundToInt((max - nmag) / MagStep);
                    var inside = na >= 0 && na < angles && nm >= 0 && nm < mags && nmag >= min - 1e-4f;
                    if (inside && ok[na, nm]) hits++;
                    worst = Mathf.Min(worst, inside ? margins[na, nm] : float.NegativeInfinity);
                }
                ranked.Add((a, m, hits, worst, scores[a, m]));
            }
            ranked.Sort((p, q) => p.Hits != q.Hits ? q.Hits.CompareTo(p.Hits)
                : p.Worst != q.Worst ? q.Worst.CompareTo(p.Worst) : q.Score.CompareTo(p.Score));

            var full = TutorialAirLaunchPlanner.AngleOffsets.Length * TutorialAirLaunchPlanner.LengthOffsets.Length;
            var pick = ranked[0];
            var best = (Worst: float.NegativeInfinity, Mean: float.NegativeInfinity);
            for (var i = 0; i < ranked.Count && i < VerifyCandidates && ranked[i].Hits >= full - GridSlack; i++)
            {
                var r = ranked[i];
                var m = HandErrorMargins(world, Dir(r.A) * (max - MagStep * r.M), eval);
                if (float.IsNegativeInfinity(m.Worst)) continue;
                if (robust && (m.Worst < best.Worst || m.Worst == best.Worst && (m.Mean < best.Mean || m.Mean == best.Mean && r.Score <= pick.Score))) continue;
                best = m;
                pick = r;
                robust = true;
            }
            drag = Dir(pick.A) * (max - MagStep * pick.M);
            return true;
        }

        private static (float Worst, float Mean) HandErrorMargins(PlannerWorld world, Vector2 drag,
            Func<Vector2, (bool Ok, float Score, float Margin)> eval)
        {
            var ph = world.Physics;
            var fail = (float.NegativeInfinity, float.NegativeInfinity);
            if (drag.magnitude * (1f - TutorialAirLaunchPlanner.HandLengthError) < ph.MinDrag + 0.05f) return fail;
            var worst = float.PositiveInfinity;
            var sum = 0f;
            var n = 0;
            foreach (var d in TutorialAirLaunchPlanner.HandErrors(drag, ph.MaxDrag))
            {
                var (ok, _, margin) = eval(d);
                if (!ok) return fail;
                worst = Mathf.Min(worst, margin);
                sum += margin;
                n++;
            }
            return (worst, sum / Mathf.Max(1, n));
        }

        private static Vector2 Dir(int index)
        {
            var rad = (3f + index * AngleStep) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        }
    }
}
