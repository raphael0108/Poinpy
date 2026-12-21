using System;
using System.Collections;
using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEngine;
using static Poinpy.Run.TutorialChunkLibrary;

namespace Poinpy.Tests.PlayMode
{
    public class TutorialBot
    {
        public const int MaxAttemptsPerStep = 30;
        private const float StompTolerance = 0.2f;
        private const float AimHoldSeconds = 0.3f;

        private readonly TutorialDirector director;
        private readonly PlayerLife life;
        private readonly PlayerLauncher launcher;
        private readonly PlayerGroundSensor sensor;
        private readonly Rigidbody2D rb;
        private readonly Collider2D body;
        private readonly PlannerPhysics physics;
        private readonly PlannerWorld baseWorld;
        private readonly Dictionary<TutorialStepId, int> attempts = new Dictionary<TutorialStepId, int>();

        public ScriptedPointerSource Source { get; } = new ScriptedPointerSource();
        public List<TutorialStepId> Visited { get; } = new List<TutorialStepId>();
        public string Failure { get; private set; }
        public int Launches { get; private set; }

        public TutorialStepId? StopAt;
        public Platform? StopOn;
        public bool FlyPastHazard;
        public int ChargesFailures;
        private int chargesFailed;
        public int FreezeFollowed { get; private set; }

        public int AttemptsAt(TutorialStepId id) => attempts.TryGetValue(id, out var n) ? n : 0;

        public IEnumerator FollowDemoHand()
        {
            var gesture = director.Overlay.Gesture;
            if (!gesture.IsDrag) yield break;
            var start = new Vector2(gesture.From.x * Screen.width, gesture.From.y * Screen.height);
            var end = new Vector2(gesture.To.x * Screen.width, gesture.To.y * Screen.height);
            Source.Press(start);
            Source.MoveTo(Vector2.Lerp(start, end, 0.5f));
            yield return WaitSeconds(AimHoldSeconds);
            Source.MoveTo(end);
            yield return null;
            yield return null;
            Source.Release();
            yield return null;
            Launches++;
        }

        public IEnumerator LaunchWithoutBounce(Platform target)
        {
            yield return Settle();
            if (!Ready) yield break;
            yield return Launch(() =>
            {
                var world = LiveWorld();
                var surface = SurfaceIndex(world, target);
                if (!TutorialLaunchPlanner.TryPlan(world, Feet,
                        o => o.Landed && o.Surface == surface && o.Bounces == 0 && o.LandX >= target.MinX + 0.8f && o.LandX <= target.MaxX - 0.8f,
                        o => TutorialLaunchPlanner.Margin(o.LandX, target.MinX, target.MaxX), out var drag, out _))
                    return null;
                return drag;
            });
            yield return Settle();
        }

        public TutorialBot(TutorialDirector director)
        {
            this.director = director;
            life = director.Life;
            launcher = director.Launcher;
            sensor = life.GetComponent<PlayerGroundSensor>();
            rb = life.GetComponent<Rigidbody2D>();
            body = life.GetComponent<Collider2D>();
            physics = PlannerPhysics.From(GameContext.Balance, Physics2D.gravity.y);
            physics.BodyCenter = body.bounds.center.y - body.bounds.min.y;
            physics.HalfWidth = body.bounds.extents.x;
            baseWorld = TutorialLaunchPlanner.FromLayout(director.Layout, physics);
            launcher.PointerSource = Source;
        }

        private Vector2 Feet => new Vector2(body.bounds.center.x, body.bounds.min.y);
        private bool Ready => director.Ready && !director.Respawning && !life.IsDead && launcher.InputEnabled;
        private bool Standing => sensor.IsGrounded && rb.velocity.sqrMagnitude < 0.02f;

        private Vector2 PressPoint => new Vector2(Screen.width * 0.5f, Screen.height * 0.4f);

        private float PixelsPerUnit => Screen.height / (2f * Camera.main.orthographicSize);

