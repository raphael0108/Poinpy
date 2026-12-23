using System;
using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
    public sealed class PlannerPhysics
    {
        public float Gravity = 9.81f;
        public float MinDrag = 0.3f;
        public float MaxDrag = 3f;
        public float MinHeight = 1.5f;
        public float MaxHeight = 7f;
        public float BounceFactor = 0.6f;
        public float HalfWidth = 0.5f;
        public float BodyCenter = 0.6f;
        public float WallMin = -5f;
        public float WallMax = 5f;
        public float LandInset = 0.1f;

        public static PlannerPhysics From(GameBalance b, float gravityY)
        {
            var p = new PlannerPhysics { Gravity = Mathf.Abs(gravityY) };
            if (b == null) return p;
            p.MinDrag = b.minDragDistance;
            p.MaxDrag = b.maxDragDistance;
            p.MinHeight = b.minLaunchHeight;
            p.MaxHeight = b.maxLaunchHeight;
            p.BounceFactor = b.wallBounceFactor;
            p.Gravity = Mathf.Abs(gravityY) * b.playerGravityScale;
            return p;
        }

        public Vector2 LaunchVelocity(Vector2 drag, float heightBonus = 0f)
        {
            if (drag.sqrMagnitude < 1e-6f) return Vector2.zero;
            var mag = Mathf.Min(drag.magnitude, MaxDrag);
            var speed = LaunchMath.SpeedForDrag(mag, MinDrag, MaxDrag, MinHeight, MaxHeight + heightBonus, Gravity);
            return drag.normalized * speed;
        }
    }

    public readonly struct PlannerSurface
    {
        public readonly float S;
        public readonly float X0;
        public readonly float X1;

        public PlannerSurface(float s, float x0, float x1)
        {
            S = s;
            X0 = x0;
            X1 = x1;
        }
    }

    public sealed class PlannerMovingSurface
    {
        public float S;
        public float HalfWidth;
        public Func<float, float> CenterX;
    }

    public sealed class PlannerWorld
    {
        public PlannerPhysics Physics = new PlannerPhysics();
        public readonly List<PlannerSurface> Surfaces = new List<PlannerSurface>();
        public readonly List<Vector2> Pickups = new List<Vector2>();
        public float PickupRadius = 0.55f;
        public readonly List<Rect> Avoid = new List<Rect>();
        public PlannerMovingSurface Moving;
        public float HeightBonus;
    }

    public struct PlannerOutcome
    {
        public bool Landed;
        public int Surface;
        public float LandX;
        public float LandTime;
        public int Bounces;
        public int Collected;
        public Vector2 Apex;
        public bool HitAvoid;
        public bool Stopped;
        public Vector2 StopFeet;
    }

    public static class TutorialLaunchPlanner
    {
        private const float Dt = 0.01f;
        public const float StepSeconds = Dt;
        private const float MaxTime = 4f;
        private const float WallContact = 0.05f;

        public static PlannerOutcome Simulate(PlannerWorld world, Vector2 feet, Vector2 drag) =>
            Simulate(world, feet, world.Physics.LaunchVelocity(drag, world.HeightBonus), float.NaN, float.NegativeInfinity, null);

        public static PlannerOutcome SimulateToFreeze(PlannerWorld world, Vector2 feet, Vector2 drag, float maxRiseSpeed, float minFeetY) =>
            Simulate(world, feet, world.Physics.LaunchVelocity(drag, world.HeightBonus), maxRiseSpeed, minFeetY, null);

        public static PlannerOutcome Fly(PlannerWorld world, Vector2 feet, Vector2 velocity, Func<Vector2, Vector2, bool> keepGoing) =>
            Simulate(world, feet, velocity, float.NaN, float.NegativeInfinity, keepGoing);

        private static PlannerOutcome Simulate(PlannerWorld world, Vector2 feet, Vector2 velocity, float stopRiseSpeed, float stopMinFeetY,
            Func<Vector2, Vector2, bool> keepGoing)
        {
            var ph = world.Physics;
            var v = velocity;
            var pos = new Vector2(feet.x, feet.y + ph.BodyCenter);
            var o = new PlannerOutcome { Surface = -1, Apex = pos };
            var collectedMask = 0L;
            var lo = ph.WallMin + ph.HalfWidth;
            var hi = ph.WallMax - ph.HalfWidth;
            var apexSet = false;
            var touchLo = pos.x <= lo + WallContact;
            var touchHi = pos.x >= hi - WallContact;

            for (var t = 0f; t < MaxTime; t += Dt)
            {
                var prevFeetY = pos.y - ph.BodyCenter;
                var prevVy = v.y;
                pos.x += v.x * Dt;
                pos.y += v.y * Dt - 0.5f * ph.Gravity * Dt * Dt;
                v.y -= ph.Gravity * Dt;

                if (pos.x < lo && v.x < 0f || pos.x > hi && v.x > 0f)
                {
                    var stuck = pos.x < lo ? touchLo : touchHi;
                    pos.x = Mathf.Clamp(pos.x, lo, hi);
                    if (stuck) v.x = 0f;
                    else
                    {
                        v.x = -v.x * ph.BounceFactor;
                        o.Bounces++;
                    }
                }
                if (pos.x > lo + WallContact) touchLo = false;
                if (pos.x < hi - WallContact) touchHi = false;

                if (!apexSet && prevVy > 0f && v.y <= 0f)
                {
                    o.Apex = pos;
                    apexSet = true;
                }

                for (var i = 0; i < world.Pickups.Count && i < 62; i++)
                {
                    if ((collectedMask & (1L << i)) != 0) continue;
                    if ((world.Pickups[i] - pos).sqrMagnitude <= world.PickupRadius * world.PickupRadius) collectedMask |= 1L << i;
                }
                foreach (var r in world.Avoid)
                    if (r.Contains(pos)) o.HitAvoid = true;

                var feetY = pos.y - ph.BodyCenter;
                if (keepGoing != null && !keepGoing(new Vector2(pos.x, feetY), v))
                {
                    o.Stopped = true;
                    o.StopFeet = new Vector2(pos.x, feetY);
                    o.LandTime = t + Dt;
                    o.Collected = CountBits(collectedMask);
                    return o;
                }
                if (!float.IsNaN(stopRiseSpeed) && v.y <= stopRiseSpeed && feetY >= stopMinFeetY)
                {
                    o.Stopped = true;
                    o.StopFeet = new Vector2(pos.x, feetY);
                    o.LandTime = t + Dt;
                    o.Collected = CountBits(collectedMask);
                    return o;
                }
                if (v.y >= 0f) continue;

                if (world.Moving != null && prevFeetY >= world.Moving.S && feetY < world.Moving.S
                    && Mathf.Abs(pos.x - world.Moving.CenterX(t + Dt)) <= world.Moving.HalfWidth)
                {
                    Land(ref o, -2, pos.x, t + Dt, collectedMask);
                    return o;
                }

                for (var i = 0; i < world.Surfaces.Count; i++)
                {
                    var s = world.Surfaces[i];
                    if (prevFeetY < s.S - 0.001f || feetY >= s.S) continue;
                    if (pos.x < s.X0 + ph.LandInset || pos.x > s.X1 - ph.LandInset) continue;
                    Land(ref o, i, pos.x, t + Dt, collectedMask);
                    return o;
                }
            }
            o.Collected = CountBits(collectedMask);
            return o;
        }

        private static void Land(ref PlannerOutcome o, int surface, float x, float time, long mask)
        {
            o.Landed = true;
            o.Surface = surface;
            o.LandX = x;
            o.LandTime = time;
            o.Collected = CountBits(mask);
        }

        private static int CountBits(long m)
        {
            var n = 0;
            for (; m != 0; m &= m - 1) n++;
            return n;
        }

        public static PlannerWorld FromLayout(StageLayout layout, PlannerPhysics physics)
        {
            var world = new PlannerWorld { Physics = physics };
            var startY = layout.StartY;
            var tops = new SortedDictionary<int, List<int>>();
            foreach (var cell in layout.Ground)
            {
                if (layout.IsGround(new Vector2Int(cell.X, cell.Y + 1))) continue;
                if (!tops.TryGetValue(cell.Y + 1, out var xs)) tops[cell.Y + 1] = xs = new List<int>();
                xs.Add(cell.X);
            }
            foreach (var pair in tops)
            {
                pair.Value.Sort();
                var runStart = pair.Value[0];
                var prev = runStart;
                for (var i = 1; i <= pair.Value.Count; i++)
                {
                    if (i < pair.Value.Count && pair.Value[i] == prev + 1)
                    {
                        prev = pair.Value[i];
                        continue;
                    }
                    world.Surfaces.Add(new PlannerSurface(pair.Key - startY, runStart, prev + 1));
                    if (i < pair.Value.Count) runStart = prev = pair.Value[i];
                }
            }

            foreach (var spawn in layout.Spawns)
            {
                var p = new Vector2(spawn.Position.x, spawn.Position.y - startY);
                switch (spawn.Kind)
                {
                    case SpawnKind.Fruit:
                    case SpawnKind.Coin:
                        world.Pickups.Add(p);
                        break;
                    case SpawnKind.StaticHazard:
                        world.Avoid.Add(new Rect(p.x - 1f, p.y - 0.3f, 2f, 2f));
                        break;
                    case SpawnKind.MovingHazard:
                        world.Avoid.Add(new Rect(p.x - spawn.Travel.x - 1f, p.y - 0.3f, spawn.Travel.x * 2f + 2f, 2f));
                        break;
                }
            }
            return world;
        }

        public static float Margin(float x, float x0, float x1) => Mathf.Min(x - x0, x1 - x);

        public static bool TryPlan(PlannerWorld world, Vector2 feet, Func<PlannerOutcome, bool> accept,
            Func<PlannerOutcome, float> score, out Vector2 bestDrag, out PlannerOutcome best)
        {
            bestDrag = Vector2.zero;
            best = default;
            var bestScore = float.NegativeInfinity;
            var found = false;
            var min = world.Physics.MinDrag + 0.05f;
            var max = world.Physics.MaxDrag;

            for (var angle = 3f; angle <= 177f; angle += 1f)
            {
                var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                for (var mag = max; mag >= min - 1e-4f; mag -= 0.1f)
                {
                    var drag = dir * mag;
                    var o = Simulate(world, feet, drag);
                    if (!accept(o)) continue;
                    var s = score(o);
                    if (s <= bestScore) continue;
                    bestScore = s;
                    bestDrag = drag;
                    best = o;
                    found = true;
                }
            }
            return found;
        }

        public static Vector2 DemoDrag(PlannerWorld world, Vector2 feet, int surface, float x0, float x1, int minBounces = 0)
        {
            var found = TryPlanRobust(world, feet, o => DemoLands(o, surface, x0, x1, minBounces),
                o => Margin(o.LandX, x0, x1) - 0.05f * o.LandTime, out var drag, out _, out _);
            return found ? drag : Vector2.zero;
        }

        public const float StepAwayDistance = 1.5f;

        public static Vector2 StepAwayFromWall(PlannerWorld world, Vector2 feet)
        {
            var surface = -1;
            for (var i = 0; i < world.Surfaces.Count; i++)
            {
                var s = world.Surfaces[i];
                if (Mathf.Abs(s.S - feet.y) < 0.3f && feet.x >= s.X0 - 0.5f && feet.x <= s.X1 + 0.5f) surface = i;
            }
            if (surface < 0) return Vector2.zero;
            var ph = world.Physics;
            var lo = ph.WallMin + ph.HalfWidth + StepAwayDistance;
            var hi = ph.WallMax - ph.HalfWidth - StepAwayDistance;
            var x0 = world.Surfaces[surface].X0 + 0.3f;
            var x1 = world.Surfaces[surface].X1 - 0.3f;
            var lowX = Mathf.Max(x0, lo);
            var highX = Mathf.Min(x1, hi);
            var aim = feet.x < (ph.WallMin + ph.WallMax) * 0.5f ? lowX + 0.5f : highX - 0.5f;
            var found = TryPlanRobust(world, feet,
                o => DemoLands(o, surface, lowX, highX, 0),
                o => -Mathf.Abs(o.LandX - aim) * 2f - Mathf.Abs(o.LandX - feet.x) / Mathf.Max(0.1f, o.LandTime), out var drag, out _, out _);
            return found ? drag : Vector2.zero;
        }

        public static bool DemoLands(PlannerOutcome o, int surface, float x0, float x1, int minBounces) =>
            o.Landed && o.Surface == surface && o.LandX >= x0 && o.LandX <= x1 && !o.HitAvoid && o.Bounces >= minBounces;

        public const int RobustAngleSteps = 4;
        public const int RobustMagSteps = 2;

        public static bool TryPlanRobust(PlannerWorld world, Vector2 feet, Func<PlannerOutcome, bool> accept,
            Func<PlannerOutcome, float> score, out Vector2 bestDrag, out PlannerOutcome best, out float robustness)
        {
            bestDrag = Vector2.zero;
            best = default;
            robustness = 0f;
            var min = world.Physics.MinDrag + 0.05f;
            var max = world.Physics.MaxDrag;
            const int angles = 175;
            var mags = Mathf.FloorToInt((max - min + 1e-4f) / 0.1f) + 1;
            var ok = new bool[angles, mags];
            var outcomes = new PlannerOutcome[angles, mags];
            var any = false;
            for (var a = 0; a < angles; a++)
            {
                var dir = Dir(a);
                for (var m = 0; m < mags; m++)
                {
                    var o = Simulate(world, feet, dir * (max - 0.1f * m));
                    outcomes[a, m] = o;
                    ok[a, m] = accept(o);
                    any |= ok[a, m];
                }
            }
            if (!any) return false;

            var total = (2 * RobustAngleSteps + 1) * (2 * RobustMagSteps + 1);
            var bestHits = -1;
            var bestScore = float.NegativeInfinity;
            for (var a = 0; a < angles; a++)
            for (var m = 0; m < mags; m++)
            {
                if (!ok[a, m]) continue;
                var hits = 0;
                for (var da = -RobustAngleSteps; da <= RobustAngleSteps; da++)
                for (var dm = -RobustMagSteps; dm <= RobustMagSteps; dm++)
                {
                    var na = a + da;
                    var nm = m + dm;
                    if (na >= 0 && na < angles && nm >= 0 && nm < mags && ok[na, nm]) hits++;
                }
                var s = score(outcomes[a, m]);
                if (hits < bestHits || hits == bestHits && s <= bestScore) continue;
                bestHits = hits;
                bestScore = s;
                bestDrag = Dir(a) * (max - 0.1f * m);
                best = outcomes[a, m];
            }
            robustness = (float)bestHits / total;
            return true;
        }

        private static Vector2 Dir(int angleIndex)
        {
            var angle = (3f + angleIndex) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }
    }
}
