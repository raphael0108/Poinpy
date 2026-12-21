namespace Poinpy.Run
{
    public enum AirFreezeState { Idle, GroundLaunched, Frozen, Done }

    public sealed class AirLaunchFreeze
    {
        public AirFreezeState State { get; private set; }
        public bool Evaluated { get; private set; }
        public int FreezeCount { get; private set; }
        public bool Frozen => State == AirFreezeState.Frozen;

        public void Begin()
        {
            State = AirFreezeState.Idle;
            Evaluated = false;
        }

        public void OnLaunched(bool fromGround)
        {
            if (fromGround)
            {
                State = AirFreezeState.GroundLaunched;
                Evaluated = false;
                return;
            }
            if (State == AirFreezeState.GroundLaunched || State == AirFreezeState.Frozen) State = AirFreezeState.Done;
        }

        public void OnLanded()
        {
            if (State == AirFreezeState.Frozen) return;
            State = AirFreezeState.Idle;
            Evaluated = false;
        }

        public void OnReset() => Begin();

        public bool ShouldEvaluate(bool grounded, float riseSpeed, float maxRiseSpeed, float feetAboveStart, float minFeetAboveStart, bool canLaunch) =>
            State == AirFreezeState.GroundLaunched && !Evaluated && !grounded && canLaunch
            && riseSpeed <= maxRiseSpeed && feetAboveStart >= minFeetAboveStart;

        public bool Evaluate(bool canReachGoal)
        {
            Evaluated = true;
            if (!canReachGoal) return false;
            State = AirFreezeState.Frozen;
            FreezeCount++;
            return true;
        }
    }
}
