using System;
using System.Collections.Generic;

namespace Poinpy.Run
{
    public class TutorialFlow
    {
        private readonly IReadOnlyList<TutorialStepSpec> steps;
        private int[] counts = Array.Empty<int>();
        private float elapsed;
        private int last;
        private int highestZone = -1;
        private float noteReadyAt = -1f;

        public TutorialFlow(IReadOnlyList<TutorialStepSpec> steps)
        {
            this.steps = steps ?? throw new ArgumentNullException(nameof(steps));
        }

        public event Action<TutorialStepSpec> StepStarted;
        public event Action<TutorialStepSpec> StepCompleted;
        public event Action<TutorialStepSpec> StepReset;
        public event Action<TutorialStepSpec> GoalReachedEarly;
        public event Action<bool> Finished;

        public int Index { get; private set; } = -1;
        public bool IsFinished { get; private set; }
        public bool IsRunning => Index >= 0 && !IsFinished;
        public bool Skipped { get; private set; }
        public TutorialStepSpec Current => IsRunning ? steps[Index] : null;
        public float StepElapsed => elapsed;
        public bool StrictNotes { get; set; }
        // Director báo mèo đang bay hay đứng; thẻ ghi chú hết giờ/được chạm lúc đang bay thì chờ đáp, tối đa NoteLandWaitSeconds.
        public bool PlayerAirborne { get; set; }
        public float NoteLandWaitSeconds { get; set; } = 3f;
        public bool WaitingForLanding => IsRunning && noteReadyAt >= 0f;

        public int Progress(int requirement) =>
            IsRunning && requirement >= 0 && requirement < counts.Length ? counts[requirement] : 0;

        public void Begin(int first, int lastStep)
        {
            if (steps.Count == 0) throw new InvalidOperationException("Không có bước nào.");
            last = Math.Min(Math.Max(first, lastStep), steps.Count - 1);
            IsFinished = false;
            Skipped = false;
            highestZone = -1;
            StartStep(Math.Max(0, Math.Min(first, last)));
        }

        public void Begin() => Begin(0, steps.Count - 1);

        public void Tick(float unscaledDeltaTime)
        {
            if (!IsRunning || unscaledDeltaTime <= 0f) return;
            elapsed += unscaledDeltaTime;
            TryComplete();
        }

        public void Notify(TutorialSignal signal)
        {
            if (!IsRunning) return;
            var step = steps[Index];

            if (signal.Kind == TutorialSignalKind.Died)
            {
                ResetCounts(step);
                StepReset?.Invoke(step);
                return;
            }

            if (signal.Kind == TutorialSignalKind.HeightReached)
            {
                while (IsRunning && steps[Index].passHeight >= 0 && signal.Value > steps[Index].passHeight) Advance();
                return;
            }

            if (signal.Kind == TutorialSignalKind.PortalReached)
            {
                while (IsRunning && IsBelowPortal(steps[Index])) Advance();
                if (!IsRunning) return;
                step = steps[Index];
            }

            if (signal.Kind == TutorialSignalKind.Landed && signal.ZoneId >= 0)
            {
                highestZone = Math.Max(highestZone, signal.ZoneId);
                while (IsRunning && (PassedGoal(steps[Index], signal.ZoneId) || NoteOvertaken(signal.ZoneId))) Advance();
                if (!IsRunning) return;
                step = steps[Index];
            }

            var reqs = step.requirements;
            var early = false;
            for (var i = 0; i < reqs.Length; i++)
            {
                if (counts[i] >= reqs[i].count) continue;
                if (reqs[i].Matches(signal)) counts[i]++;
                else if (step.ordered) early = signal.Kind == TutorialSignalKind.Landed && MatchesLater(reqs, i, signal);
                if (step.ordered) break;
            }
            if (early) GoalReachedEarly?.Invoke(step);
            TryComplete();
        }

        public void Skip()
        {
            if (!IsRunning) return;
            Skipped = true;
            IsFinished = true;
            Finished?.Invoke(true);
        }

        private static bool MatchesLater(TutorialRequirement[] reqs, int index, TutorialSignal signal)
        {
            for (var j = index + 1; j < reqs.Length; j++)
                if (reqs[j].zoneId >= 0 && reqs[j].Matches(signal)) return true;
            return false;
        }

        private static bool PassedGoal(TutorialStepSpec step, int zoneId) => step.GoalZoneId >= 0 && zoneId > step.GoalZoneId;

        private bool NoteOvertaken(int zoneId)
        {
            var step = steps[Index];
            if (!step.isNote || step.isFinale || Index >= last) return false;
            var next = steps[Index + 1].GoalZoneId;
            return next >= 0 && zoneId >= next;
        }

        private static bool IsBelowPortal(TutorialStepSpec step)
        {
            if (step.isFinale || step.IsConfirmOnly) return false;
            foreach (var r in step.requirements)
                if (r.kind == TutorialSignalKind.PortalReached) return false;
            return true;
        }

        private bool RuleSatisfied()
        {
            var reqs = steps[Index].requirements;
            for (var i = 0; i < reqs.Length; i++)
                if (counts[i] < reqs[i].count) return false;
            return true;
        }

        private void TryComplete()
        {
            if (!IsRunning) return;
            if (!ReadyToComplete(steps[Index])) return;
            Advance();
        }

        private bool ReadyToComplete(TutorialStepSpec step)
        {
            if (!step.isNote) return RuleSatisfied() && elapsed >= step.minShowSeconds;
            var timedOut = elapsed >= step.noteSeconds;
            var dismissed = RuleSatisfied() && elapsed >= step.minShowSeconds;
            if (!timedOut && !dismissed) return false;
            if (StrictNotes && step.noteGoalZoneId >= 0 && highestZone < step.noteGoalZoneId) return false;
            return step.isFinale || LandedOrWaitedEnough();
        }

        private bool LandedOrWaitedEnough()
        {
            if (!PlayerAirborne) return true;
            if (noteReadyAt < 0f) noteReadyAt = elapsed;
            return elapsed - noteReadyAt >= NoteLandWaitSeconds;
        }

        private void Advance()
        {
            var step = steps[Index];
            StepCompleted?.Invoke(step);
            if (Index >= last)
            {
                IsFinished = true;
                Finished?.Invoke(false);
                return;
            }
            StartStep(Index + 1);
        }

        private void StartStep(int index)
        {
            Index = index;
            elapsed = 0f;
            noteReadyAt = -1f;
            counts = new int[steps[index].requirements.Length];
            StepStarted?.Invoke(steps[index]);
        }

        private void ResetCounts(TutorialStepSpec step)
        {
            for (var i = 0; i < counts.Length; i++)
                if (!step.requirements[i].keepOnReset) counts[i] = 0;
        }
    }
}
