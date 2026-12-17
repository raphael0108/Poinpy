using NUnit.Framework;
using Poinpy.Gameplay;

namespace Poinpy.Tests
{
    public class BossLayoutTests
    {
        [Test]
        public void Width_IsRatioOfLevelWidth()
        {
            Assert.AreEqual(6.6f, BossLayout.Width(12f, 0.55f), 1e-4f);
            Assert.AreEqual(2.2f, BossLayout.Scale(3f, 6.6f), 1e-4f);
        }

        [Test]
        public void AnchorY_TopOfBossSitsRightBelowHudRow()
        {
            const float view = 22f, hud = 0.12f, bossH = 5f, camY = 100f;
            var y = BossLayout.AnchorY(camY, view, hud, bossH);
            var bossTop = y + bossH * 0.5f;
            Assert.AreEqual(camY + view * 0.5f - view * hud, bossTop, 1e-4f);
        }

        [Test]
        public void TopAbovePortal_LeavesRoomForHudBossAndClearance()
        {
            Assert.AreEqual(22f * 0.12f + 5f + 4f, BossLayout.TopAbovePortal(22f, 0.12f, 5f, 4f), 1e-4f);
        }

        [Test]
        public void BossBottomAtStageTop_StaysAbovePortalByClearance()
        {
            const float view = 22f, hud = 0.12f, bossH = 5f, clearance = 4f, portalY = 150f;
            var top = portalY + BossLayout.TopAbovePortal(view, hud, bossH, clearance);
            var camY = top - view * 0.5f;
            var bossBottom = BossLayout.AnchorY(camY, view, hud, bossH) - bossH * 0.5f;
            Assert.AreEqual(portalY + clearance, bossBottom, 1e-3f);
        }

        [TestCase(1f)]
        [TestCase(0.8f)]
        public void SwayX_KeepsWallMarginFromInnerWalls(float range)
        {
            const float inner = 10f, width = 5.04f, margin = 0.5f;
            var reachedEdge = false;
            for (var t = 0f; t < 60f; t += 0.05f)
            {
                var x = BossLayout.SwayX(0f, inner, width, margin, range, 0.6f, t);
                var gap = inner * 0.5f - (System.Math.Abs(x) + width * 0.5f);
                Assert.GreaterOrEqual(gap, margin - 1e-4f, $"t={t}: mép boss cách tường {gap}u");
                if (range >= 1f && gap < margin + 0.01f) reachedEdge = true;
            }
            if (range >= 1f) Assert.IsTrue(reachedEdge, "range 1 phải đung đưa tới sát lề.");
        }

        [Test]
        public void SwayX_NoRange_StaysCentered()
        {
            Assert.AreEqual(3f, BossLayout.SwayX(3f, 10f, 5f, 0.5f, 0f, 1f, 1.7f), 1e-5f);
        }

        [Test]
        public void SwayX_BossWiderThanRoom_StaysCentered()
        {
            Assert.AreEqual(0f, BossLayout.SwayHalfRange(10f, 9.5f, 0.5f, 1f), 1e-5f);
        }

        [Test]
        public void MinCameraYForGap_PutsBossBottomExactlyGapAbovePlayerHead()
        {
            const float view = 22f, hud = 0.08f, bossH = 4f, gap = 6f, head = 87.3f;
            var camY = BossLayout.MinCameraYForGap(head, gap, view, hud, bossH);
            Assert.AreEqual(head + gap, BossLayout.BottomY(camY, view, hud, bossH), 1e-3f);
            Assert.Greater(BossLayout.BottomY(camY + 1f, view, hud, bossH) - head, gap, "camera cao hơn → khoảng cách lớn hơn");
        }

        [Test]
        public void ShippedBalance_HudReserveClearsLevelNameBar_AndBossKeepsGapAbovePlayer()
        {
            var balance = UnityEditor.AssetDatabase.LoadAssetAtPath<Poinpy.Core.GameBalance>("Assets/_Project/Data/GameBalance.asset");
            Assert.IsNotNull(balance);
            Assert.AreEqual(0.14f, balance.bossHudReserveRatio, 1e-5f);
            const float view = 22f, bossH = 4f, head = 87.3f;
            var camY = BossLayout.MinCameraYForGap(head, balance.bossMinPlayerGap, view, balance.bossHudReserveRatio, bossH);
            Assert.AreEqual(head + balance.bossMinPlayerGap, BossLayout.BottomY(camY, view, balance.bossHudReserveRatio, bossH), 1e-3f);
        }

        [Test]
        public void ScaleCount_GrowsWithProgressAndRespectsCap()
        {
            Assert.AreEqual(2, BossLayout.Scale(2, 0f, 0.5f, 4));
            Assert.AreEqual(3, BossLayout.Scale(2, 1f, 0.5f, 4));
            Assert.AreEqual(1, BossLayout.Scale(1, 0.2f, 0.5f, 3));
            Assert.AreEqual(2, BossLayout.Scale(1, 1f, 0.5f, 3));
            Assert.AreEqual(3, BossLayout.Scale(2, 1f, 5f, 3), "chặn trần");
            Assert.AreEqual(2, BossLayout.Scale(2, 9f, 0f, 4), "bonus 0 = không đổi, progress bị kẹp");
        }
    }
}
