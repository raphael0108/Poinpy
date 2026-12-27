using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;
using UnityEditor;

namespace Poinpy.Tests
{
    public class TutorialNoteLandingTests
    {
        private const float Dt = 0.05f;

        private GameBalance balance;

        [SetUp]
        public void SetUp()
        {
            balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            Assert.IsNotNull(balance);
        }

        private TutorialFlow Begin(TutorialStepId first)
        {
            var flow = new TutorialFlow(TutorialSteps.CreateDefault(balance)) { NoteLandWaitSeconds = balance.tutorialNoteLandWaitSeconds };
            flow.Begin((int)first, TutorialSteps.StepCount - 1);
            return flow;
        }

        private static void Run(TutorialFlow flow, float seconds)
        {
            for (var t = 0f; t < seconds - 1e-4f; t += Dt) flow.Tick(Dt);
        }

        [Test]
        public void ShippedAsset_WaitsAtMostThreeSeconds()
        {
            Assert.AreEqual(3f, balance.tutorialNoteLandWaitSeconds, 1e-4f);
        }

        [TestCase(TutorialStepId.Fruit, TutorialStepId.Combo)]
        [TestCase(TutorialStepId.Combo, TutorialStepId.Stomp)]
        public void NoteTimesOutWhileAirborne_WaitsForLanding_ThenAdvances(TutorialStepId note, TutorialStepId next)
        {
            var flow = Begin(note);
            var seconds = flow.Current.noteSeconds;
            flow.PlayerAirborne = true;
            Run(flow, seconds + 1f);
            Assert.AreEqual(note, flow.Current.id, "hết giờ khi mèo đang bay: chưa chuyển bước");
            Assert.IsTrue(flow.WaitingForLanding);

            flow.PlayerAirborne = false;
            flow.Tick(Dt);
            Assert.AreEqual(next, flow.Current.id, "đáp xuống: chuyển bước");
            Assert.IsFalse(flow.WaitingForLanding);
        }

        [Test]
        public void NoteTimesOutWhileAirborne_AdvancesOnTheLandingSignal()
        {
            var flow = Begin(TutorialStepId.Fruit);
            flow.PlayerAirborne = true;
            Run(flow, flow.Current.noteSeconds + 0.5f);
            Assert.AreEqual(TutorialStepId.Fruit, flow.Current.id);

            flow.PlayerAirborne = false;
            flow.Notify(new TutorialSignal(TutorialSignalKind.Landed));
            Assert.AreEqual(TutorialStepId.Combo, flow.Current.id);
        }

        [Test]
        public void NoteTimesOutWhileAirborne_AdvancesAnywayAfterThreeMoreSeconds()
        {
            var flow = Begin(TutorialStepId.Fruit);
            var seconds = flow.Current.noteSeconds;
            flow.PlayerAirborne = true;
            Run(flow, seconds + flow.NoteLandWaitSeconds - 0.2f);
            Assert.AreEqual(TutorialStepId.Fruit, flow.Current.id, "chưa đủ 3 giây chờ thêm");
            Run(flow, 0.4f);
            Assert.AreEqual(TutorialStepId.Combo, flow.Current.id, "quá 3 giây thì tự chuyển dù mèo vẫn bay");
        }

        [Test]
        public void NoteTappedWhileAirborne_WaitsForLanding_ThenAdvances()
        {
            var flow = Begin(TutorialStepId.Fruit);
            Run(flow, flow.Current.minShowSeconds + 0.1f);
            flow.PlayerAirborne = true;
            flow.Notify(new TutorialSignal(TutorialSignalKind.Confirm));
            Assert.AreEqual(TutorialStepId.Fruit, flow.Current.id, "chạm khi đang bay: chưa chuyển");
            Run(flow, 0.5f);
            Assert.AreEqual(TutorialStepId.Fruit, flow.Current.id);
            flow.PlayerAirborne = false;
            flow.Tick(Dt);
            Assert.AreEqual(TutorialStepId.Combo, flow.Current.id);
        }

        [Test]
        public void NoteOnTheGround_AdvancesOnTimeoutAsBefore()
        {
            var flow = Begin(TutorialStepId.Fruit);
            var seconds = flow.Current.noteSeconds;
            Run(flow, seconds - 0.2f);
            Assert.AreEqual(TutorialStepId.Fruit, flow.Current.id);
            Run(flow, 0.3f);
            Assert.AreEqual(TutorialStepId.Combo, flow.Current.id);
        }

        [Test]
        public void ClimbingPastTheNextGoal_StillAdvancesImmediately_EvenWhileAirborne()
        {
            var flow = Begin(TutorialStepId.Fruit);
            flow.PlayerAirborne = true;
            var above = TutorialChunkLibrary.ZoneSurface(TutorialChunkLibrary.ZoneFruit) + 1;
            flow.Notify(new TutorialSignal(TutorialSignalKind.HeightReached, -1, above));
            Assert.AreNotEqual(TutorialStepId.Fruit, flow.Current.id, "leo vượt bục đích: chuyển bước như cũ");
        }

        [Test]
        public void Finale_IsNotHeldByFlight()
        {
            var flow = Begin(TutorialStepId.Complete);
            var finished = false;
            flow.Finished += _ => finished = true;
            flow.PlayerAirborne = true;
            Run(flow, flow.Current.noteSeconds + 0.2f);
            Assert.IsTrue(finished, "màn kết không chờ mèo đáp");
        }
    }
}
