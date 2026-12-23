using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;
using UnityEditor;
using UnityEngine;
using static Poinpy.Run.TutorialChunkLibrary;

namespace Poinpy.Tests
{
    public class TutorialChargesToleranceTests
    {
        private GameBalance balance;
        private List<ChunkDefinition> chunks;
        private StageLayout layout;
        private PlannerWorld world;
        private int surface;

        private float X0 => Z3.MinX + 0.5f;
        private float X1 => Z3.MaxX - 0.5f;
        private float Cap => Z4.S - TutorialDirector.AirApexMargin;

        [SetUp]
        public void SetUp()
        {
            balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            Assert.IsNotNull(balance);
            chunks = Create();
            layout = TutorialStageLayout.Build(chunks, TutorialStageLayout.Rules(balance));
            Assert.IsEmpty(layout.Errors);
            world = TutorialLaunchPlanner.FromLayout(layout, PlannerPhysics.From(balance, Physics2D.gravity.y));
            world.Physics.HalfWidth = 0.52f;
            world.Physics.BodyCenter = 0.59f;
            surface = TutorialAirLaunchPlanner.SurfaceIndex(world, Z3);
            Assert.GreaterOrEqual(surface, 0);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var c in chunks) Object.DestroyImmediate(c);
        }

        private bool PlanHop(Vector2 feet, out Vector2 hop) =>
            TutorialAirLaunchPlanner.TryPlanHop(world, feet, surface, X0, X1, Cap,
                TutorialDirector.AirFreezeRiseSpeed(balance), TutorialDirector.AirFreezeMinFeetY(balance), out hop);

        private PlannerOutcome Freeze(Vector2 feet, Vector2 hop) =>
            TutorialLaunchPlanner.SimulateToFreeze(world, feet, hop, TutorialDirector.AirFreezeRiseSpeed(balance), TutorialDirector.AirFreezeMinFeetY(balance));

        private bool Lands(PlannerOutcome o) => TutorialAirLaunchPlanner.AirLaunchLands(o, surface, X0, X1, Cap, world.Physics.BodyCenter)
                                                && o.Apex.y - world.Physics.BodyCenter >= Z3.S + TutorialAirLaunchPlanner.ApexClearance;

        [Test]
        public void DemoHop_LeansTowardTheTargetLedge()
        {
            var feet = TutorialAirLaunchPlanner.ZoneFeet(layout, ZoneLaunch);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Assert.IsTrue(PlanHop(feet, out var hop), "không có cú mẫu đầu");
            Debug.Log($"[ChargesHop] hop={hop} góc={Mathf.Atan2(hop.y, hop.x) * Mathf.Rad2Deg:0.0}° {watch.ElapsedMilliseconds} ms");
            Assert.Less(Z3.CenterX, feet.x, "bục đích nằm bên trái chỗ đứng");
            var tilt = Mathf.Atan2(hop.y, hop.x) * Mathf.Rad2Deg - 90f;
            Assert.GreaterOrEqual(tilt, 5f, "cú đầu phải nghiêng về phía bục đích (sang trái)");
            Assert.Less(tilt, 45f, "vẫn là cú phóng lên");
            var f = Freeze(feet, hop);
            Assert.IsTrue(f.Stopped, "cú đầu phải tới điểm đứng hình");
            Assert.Less(f.StopFeet.x, feet.x, "đứng hình gần bục đích hơn chỗ xuất phát");
        }

        [Test]
        public void DemoHop_PlannedStepByStep_IsTheSameHop_InManySmallSteps()
        {
            var feet = TutorialAirLaunchPlanner.ZoneFeet(layout, ZoneLaunch);
            Assert.IsTrue(PlanHop(feet, out var hop));
            var plan = new TutorialAirLaunchPlanner.HopPlan();
            var work = TutorialAirLaunchPlanner.PlanHop(world, feet, surface, X0, X1, Cap,
                TutorialDirector.AirFreezeRiseSpeed(balance), TutorialDirector.AirFreezeMinFeetY(balance), plan);
            var steps = 0;
            var slowest = 0.0;
            var watch = new System.Diagnostics.Stopwatch();
            while (true)
            {
                watch.Restart();
                var more = work.MoveNext();
                slowest = System.Math.Max(slowest, watch.Elapsed.TotalMilliseconds);
                if (!more) break;
                steps++;
            }
            Debug.Log($"[ChargesHopSteps] {steps} bước, bước lâu nhất {slowest:0.00} ms");
            Assert.IsTrue(plan.Found);
            Assert.AreEqual(hop, plan.Hop, "chia bước không được đổi cú mẫu");
            Assert.Greater(steps, 60, "đủ nhỏ để chia ra nhiều khung hình");
        }

