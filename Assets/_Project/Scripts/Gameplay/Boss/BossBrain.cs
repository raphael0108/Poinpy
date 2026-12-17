using System;

namespace Poinpy.Gameplay
{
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
        public float PhaseTime => timer;
        public float PhaseProgress => Duration(Phase) <= 0f ? 1f : Math.Min(1f, timer / Duration(Phase));

        public event Action<BossPhase, BossSkillKind> PhaseChanged;

        public void Tick(float dt)
        {
            if (skills.Length == 0 || dt <= 0f) return;
            timer += dt;
            for (var guard = 0; guard < 8 && timer >= Duration(Phase); guard++)
            {
                timer -= Duration(Phase);
                Enter(Next(Phase));
            }
        }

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
