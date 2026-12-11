namespace Poinpy.Gameplay
{
    /// <summary>
    /// Đếm thời gian liên tục một điều kiện còn đúng (đứng yên chạm đáy, bị kẹt…). Điều kiện sai là về 0.
    /// Thuần C# để test; dùng cho nhận đáp khi nằm yên (<see cref="PlayerGroundSensor"/>) và cứu kẹt (<see cref="PlayerLauncher"/>).
    /// </summary>
    public class IdleTimer
    {
        public float Elapsed { get; private set; }

        /// <returns>true nếu điều kiện đã đúng liên tục ≥ <paramref name="threshold"/> giây.</returns>
        public bool Tick(float deltaTime, bool condition, float threshold)
        {
            Elapsed = condition ? Elapsed + deltaTime : 0f;
            return condition && Elapsed >= threshold;
        }

        public void Reset() => Elapsed = 0f;
    }
}
