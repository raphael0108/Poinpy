using System;
using System.Collections.Generic;

namespace Poinpy.Run
{
    /// <summary>
    /// Máy trạng thái FTUE thuần. Mỗi bước có luật hoàn thành thật; tín hiệu chỉ tính khi khớp bước hiện tại.
    /// Chết → bộ đếm bước về 0 (trừ yêu cầu keepOnReset) + <see cref="StepReset"/>; không bao giờ thua. <see cref="Finished"/> phát đúng một lần.
    /// Thời gian đọc chữ (<see cref="TutorialStepSpec.minShowSeconds"/>) do bên ngoài cấp qua <see cref="Tick"/> (giây thật) nên test được.
    /// </summary>
    public class TutorialFlow
    {
        private readonly IReadOnlyList<TutorialStepSpec> steps;
        private int[] counts = Array.Empty<int>();
        private float elapsed;
        private int last;
        private int highestZone = -1;

        public TutorialFlow(IReadOnlyList<TutorialStepSpec> steps)
        {
            this.steps = steps ?? throw new ArgumentNullException(nameof(steps));
        }

        public event Action<TutorialStepSpec> StepStarted;
        public event Action<TutorialStepSpec> StepCompleted;
        public event Action<TutorialStepSpec> StepReset;
        /// <summary>Tham số: true nếu kết thúc do Bỏ qua.</summary>
        public event Action<bool> Finished;

        public int Index { get; private set; } = -1;
        public bool IsFinished { get; private set; }
        public bool IsRunning => Index >= 0 && !IsFinished;
        public bool Skipped { get; private set; }
        public TutorialStepSpec Current => IsRunning ? steps[Index] : null;
        public float StepElapsed => elapsed;
        /// <summary>
        /// Bài luyện tập: thẻ ghi chú chỉ qua khi người chơi đã đáp tới <see cref="TutorialStepSpec.noteGoalZoneId"/>
        /// (nếu không, bài chỉ gồm các thẻ sẽ kết thúc ngay mà chẳng chơi gì).
        /// </summary>
        public bool StrictNotes { get; set; }

        /// <summary>Bộ đếm của yêu cầu thứ <paramref name="requirement"/> trong bước hiện tại.</summary>
        public int Progress(int requirement) =>
            IsRunning && requirement >= 0 && requirement < counts.Length ? counts[requirement] : 0;

        /// <summary>Chạy từ bước <paramref name="first"/> tới <paramref name="lastStep"/> (chỉ số, gồm cả hai).</summary>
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

        /// <summary>Cộng thời gian thật; bước đã đủ yêu cầu nhưng chưa đủ minShowSeconds sẽ hoàn thành ở đây.</summary>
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
                // Đáp lên bục cao hơn đích của bước (kể cả bục không có zone, vd. bay vượt khu bẫy lên tầng Cổng): vùng sáng chỉ là gợi ý.
                while (IsRunning && steps[Index].passHeight >= 0 && signal.Value > steps[Index].passHeight) Advance();
                return;
            }

            if (signal.Kind == TutorialSignalKind.PortalReached)
            {
                // Cổng nằm trên mọi bước: chạm được cổng nghĩa là mọi bước phía dưới đã bị bỏ lại. Riêng bước Portal vẫn phải chạm cổng.
                while (IsRunning && IsBelowPortal(steps[Index])) Advance();
                if (!IsRunning) return;
                step = steps[Index];
            }

            if (signal.Kind == TutorialSignalKind.Landed && signal.ZoneId >= 0)
            {
                highestZone = Math.Max(highestZone, signal.ZoneId);
                // Người chơi đã đứng ở bục CAO hơn đích của bước (vd. nhảy vượt Z5 lên thẳng Z6): bước đó không thể làm lại
                // (camera chỉ đi lên) → coi như xong, nếu không chữ hướng dẫn kẹt mãi. Lặp để vượt nhiều bước liên tiếp.
                while (IsRunning && steps[Index].GoalZoneId >= 0 && signal.ZoneId > steps[Index].GoalZoneId) Advance();
                if (!IsRunning) return;
                step = steps[Index];
            }

            var reqs = step.requirements;
            for (var i = 0; i < reqs.Length; i++)
            {
                if (counts[i] >= reqs[i].count) continue; // đã đủ
                if (reqs[i].Matches(signal)) counts[i]++;
                if (step.ordered) break; // yêu cầu sau chỉ tính khi yêu cầu này xong
            }
            TryComplete();
        }

        /// <summary>Bỏ qua toàn bộ (sau khi người chơi đã xác nhận). Không làm gì nếu đã kết thúc.</summary>
        public void Skip()
        {
            if (!IsRunning) return;
            Skipped = true;
            IsFinished = true;
            Finished?.Invoke(true);
        }

        /// <summary>Bước nằm dưới Cổng và không tự cần chạm cổng (không phải bước Portal, màn kết, hay bước chỉ bấm xác nhận).</summary>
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
            var dismissed = RuleSatisfied() && elapsed >= step.minShowSeconds; // chạm thẻ
            if (!timedOut && !dismissed) return false;
            return !StrictNotes || step.noteGoalZoneId < 0 || highestZone >= step.noteGoalZoneId;
        }

        /// <summary>Hoàn thành bước hiện tại (đủ luật hoặc đã vượt qua) rồi sang bước kế / kết thúc.</summary>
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
