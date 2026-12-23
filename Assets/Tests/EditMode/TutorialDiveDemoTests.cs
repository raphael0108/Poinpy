using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;
using UnityEditor;
using UnityEngine;
using static Poinpy.Run.TutorialChunkLibrary;

namespace Poinpy.Tests
{
    public class TutorialDiveDemoTests
    {
        private GameBalance balance;
        private List<ChunkDefinition> chunks;
        private StageLayout layout;
        private PlannerWorld world;
        private DiveCourse course;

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
            course = TutorialDivePlanner.Course(world, Z4, Z5, TutorialDirector.DiveHintMaxRise(balance), TutorialDirector.DiveGoalMinSeconds(balance));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var c in chunks) Object.DestroyImmediate(c);
        }

        private static IEnumerable<float> Z4Spots()
        {
            for (var x = Z4.MinX + 0.6f; x <= Z4.MaxX - 0.4f + 1e-3f; x += 0.5f) yield return x;
        }

        private void AssertShotSurvivesHandError(Vector2 feet, Vector2 drag, string tag)
        {
            foreach (var d in TutorialAirLaunchPlanner.HandErrors(drag, world.Physics.MaxDrag))
            {
                var t = TutorialDivePlanner.TraceDrag(course, feet, d);
                Assert.IsTrue(t.Entered, $"{tag}: lệch tay {d} không bao giờ ở phía trên Z5 lúc gần đỉnh.");
                Assert.GreaterOrEqual(t.Seconds, course.MinSeconds, $"{tag}: lệch tay {d}: khoảng dậm trúng bục quá ngắn ({t.Seconds:0.000}s).");
                Assert.IsTrue(t.EnterFeet.x >= Z5.MinX && t.EnterFeet.x <= Z5.MaxX && t.EnterFeet.y > Z5.S,
                    $"{tag}: lệch tay {d}: vòng chạm hiện ở {t.EnterFeet}, dậm thẳng xuống không trúng Z5.");
            }
        }

        [Test]
        public void Balance_GoalSlowMo_IsSlowerThanTheGeneralDiveSlowMo_AndLastsAtLeast08RealSeconds()
        {
            Assert.Less(balance.tutorialDiveGoalSlowMoScale, balance.tutorialDiveSlowMoScale);
            Assert.Greater(balance.tutorialDiveGoalMinSlowMoScale, 0f);
            Assert.LessOrEqual(balance.tutorialDiveGoalMinSlowMoScale, balance.tutorialDiveGoalSlowMoScale);
            Assert.GreaterOrEqual(balance.tutorialDiveGoalRingRealSeconds, 0.8f);
            Assert.GreaterOrEqual(course.MinSeconds / balance.tutorialDiveGoalSlowMoScale, balance.tutorialDiveGoalRingRealSeconds,
                "cú mẫu phải để vòng chạm hiện đủ lâu (thời gian thực) ở mức slow-mo trên bục.");
        }

        [Test]
        public void Course_HasAStepTarget_NearTheRightEdgeOfZ4()
        {
            Assert.IsTrue(course.HasStepRange, "không có chỗ nào trên Z4 phóng chắc chắn lên phía trên Z5.");
            Assert.LessOrEqual(course.StepX0, course.StepX1);
            Assert.LessOrEqual(course.StepX1, Z4.MaxX - 0.1f, "chỗ đứng phải còn trên Z4.");
        }

        [Test]
        public void DemoShot_ApexIsAboveTheGoal_AndHigherThanJustClearingIt()
        {
            var feet = new Vector2(course.StepX1, Z4.S);
            var plan = TutorialDivePlanner.PlanLaunch(course, feet);
            Assert.AreEqual(DiveLaunchKind.Shot, plan.Kind);
            Assert.IsTrue(plan.Robust);
            var t = TutorialDivePlanner.TraceDrag(course, feet, plan.Drag);
            Assert.IsTrue(TutorialDivePlanner.ApexOverGoal(course, t), $"đỉnh {t.Apex} không ở phía trên Z5.");
            Assert.GreaterOrEqual(t.Apex.y, Z5.S + 0.8f, $"đỉnh {t.Apex.y:0.00} quá sát mặt Z5 – mèo gần như đáp thẳng.");
            Assert.GreaterOrEqual(t.Seconds, course.MinSeconds);
        }

        private void AssertStepNeverFallsOff(Vector2 feet, Vector2 step, string tag)
        {
            foreach (var d in TutorialAirLaunchPlanner.HandErrors(step, world.Physics.MaxDrag))
            {
                var o = TutorialLaunchPlanner.Simulate(world, feet, d);
                Assert.IsTrue(TutorialDivePlanner.StepStaysOnStart(course, o),
                    $"{tag}: bước lệch tay {d} đáp {(o.Landed ? o.LandX.ToString("0.00") : "-")} – rơi khỏi Z4.");
            }
            var nominal = TutorialLaunchPlanner.Simulate(world, feet, step).LandX;
            Assert.IsTrue(TutorialDivePlanner.InStepRange(course, nominal), $"{tag}: bước đúng bàn tay đáp {nominal:0.00} ngoài vùng phóng tốt.");
        }

        [Test]
        public void EverySpotInTheGoodRange_DemoIsAShotAboveZ5_ThatSurvivesHandError()
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var plans = 0;
            for (var x = course.StepX0; x <= course.StepX1 + 1e-3f; x += 0.05f)
            {
                var feet = new Vector2(x, Z4.S);
                var plan = TutorialDivePlanner.PlanLaunch(course, feet);
                plans++;
                Assert.AreEqual(DiveLaunchKind.Shot, plan.Kind, $"x={x:0.00}");
                Assert.IsTrue(plan.Robust, $"x={x:0.00}: cú bay lên Z5 không chịu được lệch tay.");
                AssertShotSurvivesHandError(feet, plan.Drag, $"x={x:0.00}");
            }
            Assert.Less(watch.Elapsed.TotalMilliseconds / plans, 60.0, "mỗi lần tính cú mẫu phải nhanh (tính lúc mèo vừa đáp).");
        }

        [Test]
        public void FromEverySpotOnZ4_StepsNeverFallOff_AndFollowingTheHandEndsInAShotAboveZ5()
        {
            foreach (var x in Z4Spots())
            {
                var feet = new Vector2(x, Z4.S);
                var tag = $"x={x:0.00}";
                for (var launch = 1; ; launch++)
                {
                    Assert.LessOrEqual(launch, 3, $"{tag}: quá 2 cú bước trước khi bay lên Z5.");
                    var plan = TutorialDivePlanner.PlanLaunch(course, feet);
                    if (plan.Kind == DiveLaunchKind.Step)
                    {
                        AssertStepNeverFallsOff(feet, plan.Drag, $"{tag} (cú {launch})");
                        feet = new Vector2(TutorialLaunchPlanner.Simulate(world, feet, plan.Drag).LandX, Z4.S);
                        continue;
                    }
                    Assert.AreEqual(DiveLaunchKind.Shot, plan.Kind, $"{tag} (cú {launch} từ {feet.x:0.00})");
                    var t = TutorialDivePlanner.TraceDrag(course, feet, plan.Drag);
                    Assert.IsTrue(t.Entered && t.Seconds >= course.MinSeconds && TutorialDivePlanner.ApexOverGoal(course, t),
                        $"{tag} (cú {launch} từ {feet.x:0.00}): cú mẫu không đưa đỉnh lên phía trên Z5.");
                    break;
                }
            }
        }

        [Test]
        public void FromTheZ4Respawn_DemoIsAHighShotWithItsApexAboveZ5()
        {
            var feet = TutorialAirLaunchPlanner.ZoneFeet(layout, ZoneWall) + new Vector2(0.059f, 0f);
            var plan = TutorialDivePlanner.PlanLaunch(course, feet);
            Assert.AreEqual(DiveLaunchKind.Shot, plan.Kind);
            var t = TutorialDivePlanner.TraceDrag(course, feet, plan.Drag);
            Assert.IsTrue(t.Entered && t.Seconds >= course.MinSeconds, $"cú mẫu từ chỗ hồi sinh không có lúc dậm trúng Z5 ({t.Seconds:0.000}s).");
            Assert.IsTrue(TutorialDivePlanner.ApexOverGoal(course, t), $"đỉnh {t.Apex} không ở phía trên Z5.");
            Assert.GreaterOrEqual(t.Apex.y, Z5.S + 0.8f, $"đỉnh {t.Apex.y:0.00} quá sát mặt Z5.");
        }

        [Test]
        public void StandingOnTheGoal_DemoIsAStraightPullDown_AndPassesAboveTheGoal()
        {
            for (var x = Z5.MinX + 0.2f; x <= 5f - world.Physics.HalfWidth + 1e-3f; x += 0.4f)
            {
                var feet = new Vector2(x, Z5.S);
                var plan = TutorialDivePlanner.PlanLaunch(course, feet);
                Assert.AreEqual(DiveLaunchKind.StraightUp, plan.Kind, $"x={x:0.00}");
                Assert.AreEqual(0f, plan.Drag.x, 1e-5f, $"x={x:0.00}: phải kéo thẳng xuống.");
                Assert.AreEqual(world.Physics.MaxDrag, plan.Drag.y, 1e-5f, $"x={x:0.00}: kéo hết cỡ để phóng cao.");
                var t = TutorialDivePlanner.TraceDrag(course, feet, plan.Drag);
                Assert.IsTrue(t.Entered && t.Seconds >= course.MinSeconds, $"x={x:0.00}: không có lúc dậm trúng Z5.");
            }
        }

        [Test]
        public void StraightUpFromTheZ4Respawn_NeverAboveTheGoal_SoTheRingShowsRightAway()
        {
            var feet = TutorialAirLaunchPlanner.ZoneFeet(layout, ZoneWall);
            var t = TutorialDivePlanner.TraceDrag(course, feet, new Vector2(0f, world.Physics.MaxDrag));
            Assert.IsFalse(t.Entered);
        }
    }
}
