using System;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Logic thuần của âm thanh: quy đổi dB, pitch combo, chống dồn tiếng, nhóm SFX, chọn nhạc, chọn clip.</summary>
    public class AudioLogicTests
    {
        [TestCase(1f, 0f)]
        [TestCase(0.5f, -6.0206f)]
        [TestCase(0.1f, -20f)]
        [TestCase(0f, -80f)]
        [TestCase(-1f, -80f)]
        [TestCase(0.00001f, -80f)]
        public void VolumeMath_LinearToDecibels(float linear, float db)
        {
            Assert.AreEqual(db, VolumeMath.ToDecibels(linear), 0.01f);
        }

        [Test]
        public void VolumeMath_IsMonotonic_AndNeverBelowSilent()
        {
            var last = float.MinValue;
            for (var v = 0f; v <= 1f; v += 0.05f)
            {
                var db = VolumeMath.ToDecibels(v);
                Assert.GreaterOrEqual(db, last);
                Assert.GreaterOrEqual(db, VolumeMath.SilentDb);
                last = db;
            }
        }

        [TestCase(1, 1f)]
        [TestCase(0, 1f)]
        [TestCase(13, 2f)]
        [TestCase(100, 2f)] // trần ×2.0
        public void ComboPitch_StartsAtOne_CapsAtMax(int combo, float expected)
        {
            Assert.AreEqual(expected, ComboPitch.Multiplier(combo, 1f, 2f), 0.001f);
        }

        [Test]
        public void ComboPitch_RisesBySemitonePerStep()
        {
            Assert.AreEqual(Mathf.Pow(2f, 1f / 12f), ComboPitch.Multiplier(2, 1f, 2f), 0.0001f);
            Assert.Greater(ComboPitch.Multiplier(4, 1f, 2f), ComboPitch.Multiplier(3, 1f, 2f));
        }

        [Test]
        public void SfxThrottle_Cooldown_BlocksRapidRepeatsOfSameId_NotOthers()
        {
            var t = new SfxThrottle();
            Assert.IsTrue(t.TryPlay(1, 10f, 0.03f, 0, 0));
            Assert.IsFalse(t.TryPlay(1, 10.02f, 0.03f, 0, 0), "trong cooldown");
            Assert.IsTrue(t.TryPlay(2, 10.02f, 0.03f, 0, 0), "id khác không bị chặn");
            Assert.IsTrue(t.TryPlay(1, 10.04f, 0.03f, 0, 0), "hết cooldown");
        }

        [Test]
        public void SfxThrottle_BlockedAttemptDoesNotExtendCooldown()
        {
            var t = new SfxThrottle();
            Assert.IsTrue(t.TryPlay(1, 0f, 0.1f, 0, 0));
            Assert.IsFalse(t.TryPlay(1, 0.09f, 0.1f, 0, 0));
            Assert.IsTrue(t.TryPlay(1, 0.11f, 0.1f, 0, 0), "tính từ lần phát thật, không phải lần bị chặn");
        }

        [Test]
        public void SfxThrottle_MaxVoices_BlocksWhenFull_ZeroMeansUnlimited()
        {
            var t = new SfxThrottle();
            Assert.IsTrue(t.TryPlay(1, 0f, 0f, 3, 2));
            Assert.IsFalse(t.TryPlay(1, 1f, 0f, 3, 3));
            Assert.IsTrue(t.TryPlay(1, 2f, 0f, 0, 99));
        }

        [Test]
        public void SfxCatalog_EveryIdHasKind_AndKindsMatchPauseRules()
        {
            foreach (var id in SfxCatalog.All) Assert.IsTrue(Enum.IsDefined(typeof(SfxKind), SfxCatalog.KindOf(id)));
            Assert.AreEqual(SfxKind.Ui, SfxCatalog.KindOf(SfxId.UiClick));
            Assert.AreEqual(SfxKind.Ui, SfxCatalog.KindOf(SfxId.BuffPick), "màn chọn buff đóng băng game nhưng vẫn phải có tiếng");
            Assert.AreEqual(SfxKind.Gameplay, SfxCatalog.KindOf(SfxId.FruitCollect));
            Assert.AreEqual(SfxKind.Gameplay, SfxCatalog.KindOf(SfxId.TimerTick));
            Assert.AreEqual(SfxKind.Stinger, SfxCatalog.KindOf(SfxId.PlayerHit), "chết → game đóng băng ngay sau đó, tiếng không được bị cắt");
        }

        [Test]
        public void SfxCatalog_GachaFlip_PerRarity_AllDistinct()
        {
            var seen = new System.Collections.Generic.HashSet<SfxId>();
            foreach (Rarity r in Enum.GetValues(typeof(Rarity))) Assert.IsTrue(seen.Add(SfxCatalog.GachaFlip(r)), r.ToString());
        }

        [TestCase(DeathCause.Fall, SfxId.PlayerFall)]
        [TestCase(DeathCause.TimeUp, SfxId.TimeUp)]
        [TestCase(DeathCause.Enemy, SfxId.PlayerHit)]
        [TestCase(DeathCause.Hazard, SfxId.PlayerHit)]
        [TestCase(DeathCause.BossProjectile, SfxId.PlayerHit)]
        public void SfxCatalog_Death(DeathCause cause, SfxId expected) => Assert.AreEqual(expected, SfxCatalog.ForDeath(cause));

        [TestCase(SceneId.Hub, MusicId.Hub)]
        [TestCase(SceneId.Tutorial, MusicId.Hub)]
        [TestCase(SceneId.Game, MusicId.Gameplay)]
        [TestCase(SceneId.Boot, MusicId.None)]
        public void MusicRules_ForScene(SceneId scene, MusicId expected) => Assert.AreEqual(expected, MusicRules.ForScene(scene));

        [Test]
        public void MusicRules_BossStageUsesBossTrack_OthersShareGameplay_SoMusicDoesNotRestartBetweenStages()
        {
            Assert.AreEqual(MusicId.Boss, MusicRules.ForStage(StageType.Boss));
            Assert.AreEqual(MusicId.Gameplay, MusicRules.ForStage(StageType.SpeedRush));
            Assert.AreEqual(MusicId.Gameplay, MusicRules.ForStage(StageType.Survival));
            Assert.AreEqual(MusicId.Gameplay, MusicRules.ForStage(StageType.Hybrid));
        }

        [Test]
        public void SfxEntry_Pick_SkipsEmptySlots_AndCoversAllClips()
        {
            var a = AudioClip.Create("a", 10, 1, 8000, false);
            var b = AudioClip.Create("b", 10, 1, 8000, false);
            var entry = new SfxEntry { clips = new[] { null, a, null, b } };
            Assert.IsTrue(entry.HasClip);
            Assert.AreSame(a, entry.Pick(0f));
            Assert.AreSame(b, entry.Pick(0.99f));
            Assert.IsFalse(new SfxEntry { clips = new AudioClip[] { null } }.HasClip);
            Assert.IsNull(new SfxEntry { clips = new AudioClip[0] }.Pick(0.5f));
        }
    }

    /// <summary>Đồng hồ Speed Rush ≤ 10s: mức khẩn cấp, nhịp đập chữ số, nhấp nháy khung + số liệu trong FeelConfig.</summary>
    public class TimerWarningRulesTests
    {
        [TestCase(10f, false)]
        [TestCase(3.5f, false)]
        [TestCase(3f, true)]
        [TestCase(1f, true)]
        [TestCase(0f, false)]
        public void IsUrgent_OnlyWithinThreshold_AndAboveZero(float remaining, bool expected)
        {
            Assert.AreEqual(expected, TimerWarningRules.IsUrgent(remaining, 3f));
        }

        [Test]
        public void PulseScale_JumpsToPeak_ThenShrinksToOne()
        {
            Assert.AreEqual(1.3f, TimerWarningRules.PulseScale(0f, 0.3f, 1.3f), 0.0001f);
            var mid = TimerWarningRules.PulseScale(0.15f, 0.3f, 1.3f);
            Assert.Greater(mid, 1f);
            Assert.Less(mid, 1.3f);
            Assert.AreEqual(1f, TimerWarningRules.PulseScale(0.3f, 0.3f, 1.3f), 0.0001f);
            Assert.AreEqual(1f, TimerWarningRules.PulseScale(5f, 0.3f, 1.3f), 0.0001f);
            Assert.AreEqual(1f, TimerWarningRules.PulseScale(0.1f, 0f, 1.3f), 0.0001f, "duration 0 = không đập");
        }

        [Test]
        public void PulseScale_NeverIncreasesOverTime()
        {
            var last = float.MaxValue;
            for (var t = 0f; t <= 0.4f; t += 0.02f)
            {
                var s = TimerWarningRules.PulseScale(t, 0.3f, 1.3f);
                Assert.LessOrEqual(s, last + 1e-5f);
                last = s;
            }
        }

        [Test]
        public void BlinkOn_AlternatesAtGivenFrequency()
        {
            Assert.IsTrue(TimerWarningRules.BlinkOn(0f, 2f));
            Assert.IsFalse(TimerWarningRules.BlinkOn(0.26f, 2f));
            Assert.IsTrue(TimerWarningRules.BlinkOn(0.51f, 2f));
            Assert.IsTrue(TimerWarningRules.BlinkOn(1f, 0f), "hz 0 = luôn sáng");
        }

        [Test]
        public void FeelConfigDefaults_MatchSpec()
        {
            var c = ScriptableObject.CreateInstance<FeelConfig>();
            try
            {
                Assert.AreEqual(1.3f, c.timerPulseScale, 0.0001f, "đập ~1.3x");
                Assert.Greater(c.timerUrgentPulseScale, c.timerPulseScale, "≤3s đập mạnh hơn");
                Assert.Less(c.timerUrgentPulseSeconds, c.timerPulseSeconds, "≤3s đập nhanh hơn");
                Assert.Greater(c.timerUrgentBlinkHz, c.timerBlinkHz, "≤3s nhấp nháy nhanh hơn");
                Assert.AreEqual(3f, c.timerUrgentSeconds, 0.0001f);
                Assert.Greater(c.timerWarnTextColor.r, 0.8f);
                Assert.Less(c.timerWarnTextColor.g, 0.4f, "chữ số đỏ rõ");
                Assert.Greater(c.timerWarnFillColor.a, 0.8f, "nền đỏ không mờ nhạt");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(c);
            }
        }
    }
}
