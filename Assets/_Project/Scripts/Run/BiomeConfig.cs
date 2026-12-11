using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Một biome: tileset, nền, Portal, quái/bẫy theo biome, boss. Chỉ dữ liệu hiển thị/danh sách;
    /// mọi số liệu cân bằng nằm trong <c>GameBalance</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Poinpy/Biome Config", fileName = "Biome_")]
    public class BiomeConfig : ScriptableObject
    {
        public string biomeId;
        [Tooltip("Key localization tên biome (strings.csv).")]
        public string nameKey;
        public Color skyColor = Color.white;
        public TileTheme tiles = new TileTheme();

        [Header("Nền parallax")]
        public Sprite[] parallaxFar;
        public Sprite[] parallaxNear;
        public Color parallaxFarTint = new Color(1f, 1f, 1f, 0.55f);
        public Color parallaxNearTint = new Color(1f, 1f, 1f, 0.8f);

        [Header("Portal")]
        public Sprite portalIdle;
        public Sprite portalActive;
        [Tooltip("Portal ải Boss.")]
        public Sprite portalBoss;

        [Header("Nội dung theo biome")]
        public GameObject[] enemyPrefabs;
        [Tooltip("Bẫy tĩnh (art chưa chắc chắn).")]
        public GameObject[] staticHazardPrefabs;
        [Tooltip("Chướng ngại di động.")]
        public GameObject[] movingHazardPrefabs;
        public BossDefinition boss;

        /// <summary>Hành vi của từng prefab quái (cùng thứ tự <see cref="enemyPrefabs"/>) cho sinh map; prefab thiếu/không phải quái → đi tuần.</summary>
        public EnemyBehavior[] EnemyBehaviors()
        {
            if (enemyPrefabs == null) return new EnemyBehavior[0];
            var result = new EnemyBehavior[enemyPrefabs.Length];
            for (var i = 0; i < result.Length; i++)
            {
                var enemy = enemyPrefabs[i] != null ? enemyPrefabs[i].GetComponent<EnemyBase>() : null;
                result[i] = enemy != null ? enemy.Behavior : EnemyBehavior.Patrol;
            }
            return result;
        }
    }
}
