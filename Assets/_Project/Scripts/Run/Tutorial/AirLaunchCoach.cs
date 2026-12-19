namespace Poinpy.Run
{
    public enum AirLaunchHint { None, NearApex, FromLaunch }

    public enum AirLaunchOutcome { None, Failed, Succeeded }

    public enum AirLaunchGuidance { Intro, Apology, Reminder }

    public sealed class AirLaunchCoach
    {
        public const int EagerAfterFailures = 3;

        private readonly int goalHeight;

        public AirLaunchCoach(int goalHeight)
        {
            this.goalHeight = goalHeight;
        }

        public int Failures { get; private set; }
        public bool AttemptActive { get; private set; }
        public bool AirLaunched { get; private set; }

        public AirLaunchHint Hint
        {
            get
            {
                if (Failures == 0 || !AttemptActive || AirLaunched) return AirLaunchHint.None;
                return Failures >= EagerAfterFailures ? AirLaunchHint.FromLaunch : AirLaunchHint.NearApex;
            }
        }

        public AirLaunchGuidance Guidance => Failures == 0 ? AirLaunchGuidance.Intro : Failures == 1 ? AirLaunchGuidance.Apology : AirLaunchGuidance.Reminder;

        public void Begin()
        {
            Failures = 0;
            AttemptActive = false;
            AirLaunched = false;
        }

        public void OnLaunched(bool fromGround)
        {
            AttemptActive = true;
            AirLaunched = !fromGround;
        }

        public AirLaunchOutcome OnLanded(int height)
        {
            if (!AttemptActive) return AirLaunchOutcome.None;
            AttemptActive = false;
            if (AirLaunched)
            {
                AirLaunched = false;
                return height >= goalHeight ? AirLaunchOutcome.Succeeded : AirLaunchOutcome.None;
            }
            if (height >= goalHeight) return AirLaunchOutcome.None;
            Failures++;
            return AirLaunchOutcome.Failed;
        }

        public void OnDied()
        {
            Failures++;
            AttemptActive = false;
            AirLaunched = false;
        }
    }
}
