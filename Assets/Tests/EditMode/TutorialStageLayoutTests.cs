using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;
using UnityEngine;
using static Poinpy.Run.TutorialChunkLibrary;

namespace Poinpy.Tests
{
    public class TutorialStageLayoutTests
    {
        private GameBalance balance;
        private List<ChunkDefinition> chunks;
        private GenerationRules rules;
        private StageLayout layout;
        private PlannerWorld world;

        [SetUp]
        public void SetUp()
        {
            balance = ScriptableObject.CreateInstance<GameBalance>();
            chunks = Create();
            rules = TutorialStageLayout.Rules(balance);
            layout = TutorialStageLayout.Build(chunks, rules);
            world = TutorialLaunchPlanner.FromLayout(layout, PlannerPhysics.From(balance, -9.81f));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var c in chunks) UnityEngine.Object.DestroyImmediate(c);
            UnityEngine.Object.DestroyImmediate(balance);
        }

        private Vector2 ZoneFeet(int id)
        {
            var z = layout.Spawns.First(s => s.Kind == SpawnKind.TutorialZone && s.Tag == id);
            return new Vector2(z.Position.x, z.Position.y - layout.StartY);
        }

        private int SurfaceOf(Platform p)
        {
            for (var i = 0; i < world.Surfaces.Count; i++)
                if (Mathf.Abs(world.Surfaces[i].S - p.S) < 0.01f && world.Surfaces[i].X0 <= p.MinX + 0.01f && world.Surfaces[i].X1 >= p.MaxX - 0.01f) return i;
            Assert.Fail($"không có mặt đáp {p.Name}");
            return -1;
        }

        [Test]
        public void Chunks_AreValid()
        {
            foreach (var c in chunks)
                Assert.IsEmpty(c.Validate(rules.MinX, rules.MaxX), c.Id);
            Assert.AreEqual(ChunkRole.Start, chunks[0].role);
            Assert.AreEqual(ChunkRole.Top, chunks[chunks.Count - 1].role);
            foreach (var c in chunks) Assert.AreEqual(StageMask.None, c.stageMask, $"{c.Id} không được lọt vào run thật");
        }

