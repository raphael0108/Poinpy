using System.Collections.Generic;

namespace Poinpy.Gameplay
{
    public static class EnemyRegistry
    {
        public static readonly List<EnemyBase> Items = new List<EnemyBase>();

        public static void Register(EnemyBase enemy)
        {
            if (enemy != null && !Items.Contains(enemy)) Items.Add(enemy);
        }

        public static void Unregister(EnemyBase enemy) => Items.Remove(enemy);
    }
}
