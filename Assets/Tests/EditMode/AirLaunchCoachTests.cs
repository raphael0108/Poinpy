using NUnit.Framework;
using Poinpy.Run;
using static Poinpy.Run.TutorialChunkLibrary;

namespace Poinpy.Tests
{
    public class AirLaunchCoachTests
    {
        private static AirLaunchCoach Coach()
        {
            var coach = new AirLaunchCoach(Z3.S);
            coach.Begin();
            return coach;
        }

        private static AirLaunchOutcome FailLow(AirLaunchCoach coach, int height = 4)
        {
            coach.OnLaunched(true);
            return coach.OnLanded(height);
        }

        [Test]
        public void NoFailures_NoHint_EvenWhileAirborne()
        {
            var coach = Coach();
            Assert.AreEqual(0, coach.Failures);
            Assert.AreEqual(AirLaunchHint.None, coach.Hint, "đứng yên: không gợi ý");
            coach.OnLaunched(true);
            Assert.AreEqual(AirLaunchHint.None, coach.Hint, "lần thử đầu: để người chơi tự thử");
            Assert.AreEqual(AirLaunchGuidance.Intro, coach.Guidance);
        }

        [Test]
        public void RightFirstTime_NoFailure_NoHint()
        {
            var coach = Coach();
            coach.OnLaunched(true);
            coach.OnLaunched(false);
            Assert.AreEqual(AirLaunchHint.None, coach.Hint);
            Assert.AreEqual(AirLaunchOutcome.Succeeded, coach.OnLanded(Z3.S));
            Assert.AreEqual(0, coach.Failures);
            Assert.AreEqual(AirLaunchGuidance.Intro, coach.Guidance);
        }

        [Test]
        public void OneFailure_Apologizes_ThenHintNearApexOnNextAttempt_UntilAirLaunch()
        {
            var coach = Coach();
            Assert.AreEqual(AirLaunchOutcome.Failed, FailLow(coach, Z2.S));
            Assert.AreEqual(1, coach.Failures);
            Assert.AreEqual(AirLaunchGuidance.Apology, coach.Guidance, "thất bại đầu: câu xin lỗi");
            Assert.AreEqual(AirLaunchHint.None, coach.Hint, "đã đáp: chưa có lần thử mới");

            coach.OnLaunched(true);
            Assert.AreEqual(AirLaunchHint.NearApex, coach.Hint);
            coach.OnLaunched(false);
            Assert.AreEqual(AirLaunchHint.None, coach.Hint, "phóng trên không xong: tắt gợi ý");
            Assert.AreEqual(AirLaunchOutcome.Succeeded, coach.OnLanded(Z3.S));
            Assert.AreEqual(1, coach.Failures);
        }

        [Test]
        public void SecondFailure_SwitchesToTheShortReminder()
        {
            var coach = Coach();
            FailLow(coach, Z2.S);
            FailLow(coach, Z2.S);
            Assert.AreEqual(AirLaunchGuidance.Reminder, coach.Guidance, "câu xin lỗi chỉ nói một lần");
        }

        [Test]
        public void ThreeFailures_HintFromTheGroundLaunch()
        {
            var coach = Coach();
            FailLow(coach, Floor.S);
            FailLow(coach, Z2.S);
            coach.OnLaunched(true);
            Assert.AreEqual(AirLaunchHint.NearApex, coach.Hint, "2 lần: vẫn chờ gần đỉnh");
            coach.OnLanded(Z2.S);
            Assert.AreEqual(3, coach.Failures);

            coach.OnLaunched(true);
            Assert.AreEqual(AirLaunchHint.FromLaunch, coach.Hint);
        }

        [Test]
        public void AirLaunchThatFallsShort_IsNotAFailure()
        {
            var coach = Coach();
            coach.OnLaunched(true);
            coach.OnLaunched(false);
            Assert.AreEqual(AirLaunchOutcome.None, coach.OnLanded(Z2.S));
            Assert.AreEqual(0, coach.Failures);
            Assert.AreEqual(AirLaunchGuidance.Intro, coach.Guidance);
        }

        [Test]
        public void LandingAboveTheGoal_IsNotAFailure()
        {
            var coach = Coach();
            coach.OnLaunched(true);
            Assert.AreEqual(AirLaunchOutcome.None, coach.OnLanded(Z4.S));
            Assert.AreEqual(0, coach.Failures);
        }

        [Test]
        public void DiedAndRespawned_CountsAsFailure_AndKeepsTheCount()
        {
            var coach = Coach();
            FailLow(coach, Z2.S);
            coach.OnLaunched(true);
            coach.OnDied();
            Assert.AreEqual(2, coach.Failures, "chết là một lần thất bại, số đếm giữ qua hồi sinh");
            Assert.IsFalse(coach.AttemptActive);
            Assert.AreEqual(AirLaunchHint.None, coach.Hint, "đang hồi sinh: không gợi ý");
            coach.OnLaunched(true);
            Assert.AreEqual(AirLaunchHint.NearApex, coach.Hint);
        }

        [Test]
        public void FirstFailureByDeath_AlsoApologizes()
        {
            var coach = Coach();
            coach.OnLaunched(true);
            coach.OnDied();
            Assert.AreEqual(1, coach.Failures);
            Assert.AreEqual(AirLaunchGuidance.Apology, coach.Guidance);
        }

        [Test]
        public void Begin_ResetsEverything_ForLessonOrReplay()
        {
            var coach = Coach();
            FailLow(coach, Z2.S);
            FailLow(coach, Z2.S);
            coach.OnLaunched(true);
            coach.Begin();
            Assert.AreEqual(0, coach.Failures);
            Assert.IsFalse(coach.AttemptActive);
            Assert.AreEqual(AirLaunchHint.None, coach.Hint);
            Assert.AreEqual(AirLaunchGuidance.Intro, coach.Guidance);
        }

        [Test]
        public void LandingWithoutLaunch_IsIgnored()
        {
            var coach = Coach();
            Assert.AreEqual(AirLaunchOutcome.None, coach.OnLanded(Z2.S));
            Assert.AreEqual(0, coach.Failures);
        }
    }
}
