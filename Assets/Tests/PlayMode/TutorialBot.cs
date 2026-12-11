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
    /// <summary>
    /// Bot kiểm thử chơi hết FTUE bằng input giả lập (<see cref="ScriptedPointerSource"/>): mỗi bước = một "hành động" lặp lại tới khi bước đổi.
    /// Chọn vector kéo bằng <see cref="TutorialLaunchPlanner"/> trên trạng thái THẬT lúc thả tay (đã trôi vài frame sau khi nhấn);
    /// chết/rơi thì chờ đặt lại rồi thử lại (giới hạn <see cref="MaxAttemptsPerStep"/> lần/bước).
    /// </summary>
    public class TutorialBot
    {
        public const int MaxAttemptsPerStep = 30;
        /// <summary>Sai số tối đa (u) giữa điểm đáp dự đoán và tâm đầu quái lúc đáp; mô hình đã khớp đúng đường đi của quái nên đủ chặt.</summary>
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

        /// <summary>Dừng khi flow tới bước này (null = chơi tới hết).</summary>
        public TutorialStepId? StopAt;
        /// <summary>Kèm <see cref="StopAt"/>: chỉ dừng khi đang đứng trên bục này (thẻ ghi chú cho phép flow tới bước trước khi người chơi leo tới bục).</summary>
        public Platform? StopOn;
        /// <summary>Bước Né bẫy: bay thẳng từ bục Stomp lên tầng Cổng (không đáp vùng bẫy).</summary>
        public bool FlyPastHazard;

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

        // ---------- Vòng chơi ----------

        /// <summary>Chạy tới khi <see cref="TutorialDirector.Finished"/>, <see cref="StopAt"/> hoặc hết giờ / thất bại.</summary>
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
                if (director.BuffOpen) // chạm Cổng giữa lúc đang làm bước khác (bay vượt): chọn buff trước
                {
                    yield return PickBuff();
                    continue;
                }
                if (!Ready)
                {
                    yield return null;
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
                    yield return TwoLaunchesTo(Z3, Z3.MinX + 0.5f, Z3.MaxX - 0.5f, null);
                    break;
                case TutorialStepId.WallBounce:
                    yield return LaunchTo(Z4, Z4.MinX + 0.6f, Z4.MaxX - 0.6f, bounces: 1);
                    break;
                case TutorialStepId.Dive:
                    yield return DiveOnto(Z5);
                    break;
                // Hai thẻ ghi chú không đòi thao tác: bot cứ leo tiếp (flow tự chuyển thẻ theo thời gian), rồi chờ thẻ qua.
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
                    if (FlyPastHazard) yield return TwoLaunchesTo(Top, 0.3f, 2.7f, null); // bay vượt khu bẫy, không đáp Z9
                    else yield return LaunchTo(Z9, Z9.MinX + 0.6f, Z9.MinX + 4.4f);
                    break;
                case TutorialStepId.Portal:
                    // Chạm Cổng → mới hiện chọn buff (game tạm dừng) → chọn 1 thẻ.
                    yield return LaunchTo(Top, 0.3f, 2.7f);
                    yield return PickBuff();
                    break;
                default:
                    yield return null;
                    break;
            }
        }

        // ---------- Hành động ----------

        private static IEnumerator WaitSeconds(float seconds)
        {
            var end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end) yield return null;
        }

        /// <summary>Chờ đứng yên trên mặt đất (hoặc chết/đặt lại), tối đa <paramref name="timeout"/> giây thật.</summary>
        private IEnumerator Settle(float timeout = 12f)
        {
            var end = Time.unscaledTime + timeout;
            // cho vật lý kịp bắt đầu bay trước khi kiểm tra đang đứng
            yield return WaitSeconds(0.15f);
            while (Time.unscaledTime < end && !director.Finished)
            {
                if (director.BuffOpen) yield break; // chạm Cổng: game đứng yên chờ chọn buff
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

        /// <summary>Nhấn, giữ đủ lâu để hiện ngắm, hỏi <paramref name="plan"/> (trạng thái thật lúc đó), kéo tới vị trí đó rồi thả.</summary>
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

        /// <summary>Bục (trong <see cref="TutorialChunkLibrary.Platforms"/>) đang đứng, null nếu đang bay / không ở bục nào.</summary>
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

        /// <summary>Leo từng bục (mỗi bục một cú phóng, có nhặt quả) tới khi đứng ở/ trên <paramref name="target"/>.</summary>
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
                    if (p.S > current.Value.S && p.S != Thin.S) { next = p; break; }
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

        private IEnumerator TwoLaunchesTo(Platform target, float x0, float x1, Func<PlannerOutcome, bool> extra)
        {
            yield return Settle();
            if (!Ready) yield break;

            // Phóng lần 1: chọn hướng mà từ đỉnh quỹ đạo vẫn có cú phóng 2 hợp lệ.
            yield return Launch(() =>
            {
                var world = LiveWorld();
                var surface = SurfaceIndex(world, target);
                var feet = Feet;
                Vector2? best = null;
                var bestScore = float.NegativeInfinity;
                for (var angle = 60f; angle <= 120f; angle += 3f)
                foreach (var mag in new[] { 3f, 2.4f })
                {
                    var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                    var first = TutorialLaunchPlanner.Simulate(world, feet, dir * mag);
                    if (first.Apex.y < feet.y + physics.BodyCenter + 1.5f) continue;
                    var apexFeet = new Vector2(first.Apex.x, first.Apex.y - physics.BodyCenter);
                    if (!TutorialLaunchPlanner.TryPlan(world, apexFeet,
                            o => o.Landed && o.Surface == surface && o.LandX >= x0 && o.LandX <= x1 && !o.HitAvoid && (extra == null || extra(o)),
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

            // Chờ tới đỉnh quỹ đạo rồi phóng lần 2.
            var end = Time.unscaledTime + 4f;
            while (Time.unscaledTime < end && rb.velocity.y > 0.3f && !sensor.IsGrounded && !life.IsDead) yield return null;
            if (life.IsDead || sensor.IsGrounded || !launcher.CanLaunch)
            {
                yield return Settle();
                yield break;
            }
            yield return Launch(() =>
            {
                var world = LiveWorld();
                var surface = SurfaceIndex(world, target);
                if (!TutorialLaunchPlanner.TryPlan(world, Feet,
                        o => o.Landed && o.Surface == surface && o.LandX >= x0 && o.LandX <= x1 && !o.HitAvoid && (extra == null || extra(o)),
                        o => TutorialLaunchPlanner.Margin(o.LandX, x0, x1), out var drag, out _))
                    return null;
                return drag;
            });
            yield return Settle();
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

            // Tới đỉnh quỹ đạo → chạm nhanh để dậm xuống.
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
                // Quái đã chết (đếm giữ lại sau khi chết) nhưng chưa đáp Z8: leo lên bục.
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
                    // chỉ nhận cú phóng đáp gần giữa đầu quái (dự đoán của quái có sai số)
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

        /// <summary>
        /// Đầu quái làm mặt đáp di động: tâm x theo hướng × tốc độ ĐÃ CÀI (không đọc rb.velocity – bằng 0 ở các frame đầu và lúc vừa quay đầu),
        /// quay đầu khi tâm cách mép bục (nửa thân + tia kiểm tra mép) – đúng luật của <see cref="PatrolEnemy"/>.
        /// </summary>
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
            if (panel != null && panel.gameObject.activeSelf) panel.Pick(0);
            yield return WaitSeconds(0.3f);
        }
    }
}
