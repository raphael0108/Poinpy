using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Định nghĩa một boss: id khớp <c>GameBalance.bosses[].bossId</c>, prefab và 2 skill.
    /// Số liệu (thời gian, tốc độ, số lượng) KHÔNG đặt ở đây mà ở <c>GameBalance</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Poinpy/Boss Definition", fileName = "Boss_")]
    public class BossDefinition : ScriptableObject
    {
        public string bossId;
        public string nameKey;
        [Tooltip("Prefab boss (gán sau).")]
        public GameObject prefab;
        [Tooltip("Prefab slime con (King_Slime – skill SpawnMinions).")]
        public GameObject minionPrefab;
        [Tooltip("Mỗi boss 2 skill, luân phiên.")]
        public BossSkillKind[] skills;
    }
}
