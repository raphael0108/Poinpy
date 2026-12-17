using NUnit.Framework;
using Poinpy.Run;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Vị trí pivot của spawn: bẫy di động lơ lửng phải có tâm collider trùng tâm ô.</summary>
    public class LayoutSpawnTests
    {
        private static readonly Vector2Int Cell = new Vector2Int(3, 7);

        [TestCase("MovingHazard_Garden")]
        [TestCase("MovingHazard_Ice")]
        [TestCase("MovingHazard_Lava")]
        public void AirMovingHazard_ColliderCenterIsCellCenter(string prefabName)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Gameplay/{prefabName}.prefab");
            Assert.IsNotNull(prefab, prefabName);
            var box = prefab.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(box, prefabName);

            var spawn = new LayoutSpawn(SpawnKind.MovingHazard, Cell, MarkerAnchor.Air);
            var colliderCenter = spawn.Position + (Vector2)prefab.transform.TransformVector(box.offset);
            Assert.AreEqual(Cell.x + 0.5f, colliderCenter.x, 1e-3f);
            Assert.AreEqual(Cell.y + 0.5f, colliderCenter.y, 1e-3f);
        }

        [Test]
        public void SurfaceMovingHazard_StaysAtBottomOfCell()
        {
            var spawn = new LayoutSpawn(SpawnKind.MovingHazard, Cell, MarkerAnchor.Surface);
            Assert.AreEqual(new Vector2(Cell.x + 0.5f, Cell.y), spawn.Position);
        }

        [TestCase(SpawnKind.Fruit)]
        [TestCase(SpawnKind.Coin)]
        [TestCase(SpawnKind.Enemy)]
        [TestCase(SpawnKind.StaticHazard)]
        public void OtherAirSpawns_StayAtCellCenter(SpawnKind kind)
        {
            var spawn = new LayoutSpawn(kind, Cell, MarkerAnchor.Air);
            Assert.AreEqual(new Vector2(Cell.x + 0.5f, Cell.y + 0.5f), spawn.Position);
        }

        [TestCase(SpawnKind.Fruit)]
        [TestCase(SpawnKind.Coin)]
        [TestCase(SpawnKind.StaticHazard)]
        public void OtherSurfaceSpawns_StayAtBottomOfCell(SpawnKind kind)
        {
            var spawn = new LayoutSpawn(kind, Cell, MarkerAnchor.Surface);
            Assert.AreEqual(new Vector2(Cell.x + 0.5f, Cell.y), spawn.Position);
        }
    }
}