        public IEnumerator Run(float timeoutSeconds)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            TutorialStepId? last = null;
            while (!director.Finished && Failure == null)
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    Failure = $"hết giờ ở bước {(director.Flow.Current != null ? director.Flow.Current.id.ToString() : "?")} ({Launches} lần phóng).";
                    yield break;
                }
                var step = director.Flow.Current;
                if (step == null)
                {
                    yield return null;
                    continue;
                }
                if (last != step.id)
                {
                    Visited.Add(step.id);
                    last = step.id;
                }
                if (StopAt.HasValue && step.id == StopAt.Value && Standing && Ready && (!StopOn.HasValue || OnPlatform(StopOn.Value))) yield break;
                if (director.BuffOpen)
                {
                    yield return PickBuff();
                    continue;
                }
                if (!Ready)
                {
                    yield return null;
                    continue;
                }
                if (director.AirFreezeActive)
                {
                    yield return FollowFreezeHand();
                    yield return Settle();
                    continue;
                }

                attempts.TryGetValue(step.id, out var n);
                attempts[step.id] = n + 1;
                if (n >= MaxAttemptsPerStep)
                {
                    var en = UnityEngine.Object.FindObjectOfType<PatrolEnemy>();
                    Failure = $"bước {step.id} thất bại sau {n} lần thử. feet={Feet} respawns={director.RespawnCount} launches={Launches} " +
                              $"enemy={(en != null ? en.transform.position.ToString() + " dead=" + en.IsDead : "null")} standing={Standing} charges={launcher.Charges.Remaining}";
                    yield break;
                }
                yield return DoStep(step);
                yield return null;
            }
        }

        private IEnumerator DoStep(TutorialStepSpec step)
        {
            switch (step.id)
            {
                case TutorialStepId.Welcome:
                case TutorialStepId.Complete:
                    yield return WaitSeconds(step.minShowSeconds + 0.1f);
                    director.Confirm();
                    yield return WaitSeconds(0.3f);
                    break;
                case TutorialStepId.Launch:
                    yield return LaunchTo(Z2, Z2.MinX + 0.6f, Z2.MaxX - 0.6f);
                    break;
                case TutorialStepId.Charges:
                    yield return Charges();
                    break;
                case TutorialStepId.WallBounce:
                    yield return Settle();
                    if (!Ready) break;
                    if (director.Overlay != null && director.Overlay.Gesture.IsDrag) yield return FollowDemoHand();
                    else yield return LaunchTo(Z4, Z4.MinX + 0.6f, Z4.MaxX - 0.6f, bounces: 1);
                    yield return Settle();
                    break;
                case TutorialStepId.Dive:
                    yield return DiveOnto(Z5);
                    break;
                case TutorialStepId.Fruit:
                    yield return ClimbTo(Z6);
                    yield return WaitSeconds(0.2f);
                    break;
                case TutorialStepId.Combo:
                    yield return ClimbTo(Z7);
                    yield return WaitSeconds(0.2f);
                    break;
                case TutorialStepId.Stomp:
                    yield return ClimbTo(Z7);
                    if (StopAt == TutorialStepId.Stomp) yield break;
                    yield return Stomp();
                    break;
                case TutorialStepId.Hazard:
                    if (FlyPastHazard) yield return TwoLaunchesTo(Top, 0.3f, 2.7f, null);
                    else yield return LaunchTo(Z9, Z9.MinX + 0.6f, Z9.MinX + 4.4f);
                    break;
                case TutorialStepId.Portal:
                    yield return LaunchTo(Top, 0.3f, 2.7f);
                    yield return PickBuff();
                    break;
                default:
                    yield return null;
                    break;
            }
        }

        private static IEnumerator WaitSeconds(float seconds)
        {
            var end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end) yield return null;
        }

        private IEnumerator Settle(float timeout = 12f)
        {
            var end = Time.unscaledTime + timeout;
            yield return WaitSeconds(0.15f);
            while (Time.unscaledTime < end && !director.Finished)
            {
                if (director.BuffOpen || director.AirFreezeActive) yield break;
                if (director.Respawning || life.IsDead) { yield return null; continue; }
                if (Standing) { yield return WaitSeconds(0.25f); if (Standing) yield break; }
                yield return null;
            }
        }

        private PlannerWorld LiveWorld(PlannerMovingSurface moving = null)
        {
            var world = new PlannerWorld { Physics = physics, Moving = moving, HeightBonus = launcher.MaxLaunchHeightBonus };
            world.Surfaces.AddRange(baseWorld.Surfaces);
            world.Avoid.AddRange(baseWorld.Avoid);
            foreach (var fruit in UnityEngine.Object.FindObjectsOfType<FruitPickup>()) world.Pickups.Add(fruit.transform.position);
            foreach (var coin in UnityEngine.Object.FindObjectsOfType<CoinPickup>()) world.Pickups.Add(coin.transform.position);
            return world;
        }

        private int SurfaceIndex(PlannerWorld world, Platform p)
        {
            for (var i = 0; i < world.Surfaces.Count; i++)
                if (Mathf.Abs(world.Surfaces[i].S - p.S) < 0.01f && world.Surfaces[i].X0 <= p.MinX + 0.01f && world.Surfaces[i].X1 >= p.MaxX - 0.01f) return i;
            return -1;
        }

        private IEnumerator Launch(Func<Vector2?> plan)
        {
            var start = PressPoint;
            var ppu = PixelsPerUnit;
            Source.Press(start);
            Source.MoveTo(start + Vector2.down * (0.8f * ppu));
            var end = Time.unscaledTime + AimHoldSeconds;
            while (Time.unscaledTime < end) yield return null;

            var drag = plan();
            if (!drag.HasValue)
            {
                Source.Cancel();
                yield return null;
                yield break;
            }
            Source.MoveTo(start - drag.Value * ppu);
            yield return null;
            yield return null;
            Source.Release();
            yield return null;
            Launches++;
        }

        private Platform? CurrentPlatform()
        {
            var feet = Feet;
            foreach (var p in Platforms)
                if (Mathf.Abs(feet.y - p.S) < 0.4f && feet.x >= p.MinX - 0.3f && feet.x <= p.MaxX + 0.3f) return p;
            return null;
        }

        private bool OnPlatform(Platform target)
        {
            var current = CurrentPlatform();
            return current.HasValue && current.Value.S == target.S;
        }

        private IEnumerator ClimbTo(Platform target)
        {
            for (var guard = 0; guard < 8; guard++)
            {
                yield return Settle();
                if (!Ready || director.Finished) yield break;
                var current = CurrentPlatform();
                if (!current.HasValue)
                {
                    yield return WaitSeconds(0.2f);
                    continue;
                }
                if (current.Value.S >= target.S) yield break;
                Platform? next = null;
                foreach (var p in Platforms)
                    if (p.S > current.Value.S) { next = p; break; }
                if (!next.HasValue) yield break;
                yield return LaunchTo(next.Value, next.Value.MinX + 0.5f, next.Value.MaxX - 0.5f, collect: true);
            }
        }

        private IEnumerator LaunchTo(Platform target, float x0, float x1, int bounces = 0, bool collect = false)
        {
            yield return Settle();
            if (!Ready) yield break;
            yield return Launch(() =>
            {
                var world = LiveWorld();
                var surface = SurfaceIndex(world, target);
                if (!TutorialLaunchPlanner.TryPlan(world, Feet,
                        o => o.Landed && o.Surface == surface && o.LandX >= x0 && o.LandX <= x1 && !o.HitAvoid && o.Bounces >= bounces,
                        o => (collect ? o.Collected * 10f : 0f) + TutorialLaunchPlanner.Margin(o.LandX, x0, x1) - 0.1f * o.Bounces,
                        out var drag, out _))
                    return null;
                return drag;
            });
            yield return Settle();
        }

        private IEnumerator Charges()
        {
            yield return Settle();
            if (!Ready) yield break;
            var cap = Z4.S - TutorialDirector.AirApexMargin;
            if (chargesFailed < ChargesFailures && OnPlatform(Z2))
            {
                chargesFailed++;
                yield return LaunchTo(Z2, Z2.MinX + 0.6f, Z2.MaxX - 0.6f);
                yield break;
            }
            yield return TwoLaunchesTo(Z3, Z3.MinX + 0.5f, Z3.MaxX - 0.5f, null, cap);
        }

        private static readonly float[] DefaultHopMagnitudes = { 3f, 2.4f };

        private IEnumerator TwoLaunchesTo(Platform target, float x0, float x1, Func<PlannerOutcome, bool> extra,
            float maxApexFeet = float.PositiveInfinity, float[] hopMagnitudes = null)
        {
            yield return Settle();
            if (!Ready) yield break;
            hopMagnitudes = hopMagnitudes ?? DefaultHopMagnitudes;
            bool Fits(PlannerOutcome o) => o.Landed && o.LandX >= x0 && o.LandX <= x1 && !o.HitAvoid && (extra == null || extra(o))
                                           && o.Apex.y - physics.BodyCenter <= maxApexFeet;

            yield return Launch(() =>
            {
                var world = LiveWorld();
                var surface = SurfaceIndex(world, target);
                var feet = Feet;
                Vector2? best = null;
                var bestScore = float.NegativeInfinity;
                for (var angle = 60f; angle <= 120f; angle += 3f)
                foreach (var mag in hopMagnitudes)
                {
                    var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                    var first = TutorialLaunchPlanner.Simulate(world, feet, dir * mag);
                    if (first.Apex.y < feet.y + physics.BodyCenter + 1.5f) continue;
                    var apexFeet = new Vector2(first.Apex.x, first.Apex.y - physics.BodyCenter);
                    if (apexFeet.y > maxApexFeet) continue;
                    if (!TutorialLaunchPlanner.TryPlan(world, apexFeet,
                            o => o.Surface == surface && Fits(o),
                            o => TutorialLaunchPlanner.Margin(o.LandX, x0, x1), out _, out var second))
                        continue;
                    var score = TutorialLaunchPlanner.Margin(second.LandX, x0, x1) - Mathf.Abs(angle - 90f) * 0.01f;
                    if (score <= bestScore) continue;
                    bestScore = score;
                    best = dir * mag;
                }
                return best;
            });
            if (!Ready || director.Finished) yield break;

            var end = Time.unscaledTime + 4f;
            while (Time.unscaledTime < end && rb.velocity.y > 0.3f && !sensor.IsGrounded && !life.IsDead && !director.AirFreezeActive) yield return null;
            if (director.AirFreezeActive)
            {
                yield return FollowFreezeHand();
                yield return Settle();
                yield break;
            }
            if (life.IsDead || sensor.IsGrounded || !launcher.CanLaunch)
            {
                yield return Settle();
                yield break;
            }
            yield return Launch(() =>
            {
                var world = LiveWorld();
                var surface = SurfaceIndex(world, target);
                if (!TutorialLaunchPlanner.TryPlan(world, Feet, o => o.Surface == surface && Fits(o),
                        o => TutorialLaunchPlanner.Margin(o.LandX, x0, x1), out var drag, out _))
                    return null;
                return drag;
            });
            yield return Settle();
        }

        private IEnumerator FollowFreezeHand()
        {
            if (!director.AirFreezeActive) yield break;
            FreezeFollowed++;
            yield return Launch(() => director.AirFreezeDrag);
        }

        private IEnumerator DiveOnto(Platform target)
        {
            yield return Settle();
            if (!Ready) yield break;
            yield return Launch(() =>
            {
                var world = LiveWorld();
                var feet = Feet;
                if (!TutorialLaunchPlanner.TryPlan(world, feet,
                        o => o.Apex.x >= target.MinX + 0.6f && o.Apex.x <= target.MaxX - 0.6f
                             && o.Apex.y >= target.S + physics.BodyCenter + 0.4f && o.Apex.y > feet.y + 1f,
                        o => o.Apex.y - Mathf.Abs(o.Apex.x - target.CenterX) * 0.3f, out var drag, out _))
                    return null;
                return drag;
            });
            if (!Ready || director.Finished) yield break;

            var end = Time.unscaledTime + 4f;
            while (Time.unscaledTime < end && rb.velocity.y > 0.2f && !sensor.IsGrounded && !life.IsDead) yield return null;
            if (!life.IsDead && !sensor.IsGrounded)
            {
                Source.Press(PressPoint);
                yield return null;
                Source.Release();
                yield return null;
            }
            yield return Settle();
        }

        private IEnumerator Stomp()
        {
            yield return Settle();
            if (!Ready) yield break;
            var enemy = UnityEngine.Object.FindObjectOfType<PatrolEnemy>();
            if (enemy == null || enemy.IsDead)
            {
                yield return LaunchTo(Z8, Z8.MinX + 0.4f, Z8.MaxX - 0.4f);
                yield break;
            }

            var end = Time.unscaledTime + 8f;
            while (Time.unscaledTime < end && !enemy.IsDead && Ready)
            {
                var attempted = false;
                yield return Launch(() =>
                {
                    if (enemy == null || enemy.IsDead) return null;
                    var head = MovingHead(enemy);
                    var world = LiveWorld(head);
                    if (!TutorialLaunchPlanner.TryPlan(world, Feet,
                            o => o.Landed && o.Surface == -2 && !o.HitAvoid && Mathf.Abs(o.LandX - head.CenterX(o.LandTime)) <= StompTolerance,
                            o => -Mathf.Abs(o.LandX - head.CenterX(o.LandTime)) - o.LandTime * 0.02f, out var drag, out _))
                        return null;
                    attempted = true;
                    return drag;
                });
                if (attempted) yield return Settle();
                else yield return WaitSeconds(0.2f);
            }
        }

        private PlannerMovingSurface MovingHead(PatrolEnemy enemy)
        {
            var eb = enemy.GetComponent<Collider2D>().bounds;
            var x0 = eb.center.x;
            var v = enemy.Direction * enemy.Speed;
            var inset = eb.extents.x + enemy.EdgeTurnInset;
            var lo = Z8.MinX + inset;
            var hi = Z8.MaxX - inset;
            return new PlannerMovingSurface
            {
                S = eb.max.y - 0.05f,
                HalfWidth = eb.extents.x + 0.2f,
                CenterX = t => Reflect(x0 + v * t, lo, hi),
            };
        }

        private static float Reflect(float x, float lo, float hi)
        {
            var width = hi - lo;
            if (width <= 0f) return lo;
            var p = Mathf.Repeat(x - lo, width * 2f);
            return lo + (p <= width ? p : width * 2f - p);
        }

        private IEnumerator PickBuff()
        {
            var panel = UnityEngine.Object.FindObjectOfType<Poinpy.UI.BuffChoicePanel>(true);
            var end = Time.unscaledTime + 5f;
            while (panel != null && !panel.gameObject.activeSelf && Time.unscaledTime < end) yield return null;
            if (panel != null && panel.gameObject.activeSelf)
            {
                var index = 0;
                while (index < panel.Shown.Count && !panel.CanPick(index)) index++;
                if (index < panel.Shown.Count) panel.Pick(index);
                else panel.Skip();
            }
            yield return WaitSeconds(0.3f);
        }
    }
}
