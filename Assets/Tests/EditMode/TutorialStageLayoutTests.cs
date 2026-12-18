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
        public void SurfaceGaps_AreClimbableInOneLaunch()
        {
            var tops = world.Surfaces.Select(s => s.S).Distinct().OrderBy(s => s).ToList();
            for (var i = 1; i < tops.Count; i++)
                Assert.LessOrEqual(tops[i] - tops[i - 1], balance.maxPlatformGap + 1e-3f, $"khoảng trống {tops[i - 1]} → {tops[i]}");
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

        [Test]
        public void Charges_Z2ToZ3_NeedsTwoLaunchesAndOneIsNotEnough()
        {
            Assert.IsFalse(SingleLaunch(ZoneFeet(ZoneLaunch), Z3, Z3.MinX + 0.3f, Z3.MaxX - 0.3f), "Z2→Z3 phải cần 2 lượt");
            Assert.IsTrue(TwoLaunches(ZoneFeet(ZoneLaunch), Z3, Z3.MinX + 0.3f, Z3.MaxX - 0.3f, null));
        }

        [Test]
        public void Charges_FloorToZ3_OneLaunchIsNotEnough()
        {
            Assert.IsFalse(SingleLaunch(ZoneFeet(ZoneStart), Z3, Z3.MinX + 0.3f, Z3.MaxX - 0.3f), "rơi về sàn rồi cũng không lên Z3 bằng 1 cú");
        }

        [Test]
        public void Charges_ThinToZ3_OneGroundLaunchWorks_SoTheDrillOnZ3IsNeeded()
        {
            var feet = new Vector2(Thin.CenterX, Thin.S);
            Assert.IsTrue(SingleLaunch(feet, Z3, Z3.MinX + 0.5f, Z3.MaxX - 0.5f), "đường Z2→Thin→Z3 không cần phóng trên không");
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
        public void Charges_DrillOnZ3_HopThenAirLaunch_LandsBackOnZ3_NeverOnZ4()
        {
            var surface = SurfaceOf(Z3);
            var z4 = SurfaceOf(Z4);
            var feet = ZoneFeet(ZoneCharges);
            Assert.IsTrue(TutorialAirLaunchPlanner.TryPlan(world, feet, surface, Z3.MinX + 0.5f, Z3.MaxX - 0.5f, Z4Cap, out var plan),
                "trên Z3: nhảy lên rồi phóng trên không phải đáp lại Z3 được");
            Assert.AreEqual(surface, plan.Landing.Surface);
            Assert.Less(plan.HopApexFeet.y, Z4.S, "cú nhảy tại chỗ không chạm tới Z4");
            Assert.Less(plan.Landing.Apex.y - world.Physics.BodyCenter, Z4.S, "cú phóng trên không không vượt Z4");

            var hopAlone = TutorialLaunchPlanner.Simulate(world, feet, plan.Hop);
            Assert.IsTrue(hopAlone.Landed);
            Assert.AreNotEqual(z4, hopAlone.Surface, "nhảy mà quên phóng trên không cũng không lên Z4");
        }

        [Test]
        public void Charges_GestureDemos_FoundQuickly_ForClimbAndDrill()
        {
            var surface = SurfaceOf(Z3);
            foreach (var zone in new[] { ZoneLaunch, ZoneCharges })
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                Assert.IsTrue(TutorialAirLaunchPlanner.TryPlan(world, ZoneFeet(zone), surface, Z3.MinX + 0.5f, Z3.MaxX - 0.5f, Z4Cap, out var plan,
                    TutorialDirector.DemoHopSpread, TutorialDirector.DemoGoodMargin), $"zone {zone}: không có cử chỉ mẫu");
                Assert.Greater(plan.AirDrag.sqrMagnitude, 0.01f);
                Debug.Log($"[AirDemo] zone {zone}: hop={plan.Hop} air={plan.AirDrag} {watch.ElapsedMilliseconds} ms");
            }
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
    }
}
