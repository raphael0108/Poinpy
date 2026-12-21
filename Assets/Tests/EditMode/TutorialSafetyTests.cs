using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;
using UnityEditor;

namespace Poinpy.Tests
{
    public class TutorialSafetyTests
    {
        [TestCase(DeathCause.Fall)]
        [TestCase(DeathCause.Enemy)]
        [TestCase(DeathCause.Hazard)]
        [TestCase(DeathCause.BossProjectile)]
        [TestCase(DeathCause.TimeUp)]
        public void BlocksEveryCause_AndAsksForAReset(DeathCause cause)
        {
            var resets = new List<DeathCause>();
            var safety = new TutorialSafety(resets.Add);
            Assert.IsTrue(safety.TryBlock(cause), "Tutorial không bao giờ chết.");
            CollectionAssert.AreEqual(new[] { cause }, resets);
            Assert.IsTrue(safety.Resetting);
            Assert.AreEqual(cause, safety.LastCause);
        }

        [Test]
        public void WhileResetting_RepeatedHits_AreBlockedButResetOnlyOnce()
        {
            var resets = 0;
            var safety = new TutorialSafety(_ => resets++);
            safety.TryBlock(DeathCause.Fall);
            for (var i = 0; i < 10; i++) Assert.IsTrue(safety.TryBlock(DeathCause.Hazard));
            Assert.AreEqual(1, resets, "KillZone/FallDeathLine gọi mỗi khung hình: chỉ đặt lại một lần.");
            Assert.AreEqual(11, safety.BlockedCount);
            Assert.AreEqual(1, safety.ResetCount);

            safety.EndReset();
            Assert.IsFalse(safety.Resetting);
            safety.TryBlock(DeathCause.Enemy);
            Assert.AreEqual(2, resets, "Đặt lại xong thì lần chạm sau lại đặt lại.");
        }

        [TestCase(3, 4, true)]
        [TestCase(0, 4, true)]
        [TestCase(4, 4, false)]
        [TestCase(13, 4, false)]
        [TestCase(-3, -1, false)]
        [TestCase(0, 0, false)]
        public void FellBelowStep_OnlyWhenLandingUnderTheStepStartLedge(int landed, int respawnSurface, bool expected)
        {
            Assert.AreEqual(expected, TutorialSafety.FellBelowStep(landed, respawnSurface));
        }

        [Test]
        public void ResetFade_IsShort_AndStoredInTheAsset()
        {
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            Assert.AreEqual(0.15f, balance.tutorialResetFadeSeconds, 0.0001f);
            Assert.IsNull(typeof(GameBalance).GetField("tutorialRespawnFadeSeconds"), "Kiểu hồi sinh cũ đã bỏ (B10), chỉ còn tutorialResetFadeSeconds.");
            StringAssert.DoesNotContain("tutorialRespawnFadeSeconds", System.IO.File.ReadAllText(GameBalance.AssetPath), "Xoá cả dòng trong asset.");
        }
    
        [Test]
        public void WallBounceStep_OnlyResetsBelowTheStartLedgeZ3()
        {
            var z3 = TutorialChunkLibrary.Z3.S;
            Assert.IsFalse(TutorialSafety.FellBelowStep(TutorialChunkLibrary.Z4.S, z3), "đáp lên bục đích (chưa nảy) không đặt lại");
            Assert.IsFalse(TutorialSafety.FellBelowStep(z3, z3), "rơi về bục xuất phát không đặt lại");
            Assert.IsTrue(TutorialSafety.FellBelowStep(TutorialChunkLibrary.Z2.S, z3), "rơi thấp hơn bục xuất phát thì đặt lại");
        }
    }
}
