using System;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
    public enum TutorialHintKind { None, Tap, Drag }

    public enum TutorialHighlight { None, HudCharges, HudCombo, WorldZone, ScreenArea, BuffCards, Portal }

    /// <summary>Dữ liệu một bước (thuần, không phụ thuộc scene). Tất cả yêu cầu phải đạt; <see cref="ordered"/> = phải đạt theo thứ tự.</summary>
    [Serializable]
    public class TutorialStepSpec
    {
        public TutorialStepId id;
        public string titleKey;
        public string bodyKey;
        public string hintKey;
        public InputGate gate;
        public TutorialHintKind hintKind;
        /// <summary>Hướng kéo mẫu (units, vector kéo = ngược hướng bay) cho gợi ý Drag và bot test.</summary>
        public Vector2 demoDrag;
        public TutorialHighlight highlight;
        /// <summary>Zone đặt lại khi chết (-1 = điểm xuất phát bước).</summary>
        public int respawnZoneId = -1;
        public float minShowSeconds = 1f;
        public bool ordered;
        public TutorialRequirement[] requirements = Array.Empty<TutorialRequirement>();
        /// <summary>
        /// Bước GHI CHÚ: chỉ hiện thẻ ngắn, KHÔNG yêu cầu thực hiện và không khoá input; tự chuyển sau <see cref="noteSeconds"/> hoặc khi chạm thẻ.
        /// </summary>
        public bool isNote;
        public float noteSeconds = 2.5f;
        /// <summary>Chỉ dùng ở chế độ bài luyện tập (<see cref="TutorialFlow.StrictNotes"/>): thẻ chỉ qua khi đã đáp tới zone này; -1 = không cần.</summary>
        public int noteGoalZoneId = -1;
        /// <summary>Màn kết ("Bạn đã sẵn sàng!"): phủ tối toàn màn, không khung hướng dẫn, không nút Bỏ qua; tự qua sau <see cref="noteSeconds"/> hoặc khi chạm.</summary>
        public bool isFinale;

        /// <summary>
        /// Độ cao mặt bục đích (S). Đáp lên bục CAO hơn (<see cref="TutorialSignalKind.HeightReached"/>) = bước coi như đã vượt qua,
        /// kể cả khi không đáp đúng zone gợi ý. -1 = bước không tự qua theo độ cao (Welcome, Portal, màn kết).
        /// </summary>
        public int passHeight = -1;

        /// <summary>Chỉ cần bấm nút (Welcome/Complete).</summary>
        public bool IsConfirmOnly =>
            !isNote && requirements != null && requirements.Length == 1 && requirements[0].kind == TutorialSignalKind.Confirm;

        /// <summary>Zone đích (yêu cầu Landed đầu tiên có zoneId), -1 nếu không có. Đáp xuống zone CAO hơn zone này = bước coi như đã vượt qua.</summary>
        public int GoalZoneId
        {
            get
            {
                if (isNote || requirements == null) return -1;
                foreach (var r in requirements)
                    if (r.kind == TutorialSignalKind.Landed && r.zoneId >= 0) return r.zoneId;
                return -1;
            }
        }
    }
}
