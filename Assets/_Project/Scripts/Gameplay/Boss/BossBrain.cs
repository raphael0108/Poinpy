using System;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Máy trạng thái boss bất tử (thuần): Idle → Telegraph → Attack → Idle, skill luân phiên theo danh sách.
    /// <see cref="Tick"/> do <c>BossController</c> gọi mỗi frame.
    /// </summary>
    public class BossBrain
    {
        private readonly BossTimings timings;
        private readonly BossSkillKind[] skills;
        private int nextSkill;
        private float timer;

        public BossBrain(BossTimings timings, BossSkillKind[] skills)
        {
            this.timings = timings;
            this.skills = skills ?? Array.Empty<BossSkillKind>();
        }

        public BossPhase Phase { get; private set; } = BossPhase.Idle;
        public BossSkillKind CurrentSkill { get; private set; }
        /// <summary>Giây đã trôi trong pha hiện tại.</summary>
        public float PhaseTime => timer;
        /// <summary>0..1 tiến độ pha hiện tại.</summary>
        public float PhaseProgress => Duration(Phase) <= 0f ? 1f : Math.Min(1f, timer / Duration(Phase));

        /// <summary>Phát khi vào pha mới (pha, skill đang dùng).</summary>
        public event Action<BossPhase, BossSkillKind> PhaseChanged;

        public void Tick(float dt)
        {
            if (skills.Length == 0 || dt <= 0f) return;
            timer += dt;
            // Vòng lặp để dt lớn (lag) vẫn qua đủ pha; mỗi pha có thời lượng ≥ 0 nên không lặp vô hạn
            // trừ khi mọi thời lượng đều 0 → chặn bằng giới hạn.
            for (var guard = 0; guard < 8 && timer >= Duration(Phase); guard++)
            {
                timer -= Duration(Phase);
                Enter(Next(Phase));
            }
        }

        /// <summary>Player hồi sinh: về Idle với đủ thời gian nghỉ; giữ vị trí luân phiên skill.</summary>
        public void ResetCycle()
        {
            Phase = BossPhase.Idle;
            timer = 0f;
        }

        private static BossPhase Next(BossPhase phase)
        {
            switch (phase)
            {
                case BossPhase.Idle: return BossPhase.Telegraph;
                case BossPhase.Telegraph: return BossPhase.Attack;
                default: return BossPhase.Idle;
            }
        }

        private float Duration(BossPhase phase)
        {
            switch (phase)
            {
                case BossPhase.Idle: return timings.Cooldown;
                case BossPhase.Telegraph: return timings.Telegraph;
                case BossPhase.Attack: return timings.Attack;
                default: return timings.Attack;
            }
        }

        private void Enter(BossPhase phase)
        {
            Phase = phase;
            if (phase == BossPhase.Telegraph)
            {
                CurrentSkill = skills[nextSkill];
                nextSkill = (nextSkill + 1) % skills.Length;
            }
            PhaseChanged?.Invoke(phase, CurrentSkill);
        }
    }
}
