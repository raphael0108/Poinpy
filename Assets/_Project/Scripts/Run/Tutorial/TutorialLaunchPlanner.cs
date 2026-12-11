using System;
using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>Hằng số vật lý dùng để mô phỏng đường bay (chép từ <see cref="GameBalance"/> + kích thước player).</summary>
    public sealed class PlannerPhysics
    {
        public float Gravity = 9.81f;
        public float MinDrag = 0.3f;
        public float MaxDrag = 3f;
        public float MinHeight = 1.5f;
        public float MaxHeight = 7f;
        public float BounceFactor = 0.6f;
        public float HalfWidth = 0.5f;
        /// <summary>Tâm thân cao hơn chân bao nhiêu (tâm collider − đáy collider).</summary>
        public float BodyCenter = 0.6f;
        public float WallMin = -5f;
        public float WallMax = 5f;
        /// <summary>Chân phải nằm cách mép bục ≥ giá trị này mới tính là đáp được (an toàn cho capsule).</summary>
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

    /// <summary>Mặt đáp một chiều: chân hạ xuống cắt <see cref="S"/> trong [X0, X1] thì đáp.</summary>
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

    /// <summary>Mặt đáp di động (đầu quái): độ cao cố định, tâm x thay đổi theo thời gian bay.</summary>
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
        /// <summary>Hộp nguy hiểm (thế giới): đường bay của tâm thân chạm vào = loại.</summary>
        public readonly List<Rect> Avoid = new List<Rect>();
        public PlannerMovingSurface Moving;
        public float HeightBonus;
    }

    /// <summary>Kết quả mô phỏng một cú phóng.</summary>
    public struct PlannerOutcome
    {
        public bool Landed;
        /// <summary>Chỉ số trong <see cref="PlannerWorld.Surfaces"/>; −2 = mặt đáp di động; −1 = không đáp.</summary>
        public int Surface;
        public float LandX;
        public float LandTime;
        public int Bounces;
        public int Collected;
        public Vector2 Apex;
        public bool HitAvoid;
    }

    /// <summary>
    /// Mô phỏng đạn đạo thuần (không Unity physics) để chọn vector kéo: dùng cho gợi ý hướng kéo mẫu của tutorial (TUT_Drag)
    /// và bot kiểm thử. Sai số so với vật lý thật nhỏ (capsule, dt cố định) nên luôn đo biên đáp (<see cref="Margin"/>).
    /// </summary>
    public static class TutorialLaunchPlanner
    {
        private const float Dt = 0.01f;
        private const float MaxTime = 4f;

        public static PlannerOutcome Simulate(PlannerWorld world, Vector2 feet, Vector2 drag)
        {
            var ph = world.Physics;
            var v = ph.LaunchVelocity(drag, world.HeightBonus);
            var pos = new Vector2(feet.x, feet.y + ph.BodyCenter);
            var o = new PlannerOutcome { Surface = -1, Apex = pos };
            var collectedMask = 0L;
            var lo = ph.WallMin + ph.HalfWidth;
            var hi = ph.WallMax - ph.HalfWidth;
            var apexSet = false;

            for (var t = 0f; t < MaxTime; t += Dt)
            {
                var prevFeetY = pos.y - ph.BodyCenter;
                var prevVy = v.y;
                pos.x += v.x * Dt;
                pos.y += v.y * Dt - 0.5f * ph.Gravity * Dt * Dt;
                v.y -= ph.Gravity * Dt;

                if (pos.x < lo && v.x < 0f || pos.x > hi && v.x > 0f)
                {
                    pos.x = Mathf.Clamp(pos.x, lo, hi);
                    v.x = -v.x * ph.BounceFactor;
                    o.Bounces++;
                }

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

                if (v.y >= 0f) continue;
                var feetY = pos.y - ph.BodyCenter;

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

        /// <summary>Thế giới mô phỏng từ <see cref="StageLayout"/> (toạ độ tương đối so với sàn xuất phát, như sau khi StageBuilder dịch ải).</summary>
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

        /// <summary>Khoảng cách từ điểm đáp tới mép gần nhất của đoạn [x0, x1] (âm = ngoài).</summary>
        public static float Margin(float x, float x0, float x1) => Mathf.Min(x - x0, x1 - x);

        /// <summary>
        /// Tìm vector kéo tốt nhất (điểm cao nhất) trong lưới góc × độ kéo thoả <paramref name="accept"/>.
        /// </summary>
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

        /// <summary>Vector kéo mẫu (units) để đáp vào đoạn [x0, x1] của mặt đáp <paramref name="surface"/> từ <paramref name="feet"/>; zero nếu không có.</summary>
        public static Vector2 DemoDrag(PlannerWorld world, Vector2 feet, int surface, float x0, float x1)
        {
            var found = TryPlan(world, feet,
                o => o.Landed && o.Surface == surface && o.LandX >= x0 && o.LandX <= x1 && !o.HitAvoid,
                o => Margin(o.LandX, x0, x1) - 0.05f * o.LandTime,
                out var drag, out _);
            return found ? drag : Vector2.zero;
        }
    }
}