        [Test]
        public void Layout_BuildsAndPassesValidator()
        {
            Assert.IsEmpty(layout.Errors);
            var errors = StageLayoutValidator.Validate(layout, TutorialStageLayout.ValidationRules(balance, layout));
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void Height_IsAbout50Units()
        {
            Assert.GreaterOrEqual(layout.PortalHeight, 40f);
            Assert.LessOrEqual(layout.PortalHeight, 60f);
        }

        [Test]
        public void SurfaceGaps_AreClimbableInOneLaunch_ExceptTheDeclaredAirLaunchGap()
        {
            var tops = world.Surfaces.Select(x => x.S).Distinct().OrderBy(x => x).ToList();
            var declared = AirLaunchGaps.Select(g => (g.From.S, g.To.S)).ToList();
            var exempt = 0;
            for (var i = 1; i < tops.Count; i++)
            {
                var gap = tops[i] - tops[i - 1];
                if (declared.Contains(((int)tops[i - 1], (int)tops[i])))
                {
                    exempt++;
                    Assert.LessOrEqual(gap, 2f * balance.maxLaunchHeight + 1e-3f, $"cặp phóng trên không {tops[i - 1]} → {tops[i]} phải trong tầm 2 cú");
                    Assert.Greater(gap, balance.maxPlatformGap, "cặp được miễn phải thật sự vượt maxPlatformGap");
                }
                else Assert.LessOrEqual(gap, balance.maxPlatformGap + 1e-3f, $"khoảng trống {tops[i - 1]} → {tops[i]}");
            }
            Assert.AreEqual(declared.Count, exempt, "mọi cặp khai báo đều có mặt trong màn");
            Assert.AreEqual(5f, balance.maxPlatformGap, "luật màn ngẫu nhiên không bị đổi");
        }

        [Test]
        public void Validator_WithoutTheExemption_RejectsTheAirLaunchGap_SoRandomStagesAreUnaffected()
        {
            var strict = TutorialStageLayout.ValidationRules(balance, layout);
            strict.AirLaunchGaps.Clear();
            var errors = StageLayoutValidator.Validate(layout, strict);
            Assert.IsTrue(errors.Any(e => e.Contains("khoảng trống")), "không miễn thì khoảng Z2→Z3 phải bị báo lỗi");
            Assert.AreEqual(balance.maxPlatformGap, GenerationRules.FromBalance(balance, StageType.SpeedRush).MaxPlatformGap);
            Assert.IsEmpty(GenerationRules.FromBalance(balance, StageType.SpeedRush).AirLaunchGaps, "màn ngẫu nhiên không có cặp miễn");
        }

        [Test]
        public void EveryStep_HasItsZones()
        {
            var ids = new HashSet<int>(layout.Spawns.Where(s => s.Kind == SpawnKind.TutorialZone).Select(s => s.Tag));
            foreach (var step in TutorialSteps.CreateDefault())
            {
                foreach (var r in step.requirements)
                    if (r.zoneId >= 0) Assert.IsTrue(ids.Contains(r.zoneId), $"bước {step.id} cần zone {r.zoneId}");
                if (step.respawnZoneId >= 0) Assert.IsTrue(ids.Contains(step.respawnZoneId), $"bước {step.id} đặt lại ở zone {step.respawnZoneId}");
            }
        }

        [Test]
        public void SpawnedObjects_MatchTheDesign()
        {
            Assert.AreEqual(FruitCells.Length + ComboFruitCells.Length, layout.SpawnsOf(SpawnKind.Fruit).Count());
            Assert.AreEqual(CoinCells.Length, layout.SpawnsOf(SpawnKind.Coin).Count());
            Assert.AreEqual(1, layout.SpawnsOf(SpawnKind.Enemy).Count());
            Assert.AreEqual(1, layout.SpawnsOf(SpawnKind.StaticHazard).Count());
            Assert.AreEqual(1, layout.SpawnsOf(SpawnKind.MovingHazard).Count());
            Assert.AreEqual(1, layout.SpawnsOf(SpawnKind.Portal).Count());
            Assert.AreEqual(1, layout.Spawns.Count(s => s.Kind == SpawnKind.Enemy && s.Tag == 1), "Slime là prefab quái số 0 của biome");
        }

        private bool SingleLaunch(Vector2 from, Platform to, float x0, float x1, Func<PlannerOutcome, bool> extra = null)
        {
            var surface = SurfaceOf(to);
            return TutorialLaunchPlanner.TryPlan(world, from,
                o => o.Landed && o.Surface == surface && o.LandX >= x0 && o.LandX <= x1 && !o.HitAvoid && (extra == null || extra(o)),
                o => TutorialLaunchPlanner.Margin(o.LandX, x0, x1), out _, out _);
        }

        [Test]
        public void Launch_StartReachesZ2()
        {
            Assert.IsTrue(SingleLaunch(ZoneFeet(ZoneStart), Z2, Z2.MinX + 0.5f, Z2.MaxX - 0.5f));
        }

        private float OneLaunchApexAbove(Vector2 feet)
        {
            var o = TutorialLaunchPlanner.Simulate(world, feet, new Vector2(0f, world.Physics.MaxDrag));
            return o.Apex.y - world.Physics.BodyCenter - feet.y;
        }

        private float TwoLaunchApexAbove(Vector2 feet)
        {
            var first = TutorialLaunchPlanner.Simulate(world, feet, new Vector2(0f, world.Physics.MaxDrag));
            var apexFeet = new Vector2(first.Apex.x, first.Apex.y - world.Physics.BodyCenter);
            var second = TutorialLaunchPlanner.Simulate(world, apexFeet, new Vector2(0f, world.Physics.MaxDrag));
            return second.Apex.y - world.Physics.BodyCenter - feet.y;
        }

        [Test]
        public void Charges_Z2ToZ3_MeasuredHeights_OneLaunchFallsClearlyShort_TwoHaveRoomToSpare()
        {
            var feet = ZoneFeet(ZoneLaunch);
            var gap = Z3.S - Z2.S;
            var one = OneLaunchApexAbove(feet);
            var two = TwoLaunchApexAbove(feet);
            Debug.Log($"[Số đo Z2→Z3] khoảng cách={gap}; 1 cú tối đa={one:0.00}; 2 cú tối đa={two:0.00}; 1 cú thiếu={gap - one:0.00}; 2 cú dư={two - gap:0.00}");
            Assert.AreEqual(9, gap);
            Assert.AreEqual(balance.maxLaunchHeight, one, 0.1f);
            Assert.GreaterOrEqual(gap - one, 1.5f, "1 cú phải thiếu rõ rệt, không để người chơi tưởng kéo chưa đủ mạnh");
            Assert.GreaterOrEqual(two - gap, 3f, "2 cú phải dư ít nhất 3 ô");
        }

        [Test]
        public void Charges_NoSurfaceBetweenZ2AndZ3()
        {
            Assert.IsEmpty(world.Surfaces.Where(x => x.S > Z2.S + 0.01f && x.S < Z3.S - 0.01f).ToList(), "không còn bục nào để leo lên Z3 bằng các cú phóng từ đất");
        }

        [Test]
        public void Charges_OneLaunchFromAnywhereOnZ2_NeverReachesZ3OrHigher_EvenWithWallBounces()
        {
            for (var x = Z2.MinX + 0.3f; x <= Z2.MaxX - 0.3f + 1e-3f; x += 0.7f)
            {
                var feet = new Vector2(x, Z2.S);
                var reached = TutorialLaunchPlanner.TryPlan(world, feet,
                    o => o.Landed && o.Surface >= 0 && world.Surfaces[o.Surface].S >= Z3.S - 0.01f,
                    o => 0f, out var drag, out var best);
                Assert.IsFalse(reached, $"x={x}: 1 cú đáp lên bục {(reached ? world.Surfaces[best.Surface].S : 0)} (drag {drag}, nảy {best.Bounces})");
            }
        }

        [Test]
        public void Charges_OneLaunchFromTheFloor_NeverReachesZ3()
        {
            Assert.IsFalse(SingleLaunch(ZoneFeet(ZoneStart), Z3, Z3.MinX + 0.3f, Z3.MaxX - 0.3f), "rơi về sàn rồi cũng không lên Z3 bằng 1 cú");
        }

        [Test]
        public void Charges_Z2ToZ3_TwoLaunchesReachZ3_FromAnywhereOnZ2()
        {
            for (var x = Z2.MinX + 0.5f; x <= Z2.MaxX - 0.5f + 1e-3f; x += 1f)
                Assert.IsTrue(TwoLaunches(new Vector2(x, Z2.S), Z3, Z3.MinX + 0.3f, Z3.MaxX - 0.3f, null), $"x={x}");
        }

        private float Z4Cap => Z4.S - TutorialDirector.AirApexMargin;

        [Test]
        public void Charges_Z2ToZ3_AirLaunchPlan_StaysBelowZ4()
        {
            var surface = SurfaceOf(Z3);
            Assert.IsTrue(TutorialAirLaunchPlanner.TryPlan(world, ZoneFeet(ZoneLaunch), surface, Z3.MinX + 0.5f, Z3.MaxX - 0.5f, Z4Cap, out var plan));
            Assert.AreEqual(surface, plan.Landing.Surface);
            Assert.Less(plan.HopApexFeet.y, Z3.S, "cú đầu chưa tới Z3");
            Assert.LessOrEqual(plan.Landing.Apex.y - world.Physics.BodyCenter, Z4Cap);
        }

        [Test]
        public void Charges_GestureDemo_FoundQuickly_AndNeverCarriesTheCatPastZ4()
        {
            var surface = SurfaceOf(Z3);
            var z4 = SurfaceOf(Z4);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Assert.IsTrue(TutorialAirLaunchPlanner.TryPlan(world, ZoneFeet(ZoneLaunch), surface, Z3.MinX + 0.5f, Z3.MaxX - 0.5f, Z4Cap, out var plan,
                TutorialDirector.DemoHopSpread, TutorialDirector.DemoGoodMargin), "không có cử chỉ mẫu");
            Assert.Greater(plan.AirDrag.sqrMagnitude, 0.01f);
            Assert.AreNotEqual(z4, plan.Landing.Surface);
            Assert.LessOrEqual(plan.Landing.Apex.y - world.Physics.BodyCenter, Z4Cap, "cử chỉ mẫu không đưa mèo vượt lên Z4");
            Debug.Log($"[AirDemo] hop={plan.Hop} air={plan.AirDrag} apex={plan.Landing.Apex.y - world.Physics.BodyCenter:0.00} {watch.ElapsedMilliseconds} ms");
        }

        [Test]
        public void Wall_Z3ToZ4_CanBounceOnce()
        {
            var surface = SurfaceOf(Z4);
            Assert.IsTrue(TutorialLaunchPlanner.TryPlan(world, ZoneFeet(ZoneCharges),
                o => o.Landed && o.Surface == surface && o.Bounces >= 1 && o.LandX >= Z4.MinX + 0.5f && o.LandX <= Z4.MaxX - 0.5f,
                o => TutorialLaunchPlanner.Margin(o.LandX, Z4.MinX, Z4.MaxX), out _, out var best));
            Assert.GreaterOrEqual(best.Bounces, 1);
        }

        [Test]
        public void Dive_Z4ToZ5_ApexCanBeOverTheTarget()
        {
            var feet = ZoneFeet(ZoneWall);
            var ok = TutorialLaunchPlanner.TryPlan(world, feet,
                o => o.Apex.x >= Z5.MinX + 0.5f && o.Apex.x <= Z5.MaxX - 0.5f && o.Apex.y >= Z5.S + world.Physics.BodyCenter + 0.3f && o.Apex.y > feet.y + 1f,
                o => o.Apex.y, out _, out _);
            Assert.IsTrue(ok);
        }

        [Test]
        public void Fruit_Z5ToZ6_OneLaunchCollectsThreeFruitsAndACoin()
        {
            var surface = SurfaceOf(Z6);
            var found = TutorialLaunchPlanner.TryPlan(world, ZoneFeet(ZoneDive),
                o => o.Landed && o.Surface == surface && o.LandX >= Z6.MinX + 0.3f && o.LandX <= Z6.MaxX - 0.3f,
                o => o.Collected * 10f + TutorialLaunchPlanner.Margin(o.LandX, Z6.MinX, Z6.MaxX), out _, out var best);
            Assert.IsTrue(found);
            Assert.GreaterOrEqual(best.Collected, 4, "3 quả + 1 coin trên đường bay");
        }

        [Test]
        public void Combo_Z6ToZ7_TwoLaunchesCanEatAFruit()
        {
            Assert.IsTrue(TwoLaunches(ZoneFeet(ZoneFruit), Z7, Z7.MinX + 0.3f, Z7.MaxX - 0.3f, o => o.Collected >= 1));
        }

        [Test]
        public void Stomp_Z7ToZ8_And_Hazard_Z8ToZ9_And_Portal_AreReachable()
        {
            Assert.IsTrue(SingleLaunch(ZoneFeet(ZoneCombo), Z8, Z8.MinX + 0.3f, Z8.MaxX - 0.3f));
            Assert.IsTrue(SingleLaunch(ZoneFeet(ZoneStomp), Z9, Z9.MinX + 0.3f, Z9.MinX + 4.5f), "đáp phía trái bục bẫy");
            Assert.IsTrue(SingleLaunch(ZoneFeet(ZoneHazard), Top, Top.MinX + 0.3f, Top.MaxX - 0.3f));
        }

        [Test]
        public void ZoneCoversTheLandingArea()
        {
            var pairs = new[] { (ZoneLaunch, Z2), (ZoneCharges, Z3), (ZoneWall, Z4), (ZoneDive, Z5), (ZoneFruit, Z6), (ZoneCombo, Z7), (ZoneStomp, Z8), (ZoneHazard, Z9) };
            foreach (var (id, p) in pairs)
            {
                var z = layout.Spawns.First(s => s.Kind == SpawnKind.TutorialZone && s.Tag == id);
                Assert.AreEqual(p.S, z.Position.y - layout.StartY, 1e-3f, $"zone {id} không ở mặt bục {p.Name}");
                Assert.GreaterOrEqual(z.Position.x - z.Travel.x - 0.5f, p.MinX - 1e-3f, $"zone {id} tràn trái");
                Assert.LessOrEqual(z.Position.x + z.Travel.x + 0.5f, p.MaxX + 1e-3f, $"zone {id} tràn phải");
            }
        }

        private bool TwoLaunches(Vector2 from, Platform to, float x0, float x1, Func<PlannerOutcome, bool> extra)
        {
            var surface = SurfaceOf(to);
            for (var angle = 60f; angle <= 120f; angle += 4f)
            foreach (var mag in new[] { 3f, 2.2f })
            {
                var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                var first = TutorialLaunchPlanner.Simulate(world, from, dir * mag);
                if (first.Apex.y < from.y + world.Physics.BodyCenter + 1f) continue;
                var apexFeet = new Vector2(first.Apex.x, first.Apex.y - world.Physics.BodyCenter);
                if (TutorialLaunchPlanner.TryPlan(world, apexFeet,
                        o => o.Landed && o.Surface == surface && o.LandX >= x0 && o.LandX <= x1 && !o.HitAvoid && (extra == null || extra(o)),
                        o => TutorialLaunchPlanner.Margin(o.LandX, x0, x1), out _, out _))
                    return true;
            }
            return false;
        }
    
        private void UseCatBody()
        {
            world.Physics.HalfWidth = 0.52f;
            world.Physics.BodyCenter = 0.59f;
        }

        private float FlushLeft => world.Physics.WallMin + world.Physics.HalfWidth;

        private (float x0, float x1) Z4Target()
        {
            var z = layout.Spawns.First(s => s.Kind == SpawnKind.TutorialZone && s.Tag == ZoneWall);
            return (Mathf.Max(z.Position.x - z.Travel.x - 0.5f, Z4.MinX) + 0.3f, Mathf.Min(z.Position.x + z.Travel.x + 0.5f, Z4.MaxX) - 0.3f);
        }

        [Test]
        public void Wall_DemoFromAnywhereOnZ3_BouncesThenLandsOnZ4_AndNearbyDragsAlsoWork()
        {
            UseCatBody();
            var surface = SurfaceOf(Z4);
            var (x0, x1) = Z4Target();
            for (var x = FlushLeft + 0.2f; x <= Z3.MaxX - 0.5f + 1e-3f; x += 0.4f)
            {
                var feet = new Vector2(x, Z3.S);
                Assert.IsTrue(TutorialLaunchPlanner.TryPlanRobust(world, feet, o => TutorialLaunchPlanner.DemoLands(o, surface, x0, x1, 1),
                    o => TutorialLaunchPlanner.Margin(o.LandX, x0, x1) - 0.05f * o.LandTime, out var drag, out var best, out var robust),
                    $"x={x}: không có cú nảy tường");
                Assert.GreaterOrEqual(best.Bounces, 1, $"x={x}");
                Assert.GreaterOrEqual(robust, 0.95f, $"x={x}: cú demo {drag} phải chịu được lệch tay quanh nó");
                Assert.AreEqual(drag, TutorialLaunchPlanner.DemoDrag(world, feet, surface, x0, x1, 1), "DemoDrag chọn đúng cú bền nhất");
            }
        }

        [Test]
        public void Wall_DemoFromTheGoalZ4_AlsoBouncesBackOntoZ4()
        {
            UseCatBody();
            var surface = SurfaceOf(Z4);
            var (x0, x1) = Z4Target();
            for (var x = FlushLeft + 0.2f; x <= Z4.MaxX - 0.5f + 1e-3f; x += 0.5f)
            {
                var drag = TutorialLaunchPlanner.DemoDrag(world, new Vector2(x, Z4.S), surface, x0, x1, 1);
                Assert.Greater(drag.sqrMagnitude, 0.01f, $"x={x}: đứng trên bục đích mà chưa nảy thì vẫn có cú demo thử lại");
                var o = TutorialLaunchPlanner.Simulate(world, new Vector2(x, Z4.S), drag);
                Assert.IsTrue(TutorialLaunchPlanner.DemoLands(o, surface, x0, x1, 1), $"x={x}");
            }
        }

        [Test]
        public void Planner_FlushAgainstAWall_LaunchingIntoIt_IsNotABounce_DemoStepsAwayFirst()
        {
            UseCatBody();
            var feet = new Vector2(FlushLeft, Z3.S);
            var into = TutorialLaunchPlanner.Simulate(world, feet, new Vector2(-1f, 2.5f));
            Assert.AreEqual(0, into.Bounces, "sát tường mà phóng vào tường: vật lý thật không có va chạm mới, không nảy");

            var surface = SurfaceOf(Z4);
            var (x0, x1) = Z4Target();
            var away = TutorialLaunchPlanner.StepAwayFromWall(world, feet);
            Assert.Greater(away.sqrMagnitude, 0.01f, "phải có cú nhảy nhẹ ra xa tường");
            var hop = TutorialLaunchPlanner.Simulate(world, feet, away);
            Assert.IsTrue(hop.Landed && hop.Surface == SurfaceOf(Z3), "nhảy nhẹ đáp lại chính Z3");
            Assert.GreaterOrEqual(hop.LandX, FlushLeft + TutorialLaunchPlanner.StepAwayDistance - 1e-3f);
            var next = TutorialLaunchPlanner.DemoDrag(world, new Vector2(hop.LandX, Z3.S), surface, x0, x1, 1);
            Assert.Greater(next.sqrMagnitude, 0.01f, "đáp xong có ngay cú nảy tường");
        }

        [Test]
        public void Wall_GoalZ4_IsWide_AndItsZoneCoversAllOfIt()
        {
            Assert.GreaterOrEqual(Z4.MaxX - Z4.MinX, 7f, "bục đích Nảy tường rộng 7 ô (dễ đáp sau khi nảy)");
            var (x0, x1) = Z4Target();
            Assert.AreEqual(Z4.MinX + 0.3f, x0, 1e-3f);
            Assert.AreEqual(Z4.MaxX - 0.3f, x1, 1e-3f);
        }
    }
}