        [Test]
        public void SecondShot_PlannedStepByStep_IsTheSameShot()
        {
            var feet = TutorialAirLaunchPlanner.ZoneFeet(layout, ZoneLaunch);
            Assert.IsTrue(PlanHop(feet, out var hop));
            var f = Freeze(feet, hop);
            Assert.IsTrue(TutorialAirLaunchPlanner.TryPlanAirShot(world, f.StopFeet, surface, X0, X1, Cap, out var drag, out var land, out var robust));
            var plan = new TutorialAirLaunchPlanner.AirShotPlan();
            var work = TutorialAirLaunchPlanner.PlanAirShot(world, f.StopFeet, surface, X0, X1, Cap, false, plan);
            var steps = 0;
            while (work.MoveNext()) steps++;
            Assert.IsTrue(plan.Found);
            Assert.AreEqual(drag, plan.Drag);
            Assert.AreEqual(land.LandX, plan.Landing.LandX);
            Assert.AreEqual(robust, plan.Robust);
            Assert.Greater(steps, 100);
        }

        [Test]
        public void SecondShot_FromTheDemoHop_LandsNearTheMiddle()
        {
            var feet = TutorialAirLaunchPlanner.ZoneFeet(layout, ZoneLaunch);
            Assert.IsTrue(PlanHop(feet, out var hop));
            var f = Freeze(feet, hop);
            Assert.IsTrue(f.Stopped);
            Assert.IsTrue(TutorialAirLaunchPlanner.TryPlanAirShot(world, f.StopFeet, surface, X0, X1, Cap, out var drag, out var land, out var robust));
            Debug.Log($"[ChargesAir] từ {f.StopFeet} kéo {drag} đáp x={land.LandX:0.00} (giữa {Z3.CenterX}) robust={robust}");
            Assert.IsTrue(robust);
            Assert.AreEqual(Z3.CenterX, land.LandX, 1f, "cú thứ hai đáp gần giữa bục");
        }

        [Test]
        public void BothShots_SurviveHandError_Plus_Minus8Degrees_And15PercentLength()
        {
            var feet = TutorialAirLaunchPlanner.ZoneFeet(layout, ZoneLaunch);
            Assert.IsTrue(PlanHop(feet, out var hop));
            var tried = 0;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            foreach (var hopHand in TutorialAirLaunchPlanner.HandErrors(hop, world.Physics.MaxDrag))
            {
                var f = Freeze(feet, hopHand);
                Assert.IsTrue(f.Stopped, $"cú đầu lệch {hopHand}: không tới điểm đứng hình");
                Assert.Less(f.StopFeet.y, Z3.S, $"cú đầu lệch {hopHand}: chưa được tự lên Z3");
                Assert.IsTrue(TutorialAirLaunchPlanner.TryPlanAirShot(world, f.StopFeet, surface, X0, X1, Cap, out var drag, out var land, out var robust),
                    $"cú đầu lệch {hopHand}: đứng hình ở {f.StopFeet} mà không có cú thứ hai");
                Assert.IsTrue(robust, $"cú đầu lệch {hopHand}: cú thứ hai không chịu được sai số tay");
                foreach (var airHand in TutorialAirLaunchPlanner.HandErrors(drag, world.Physics.MaxDrag))
                {
                    var o = TutorialLaunchPlanner.Simulate(world, f.StopFeet, airHand);
                    Assert.IsTrue(Lands(o),
                        $"cú đầu {hopHand} → đứng hình {f.StopFeet}, cú hai mẫu {drag} lệch thành {airHand}: đáp {(o.Landed ? $"bục {o.Surface} x={o.LandX:0.00}" : "trượt")}, đỉnh {o.Apex.y - world.Physics.BodyCenter:0.00}");
                    tried++;
                }
            }
            Debug.Log($"[ChargesTolerance] {tried} cặp lệch tay đều đáp Z3 ({watch.ElapsedMilliseconds} ms)");
            Assert.AreEqual(63 * 63, tried);
        }

        [Test]
        public void HandErrors_CoverTheCornersOfTheTolerance()
        {
            var drag = new Vector2(0f, 2f);
            var errors = TutorialAirLaunchPlanner.HandErrors(drag, world.Physics.MaxDrag).ToList();
            var angles = errors.Select(d => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f).ToList();
            var lengths = errors.Select(d => d.magnitude / drag.magnitude).ToList();
            Assert.AreEqual(-8f, angles.Min(), 1e-3f);
            Assert.AreEqual(8f, angles.Max(), 1e-3f);
            Assert.AreEqual(0.85f, lengths.Min(), 1e-3f);
            Assert.AreEqual(1.15f, lengths.Max(), 1e-3f);
        }

        [Test]
        public void SecondShot_FromAStraightUpHop_IsStillPlannedAndRobust()
        {
            var feet = TutorialAirLaunchPlanner.ZoneFeet(layout, ZoneLaunch);
            var f = Freeze(feet, new Vector2(0f, world.Physics.MaxDrag));
            Assert.IsTrue(f.Stopped);
            Assert.IsTrue(TutorialAirLaunchPlanner.TryPlanAirShot(world, f.StopFeet, surface, X0, X1, Cap, out var drag, out _, out var robust));
            Assert.IsTrue(robust, "phóng thẳng đứng (không theo tay) vẫn có cú thứ hai chịu được sai số");
            Assert.IsTrue(TutorialAirLaunchPlanner.SurvivesHandError(world, f.StopFeet, drag, Lands));
        }
    }
}
