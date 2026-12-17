namespace Poinpy.Gameplay
{
    public class IdleTimer
    {
        public float Elapsed { get; private set; }

        public bool Tick(float deltaTime, bool condition, float threshold)
        {
            Elapsed = condition ? Elapsed + deltaTime : 0f;
            return condition && Elapsed >= threshold;
        }

        public void Reset() => Elapsed = 0f;
    }
}
