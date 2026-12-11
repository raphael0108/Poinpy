using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Mô tả một loại ải. KHÔNG chứa số liệu: độ cao tới Portal, tỷ lệ quả/quái/bẫy, giới hạn thời gian
    /// đọc từ <c>GameBalance.GetStage(type)</c> để chỉ có một nguồn số (quy tắc 5).
    /// </summary>
    [CreateAssetMenu(menuName = "Poinpy/Stage Config", fileName = "Stage_")]
    public class StageConfig : ScriptableObject
    {
        public StageType type;
        [Tooltip("Key localization tên ải (strings.csv).")]
        public string nameKey;
        [Tooltip("Có đồng hồ đếm ngược (Speed Rush).")]
        public bool hasTimer;
        [Tooltip("Có boss (ải 4).")]
        public bool hasBoss;
    }
}
