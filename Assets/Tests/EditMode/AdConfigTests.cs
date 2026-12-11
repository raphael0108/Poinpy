using NUnit.Framework;
using Poinpy.Core;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Tests.EditMode
{
    public class AdConfigTests
    {
        [Test]
        public void Asset_ExistsWithGoogleTestIds_RealIdsEmpty()
        {
            var config = Resources.Load<AdConfig>("AdConfig");
            Assert.IsNotNull(config, "Thiếu Data/Resources/AdConfig.asset – chạy Poinpy/Build/Ad Config.");
            Assert.IsTrue(config.UseTestIds);
            Assert.AreEqual("ca-app-pub-3940256099942544/5224354917", config.RewardedUnitId);
            Assert.AreEqual("ca-app-pub-3940256099942544/1033173712", config.InterstitialUnitId);
            Assert.AreEqual("ca-app-pub-3940256099942544~3347511713", config.AppIdAndroid);
        }

        [Test]
        public void ReleaseMode_WithEmptyRealIds_NeverFallsBackToTestIds()
        {
            var config = ScriptableObject.CreateInstance<AdConfig>();
            var so = new SerializedObject(config);
            so.FindProperty("useTestIds").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsFalse(config.UseTestIds);
            Assert.AreEqual(string.Empty, config.RewardedUnitId);
            Assert.IsFalse(config.HasRewardedId);
            Object.DestroyImmediate(config);
        }

        [Test]
        public void Mock_NotReadyAndFail_CallOnFailedNeverReward()
        {
            var before = MockAdService.Mode;
            var go = new GameObject("ad");
            try
            {
                var ad = go.AddComponent<MockAdService>();
                foreach (var mode in new[] { MockAdMode.NotReady, MockAdMode.AlwaysFail })
                {
                    MockAdService.Mode = mode;
                    Assert.AreEqual(mode != MockAdMode.NotReady, ad.IsRewardedReady);
                    var failed = false;
                    ad.ShowRewarded(() => Assert.Fail("không được thưởng"), () => failed = true);
                    Assert.IsTrue(failed, $"{mode}: phải gọi onFailed ngay.");
                }
            }
            finally
            {
                MockAdService.Mode = before;
                Object.DestroyImmediate(go);
            }
        }
    }
}
