using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Run
{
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
