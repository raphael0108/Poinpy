using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Trạng thái Dậm xuống (port từ GroundSlam của PlayerController cũ: <c>velocity = (0, -slamForce)</c>).
    /// Chỉ bắt đầu khi đang trên không, không tốn lượt. Kết thúc khi đáp đất, dẫm quái, phóng, chết/hồi sinh.
    /// Thuần C# để test.
    /// </summary>
    public class DiveState
    {
        public bool IsDiving { get; private set; }

        /// <returns>true nếu bắt đầu dậm (trên đất hoặc đã chết thì bỏ qua).</returns>
        public bool TryStart(bool grounded, bool dead)
        {
            if (grounded || dead) return false;
            IsDiving = true;
            return true;
        }

        public void End() => IsDiving = false;

        /// <summary>Vận tốc giữ suốt cú dậm: ngang = 0, dọc = −diveSpeed.</summary>
        public static Vector2 Velocity(float diveSpeed) => new Vector2(0f, -Mathf.Abs(diveSpeed));
    }
}
