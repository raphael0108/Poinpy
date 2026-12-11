using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Đặt item cách ô Ground ≥ itemClearance ô.</summary>
    public class CellClearanceTests
    {
        private static readonly RectInt Area = new RectInt(-5, 0, 10, 20);
        private HashSet<Vector2Int> solid;

        [SetUp]
        public void SetUp()
        {
            // Platform hàng y=3, x -5..-2 và hàng y=7, x 1..4.
            solid = new HashSet<Vector2Int>();
            for (var x = -5; x <= -2; x++) solid.Add(new Vector2Int(x, 3));
            for (var x = 1; x <= 4; x++) solid.Add(new Vector2Int(x, 7));
        }

        private bool IsSolid(Vector2Int c) => solid.Contains(c);

        [Test]
        public void IsClear_RespectsClearanceBothAxes()
        {
            Assert.IsFalse(CellClearance.IsClear(IsSolid, new Vector2Int(-3, 4), 1), "ngay trên platform");
            Assert.IsFalse(CellClearance.IsClear(IsSolid, new Vector2Int(-1, 3), 1), "sát cạnh phải");
            Assert.IsFalse(CellClearance.IsClear(IsSolid, new Vector2Int(-1, 4), 1), "chéo góc");
            Assert.IsTrue(CellClearance.IsClear(IsSolid, new Vector2Int(-3, 5), 1));
            Assert.IsFalse(CellClearance.IsClear(IsSolid, new Vector2Int(-3, 5), 2), "clearance 2");
        }

        [Test]
        public void TryFindNearest_MovesItemOutOfGround()
        {
            Assert.IsTrue(CellClearance.TryFindNearest(IsSolid, null, new Vector2Int(-3, 3), 1, Area, 4, out var cell));
            Assert.IsTrue(CellClearance.IsClear(IsSolid, cell, 1));
            Assert.AreEqual(2, Mathf.Max(Mathf.Abs(cell.x + 3), Mathf.Abs(cell.y - 3)), "gần nhất là vòng 2");
        }

        [Test]
        public void TryFindNearest_KeepsDesiredWhenAlreadyClear()
        {
            Assert.IsTrue(CellClearance.TryFindNearest(IsSolid, null, new Vector2Int(0, 5), 1, Area, 4, out var cell));
            Assert.AreEqual(new Vector2Int(0, 5), cell);
        }

        [Test]
        public void TryFindNearest_SkipsTakenCells()
        {
            var taken = new HashSet<Vector2Int> { new Vector2Int(0, 5) };
            Assert.IsTrue(CellClearance.TryFindNearest(IsSolid, taken.Contains, new Vector2Int(0, 5), 1, Area, 4, out var cell));
            Assert.AreNotEqual(new Vector2Int(0, 5), cell);
            Assert.IsTrue(CellClearance.IsClear(IsSolid, cell, 1));
        }

        [Test]
        public void TryFindNearest_StaysInsideArea()
        {
            Assert.IsTrue(CellClearance.TryFindNearest(IsSolid, null, new Vector2Int(-5, 5), 1, Area, 4, out var cell));
            Assert.IsTrue(Area.Contains(cell));
        }

        [Test]
        public void TryFindNearest_FailsWhenNoRoom()
        {
            var all = new RectInt(0, 0, 1, 1);
            Assert.IsFalse(CellClearance.TryFindNearest(_ => true, null, Vector2Int.zero, 1, all, 3, out _));
        }

        [Test]
        public void CellOf_AndCenter()
        {
            Assert.AreEqual(new Vector2Int(-2, 4), CellClearance.CellOf(new Vector2(-1.5f, 4.9f)));
            Assert.AreEqual(new Vector3(-1.5f, 4.5f, 0f), CellClearance.CellCenter(new Vector2Int(-2, 4)));
        }
    }
}
