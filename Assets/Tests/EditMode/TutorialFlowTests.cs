using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Run;

namespace Poinpy.Tests
{
    public class TutorialFlowTests
    {
        private static TutorialSignal S(TutorialSignalKind k, int zone = -1, int value = 0) => new TutorialSignal(k, zone, value);

        private static TutorialStepSpec Spec(TutorialStepId id, bool ordered, float minShow, params TutorialRequirement[] reqs) =>
            new TutorialStepSpec { id = id, ordered = ordered, minShowSeconds = minShow, requirements = reqs };

        private static List<TutorialStepSpec> Two(bool ordered = false, float minShow = 0f) => new List<TutorialStepSpec>
        {
            Spec(TutorialStepId.Launch, ordered, minShow,
                TutorialRequirement.Of(TutorialSignalKind.Launched), TutorialRequirement.Of(TutorialSignalKind.Landed, 1, 7)),
            Spec(TutorialStepId.Fruit, false, minShow, TutorialRequirement.Of(TutorialSignalKind.Confirm)),
        };

        [Test]
        public void SignalsForOtherSteps_AreIgnored()
        {
            var flow = new TutorialFlow(Two());
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Confirm));
            flow.Notify(S(TutorialSignalKind.Landed, 3));
            Assert.AreEqual(0, flow.Index);
            Assert.AreEqual(0, flow.Progress(1));
        }

        [Test]
        public void AllRequirements_Needed_AnyOrder()
        {
            var flow = new TutorialFlow(Two());
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Landed, 7));
            Assert.AreEqual(0, flow.Index);
            flow.Notify(S(TutorialSignalKind.Launched));
            Assert.AreEqual(1, flow.Index);
        }

        [Test]
        public void Ordered_RequiresSequence()
        {
            var flow = new TutorialFlow(Two(ordered: true));
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Landed, 7));
            flow.Notify(S(TutorialSignalKind.Launched));
            Assert.AreEqual(0, flow.Index);
            flow.Notify(S(TutorialSignalKind.Landed, 7));
            Assert.AreEqual(1, flow.Index);
        }

        [Test]
        public void ZoneId_MustMatch()
        {
            var flow = new TutorialFlow(Two());
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Launched));
            flow.Notify(S(TutorialSignalKind.Landed, 6));
            Assert.AreEqual(0, flow.Index);
            flow.Notify(S(TutorialSignalKind.Landed, 7));
            Assert.AreEqual(1, flow.Index);
        }

        [Test]
        public void Count_MustReach()
        {
            var steps = new List<TutorialStepSpec>
            {
                Spec(TutorialStepId.Fruit, false, 0f, TutorialRequirement.Of(TutorialSignalKind.FruitCollected, 3)),
            };
            var flow = new TutorialFlow(steps);
            var finished = 0;
            flow.Finished += _ => finished++;
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.FruitCollected));
            flow.Notify(S(TutorialSignalKind.FruitCollected));
            Assert.AreEqual(2, flow.Progress(0));
            Assert.AreEqual(0, finished);
            flow.Notify(S(TutorialSignalKind.FruitCollected));
            Assert.AreEqual(1, finished);
        }

        [Test]
        public void MinValue_FiltersCombo()
        {
            var steps = new List<TutorialStepSpec>
            {
                Spec(TutorialStepId.Combo, false, 0f, TutorialRequirement.Of(TutorialSignalKind.FruitCollected, 1, -1, 2)),
            };
            var flow = new TutorialFlow(steps);
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.FruitCollected, -1, 1));
            Assert.IsTrue(flow.IsRunning);
            flow.Notify(S(TutorialSignalKind.FruitCollected, -1, 2));
            Assert.IsTrue(flow.IsFinished);
        }

        [Test]
        public void Died_ResetsCounts_ExceptKeepOnReset_AndRaisesStepReset()
        {
            var steps = new List<TutorialStepSpec>
            {
                Spec(TutorialStepId.Fruit, false, 0f,
                    TutorialRequirement.Of(TutorialSignalKind.FruitCollected, 3, keepOnReset: true),
                    TutorialRequirement.Of(TutorialSignalKind.Landed, 2)),
            };
            var flow = new TutorialFlow(steps);
            var resets = 0;
            flow.StepReset += _ => resets++;
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.FruitCollected));
            flow.Notify(S(TutorialSignalKind.Landed));
            flow.Notify(S(TutorialSignalKind.Died));
            Assert.AreEqual(1, resets);
            Assert.AreEqual(1, flow.Progress(0), "quả đã ăn giữ nguyên");
            Assert.AreEqual(0, flow.Progress(1));
            Assert.IsTrue(flow.IsRunning, "chết không kết thúc tutorial");
            Assert.AreEqual(0, flow.Index);
        }

        [Test]
        public void MinShowSeconds_DelaysCompletionUntilTick()
        {
            var flow = new TutorialFlow(Two(minShow: 1f));
            var completed = new List<TutorialStepId>();
            flow.StepCompleted += s => completed.Add(s.id);
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Launched));
            flow.Notify(S(TutorialSignalKind.Landed, 7));
            Assert.AreEqual(0, flow.Index, "chưa đủ thời gian đọc");
            flow.Tick(0.5f);
            Assert.AreEqual(0, flow.Index);
            flow.Tick(0.6f);
            Assert.AreEqual(1, flow.Index);
            CollectionAssert.AreEqual(new[] { TutorialStepId.Launch }, completed);
        }

        [Test]
        public void Finished_FiresExactlyOnce_AndNotifyAfterwardsIgnored()
        {
            var flow = new TutorialFlow(Two());
            var finished = new List<bool>();
            flow.Finished += finished.Add;
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Launched));
            flow.Notify(S(TutorialSignalKind.Landed, 7));
            flow.Notify(S(TutorialSignalKind.Confirm));
            flow.Notify(S(TutorialSignalKind.Confirm));
            flow.Skip();
            CollectionAssert.AreEqual(new[] { false }, finished);
            Assert.IsNull(flow.Current);
        }

        [Test]
        public void Skip_FinishesOnce_WithSkippedTrue()
        {
            var flow = new TutorialFlow(Two());
            var finished = new List<bool>();
            flow.Finished += finished.Add;
            flow.Begin();
            flow.Skip();
            flow.Skip();
            CollectionAssert.AreEqual(new[] { true }, finished);
            Assert.IsTrue(flow.Skipped);
        }

        [Test]
        public void Begin_Range_StopsAtLastStep()
        {
            var flow = new TutorialFlow(TutorialSteps.CreateDefault());
            var started = new List<int>();
            flow.StepStarted += s => started.Add((int)s.id);
            flow.Begin((int)TutorialStepId.Charges, (int)TutorialStepId.WallBounce);
            Assert.AreEqual(2, flow.Index);
            flow.Notify(S(TutorialSignalKind.Landed, 3));
            flow.Tick(10f);
            Assert.AreEqual(2, flow.Index);
            flow.Notify(S(TutorialSignalKind.Launched, -1, 0));
            flow.Notify(S(TutorialSignalKind.Landed, 3));
            flow.Tick(10f);
            Assert.AreEqual(3, flow.Index);
            flow.Notify(S(TutorialSignalKind.WallBounced));
            flow.Notify(S(TutorialSignalKind.Landed, 4));
            flow.Tick(10f);
            Assert.IsTrue(flow.IsFinished);
            CollectionAssert.AreEqual(new[] { 2, 3 }, started);
        }

        [Test]
        public void Charges_GroundLaunchDoesNotCount()
        {
            var flow = new TutorialFlow(TutorialSteps.CreateDefault());
            flow.Begin((int)TutorialStepId.Charges, (int)TutorialStepId.Charges);
            flow.Notify(S(TutorialSignalKind.Launched, -1, 1));
            flow.Notify(S(TutorialSignalKind.Landed, 3));
            flow.Tick(10f);
            Assert.IsTrue(flow.IsRunning);
        }

        [Test]
        public void DefaultSteps_FullPlaythrough_ReachesEnd()
        {
            var steps = TutorialSteps.CreateDefault();
            var flow = new TutorialFlow(steps);
            var finishedSkipped = new List<bool>();
            flow.Finished += finishedSkipped.Add;
            flow.Begin();
            for (var i = 0; i < steps.Count && flow.IsRunning; i++)
            {
                var step = flow.Current;
                foreach (var req in step.requirements)
                    for (var n = 0; n < req.count; n++)
                    {
                        var value = req.minValue != int.MinValue ? req.minValue : req.maxValue != int.MaxValue ? req.maxValue : 0;
                        flow.Notify(new TutorialSignal(req.kind, req.zoneId, value));
                    }
                flow.Tick(5f);
            }
            CollectionAssert.AreEqual(new[] { false }, finishedSkipped);
        }

        private static TutorialStepSpec Note(TutorialStepId id, float seconds = 2.5f, float minShow = 0.5f, int goalZone = -1) =>
            new TutorialStepSpec
            {
                id = id, isNote = true, noteSeconds = seconds, minShowSeconds = minShow, noteGoalZoneId = goalZone,
                requirements = new[] { TutorialRequirement.Of(TutorialSignalKind.Confirm) },
            };

        private static TutorialStepSpec Goal(TutorialStepId id, int zone) =>
            Spec(id, false, 0f, TutorialRequirement.Of(TutorialSignalKind.Landed, 1, zone));

        [Test]
        public void Note_AutoAdvances_AfterNoteSeconds_WithoutAnyAction()
        {
            var flow = new TutorialFlow(new List<TutorialStepSpec> { Note(TutorialStepId.Fruit), Goal(TutorialStepId.Stomp, 8) });
            flow.Begin();
            flow.Tick(2.4f);
            Assert.AreEqual(0, flow.Index, "chưa đủ 2.5s");
            flow.Tick(0.2f);
            Assert.AreEqual(1, flow.Index, "tự chuyển sau ~2.5s");
        }

        [Test]
        public void Note_Tap_Dismisses_AfterMinShow()
        {
            var flow = new TutorialFlow(new List<TutorialStepSpec> { Note(TutorialStepId.Fruit), Goal(TutorialStepId.Stomp, 8) });
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Confirm));
            Assert.AreEqual(0, flow.Index, "chạm quá sớm (< minShow) không đóng thẻ");
            flow.Tick(0.6f);
            Assert.AreEqual(1, flow.Index);
        }

        [Test]
        public void Note_DoesNotBlock_OtherSignals_AndIsNotConfirmOnly()
        {
            var note = Note(TutorialStepId.Fruit);
            Assert.IsFalse(note.IsConfirmOnly);
            var flow = new TutorialFlow(new List<TutorialStepSpec> { note, Goal(TutorialStepId.Stomp, 8) });
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.FruitCollected));
            flow.Notify(S(TutorialSignalKind.Landed, 6));
            Assert.AreEqual(0, flow.Index, "thẻ chỉ qua theo thời gian/chạm, không do thao tác");
        }

        [Test]
        public void StrictNotes_WaitForGoalZone_ThenTimeout()
        {
            var flow = new TutorialFlow(new List<TutorialStepSpec>
                { Note(TutorialStepId.Fruit, goalZone: 6), Note(TutorialStepId.Combo, goalZone: 7) }) { StrictNotes = true };
            flow.Begin();
            flow.Tick(10f);
            Assert.AreEqual(0, flow.Index, "bài luyện tập: chưa đáp Z6 thì thẻ chưa qua");
            flow.Notify(S(TutorialSignalKind.Landed, 6));
            Assert.AreEqual(1, flow.Index);
            flow.Tick(10f);
            Assert.AreEqual(1, flow.Index, "chưa đáp Z7");
            flow.Notify(S(TutorialSignalKind.Landed, 7));
            Assert.IsTrue(flow.IsFinished);
        }

        [Test]
        public void StrictNotes_GoalAlreadyReachedBeforeNoteStarts_StillPasses()
        {
            var flow = new TutorialFlow(new List<TutorialStepSpec>
                { Goal(TutorialStepId.Dive, 5), Note(TutorialStepId.Fruit, goalZone: 6), Note(TutorialStepId.Combo, goalZone: 6) }) { StrictNotes = true };
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Landed, 6));
            Assert.AreEqual(1, flow.Index);
            flow.Tick(3f);
            Assert.AreEqual(2, flow.Index);
            flow.Tick(3f);
            Assert.IsTrue(flow.IsFinished, "thẻ sau không kẹt dù đã đáp Z6 trước khi thẻ bắt đầu");
        }

        [Test]
        public void LandingAboveTheGoal_CompletesTheStep_SoTextCannotStick()
        {
            var started = new List<TutorialStepId>();
            var completed = new List<TutorialStepId>();
            var flow = new TutorialFlow(new List<TutorialStepSpec>
            {
                Spec(TutorialStepId.Dive, true, 0f, TutorialRequirement.Of(TutorialSignalKind.DiveStarted), TutorialRequirement.Of(TutorialSignalKind.Landed, 1, 5)),
                Note(TutorialStepId.Fruit),
                Goal(TutorialStepId.Stomp, 8),
                Goal(TutorialStepId.Hazard, 9),
            });
            flow.StepStarted += s => started.Add(s.id);
            flow.StepCompleted += s => completed.Add(s.id);
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Landed, 6));
            Assert.AreEqual(TutorialStepId.Fruit, flow.Current.id);
            CollectionAssert.AreEqual(new[] { TutorialStepId.Dive }, completed);
            CollectionAssert.AreEqual(new[] { TutorialStepId.Dive, TutorialStepId.Fruit }, started);
        }

        [Test]
        public void LandingFarAbove_SkipsSeveralSteps_AndAppliesToTheLandedStep()
        {
            var completed = new List<TutorialStepId>();
            var flow = new TutorialFlow(new List<TutorialStepSpec>
            {
                Goal(TutorialStepId.Stomp, 8),
                Goal(TutorialStepId.Hazard, 9),
                Goal(TutorialStepId.Portal, 12),
            });
            flow.StepCompleted += s => completed.Add(s.id);
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Landed, 9));
            CollectionAssert.AreEqual(new[] { TutorialStepId.Stomp, TutorialStepId.Hazard }, completed, "Z9 vượt Stomp (Z8) và chính là đích của Hazard");
            Assert.AreEqual(TutorialStepId.Portal, flow.Current.id);
        }

        [Test]
        public void LandingBelowTheGoal_DoesNotSkip()
        {
            var flow = new TutorialFlow(new List<TutorialStepSpec> { Goal(TutorialStepId.Stomp, 8), Goal(TutorialStepId.Hazard, 9) });
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Landed, 7));
            Assert.AreEqual(0, flow.Index);
        }

        private static TutorialStepSpec Heighted(TutorialStepId id, int zone, int passHeight)
        {
            var spec = Goal(id, zone);
            spec.passHeight = passHeight;
            return spec;
        }

        [Test]
        public void HeightReached_AboveTheGoalPlatform_CompletesStepEvenWithoutLandingInZone()
        {
            var completed = new List<TutorialStepId>();
            var flow = new TutorialFlow(new List<TutorialStepSpec>
            {
                Heighted(TutorialStepId.Stomp, 8, 36),
                Heighted(TutorialStepId.Hazard, 9, 41),
                Spec(TutorialStepId.Portal, true, 0f, TutorialRequirement.Of(TutorialSignalKind.PortalReached)),
            });
            flow.StepCompleted += s => completed.Add(s.id);
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.HeightReached, -1, 41));
            CollectionAssert.AreEqual(new[] { TutorialStepId.Stomp }, completed);
            Assert.AreEqual(TutorialStepId.Hazard, flow.Current.id);
            flow.Notify(S(TutorialSignalKind.HeightReached, -1, 46));
            CollectionAssert.AreEqual(new[] { TutorialStepId.Stomp, TutorialStepId.Hazard }, completed);
            Assert.AreEqual(TutorialStepId.Portal, flow.Current.id, "Portal vẫn phải chạm cổng.");
        }

        [Test]
        public void HeightReached_NeverCompletesPortalStep_OrStepsWithoutPassHeight()
        {
            var flow = new TutorialFlow(new List<TutorialStepSpec>
            {
                Spec(TutorialStepId.Portal, true, 0f, TutorialRequirement.Of(TutorialSignalKind.PortalReached)),
            });
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.HeightReached, -1, 999));
            Assert.IsTrue(flow.IsRunning);
            Assert.AreEqual(TutorialStepId.Portal, flow.Current.id);
        }

        [Test]
        public void PortalReached_FromEarlierStep_CompletesStepsBelow_ThenCountsForPortalStep()
        {
            var flow = new TutorialFlow(new List<TutorialStepSpec>
            {
                Heighted(TutorialStepId.Hazard, 9, 41),
                Spec(TutorialStepId.Portal, true, 0f, TutorialRequirement.Of(TutorialSignalKind.PortalReached), TutorialRequirement.Of(TutorialSignalKind.BuffPicked)),
                Spec(TutorialStepId.Complete, false, 0f, TutorialRequirement.Of(TutorialSignalKind.Confirm)),
            });
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.PortalReached));
            Assert.AreEqual(TutorialStepId.Portal, flow.Current.id);
            Assert.AreEqual(1, flow.Progress(0), "Lần chạm cổng này đã được tính cho bước Portal.");
            flow.Notify(S(TutorialSignalKind.BuffPicked));
            Assert.AreEqual(TutorialStepId.Complete, flow.Current.id);
        }

        [Test]
        public void DefaultSteps_PassHeights_MatchTheirGoalPlatforms_AndPortalHasNone()
        {
            var steps = TutorialSteps.CreateDefault();
            Assert.AreEqual(TutorialChunkLibrary.Z9.S, steps[(int)TutorialStepId.Hazard].passHeight);
            Assert.AreEqual(TutorialChunkLibrary.Z2.S, steps[(int)TutorialStepId.Launch].passHeight);
            Assert.AreEqual(TutorialChunkLibrary.Z6.S, steps[(int)TutorialStepId.Fruit].passHeight);
            Assert.AreEqual(TutorialChunkLibrary.Z7.S, steps[(int)TutorialStepId.Combo].passHeight);
            Assert.AreEqual(-1, steps[(int)TutorialStepId.Welcome].passHeight);
            Assert.AreEqual(-1, steps[(int)TutorialStepId.Portal].passHeight);
            Assert.AreEqual(-1, steps[(int)TutorialStepId.Complete].passHeight);
        }

        [Test]
        public void DefaultSteps_LandingOnTop_SkipsEverythingUpToHazard_ButNotPortal()
        {
            var flow = new TutorialFlow(TutorialSteps.CreateDefault());
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Confirm));
            flow.Tick(5f);
            flow.Notify(S(TutorialSignalKind.HeightReached, -1, TutorialChunkLibrary.Top.S));
            Assert.AreEqual(TutorialStepId.Portal, flow.Current.id);
        }

        [Test]
        public void SkippingAhead_OnLastStep_FinishesOnce()
        {
            var finished = 0;
            var flow = new TutorialFlow(new List<TutorialStepSpec> { Goal(TutorialStepId.Stomp, 8) });
            flow.Finished += _ => finished++;
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Landed, 9));
            flow.Notify(S(TutorialSignalKind.Landed, 9));
            Assert.AreEqual(1, finished);
        }

        [Test]
        public void Note_PlayerLaunchesDuringNote_LandingOnNextGoal_PassesNote_AndCountsForNextStep()
        {
            var flow = new TutorialFlow(new List<TutorialStepSpec>
            {
                Note(TutorialStepId.Welcome),
                Spec(TutorialStepId.Launch, false, 1f, TutorialRequirement.Of(TutorialSignalKind.Landed, 1, 2)),
                Goal(TutorialStepId.Charges, 3),
            });
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Launched, -1, 1));
            Assert.AreEqual(0, flow.Index, "phóng trong lúc thẻ: thẻ vẫn còn, cú phóng không bị chặn");
            flow.Notify(S(TutorialSignalKind.Landed, 2));
            Assert.AreEqual(1, flow.Index, "đáp đích của bước kế thì thẻ tự qua");
            Assert.AreEqual(1, flow.Progress(0), "cú đáp được tính cho bước Phóng, không bị nuốt");
            flow.Tick(1f);
            Assert.AreEqual(2, flow.Index);
        }

        [Test]
        public void DefaultSteps_LaunchDuringWelcome_LandOnZ2_ReachesCharges()
        {
            var flow = new TutorialFlow(TutorialSteps.CreateDefault());
            flow.Begin();
            Assert.AreEqual(TutorialStepId.Welcome, flow.Current.id);
            flow.Notify(S(TutorialSignalKind.Launched, -1, 1));
            flow.Notify(S(TutorialSignalKind.Landed, TutorialChunkLibrary.ZoneLaunch));
            Assert.AreEqual(TutorialStepId.Launch, flow.Current.id);
            flow.Tick(5f);
            Assert.AreEqual(TutorialStepId.Charges, flow.Current.id);
        }

        [Test]
        public void Note_DiedDoesNotBreakTheNote_ButRaisesReset()
        {
            var resets = 0;
            var flow = new TutorialFlow(new List<TutorialStepSpec> { Note(TutorialStepId.Fruit), Goal(TutorialStepId.Stomp, 8) });
            flow.StepReset += _ => resets++;
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Died));
            Assert.AreEqual(1, resets);
            Assert.AreEqual(0, flow.Index);
            flow.Tick(3f);
            Assert.AreEqual(1, flow.Index);
        }
    
        [Test]
        public void WallBounce_LandOnGoalBeforeBouncing_RaisesGoalReachedEarly_NoReset_StepStays_ThenBounceFromGoalCompletes()
        {
            var flow = new TutorialFlow(TutorialSteps.CreateDefault());
            var early = new List<TutorialStepId>();
            var resets = 0;
            flow.GoalReachedEarly += s => early.Add(s.id);
            flow.StepReset += _ => resets++;
            flow.Begin((int)TutorialStepId.WallBounce, TutorialSteps.StepCount - 1);

            flow.Notify(S(TutorialSignalKind.Landed, TutorialChunkLibrary.ZoneWall));
            flow.Notify(S(TutorialSignalKind.HeightReached, -1, TutorialChunkLibrary.Z4.S));
            flow.Tick(10f);
            CollectionAssert.AreEqual(new[] { TutorialStepId.WallBounce }, early, "đáp lên bục đích khi chưa nảy tường: báo 1 lần để nhắc");
            Assert.AreEqual(0, resets, "không đặt lại");
            Assert.AreEqual(TutorialStepId.WallBounce, flow.Current.id, "vẫn ở bước Nảy tường");

            flow.Notify(S(TutorialSignalKind.Landed, TutorialChunkLibrary.ZoneCharges));
            Assert.AreEqual(1, early.Count, "đáp bục khác (không phải đích) không nhắc");

            flow.Notify(S(TutorialSignalKind.WallBounced));
            flow.Notify(S(TutorialSignalKind.Landed, TutorialChunkLibrary.ZoneWall));
            flow.Tick(10f);
            Assert.AreEqual(TutorialStepId.Dive, flow.Current.id, "nảy tường rồi đáp lại bục đích (thử lại ngay trên bục đích) thì qua bước");
            Assert.AreEqual(1, early.Count);
        }

        [Test]
        public void GoalReachedEarly_NotRaised_WhenTheOrderIsRight_OrForUnorderedSteps()
        {
            var flow = new TutorialFlow(TutorialSteps.CreateDefault());
            var early = 0;
            flow.GoalReachedEarly += _ => early++;
            flow.Begin((int)TutorialStepId.WallBounce, TutorialSteps.StepCount - 1);
            flow.Notify(S(TutorialSignalKind.WallBounced));
            flow.Notify(S(TutorialSignalKind.Landed, TutorialChunkLibrary.ZoneWall));
            Assert.AreEqual(0, early);

            var plain = new TutorialFlow(Two());
            plain.GoalReachedEarly += _ => early++;
            plain.Begin();
            plain.Notify(S(TutorialSignalKind.Landed, 7));
            Assert.AreEqual(0, early);
        }
    }
}
