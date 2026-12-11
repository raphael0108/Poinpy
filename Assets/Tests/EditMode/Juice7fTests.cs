using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Roll-up xu, thông số chuyển cảnh, và chốt lỗi message (message Unity phải đúng chữ ký).</summary>
    public class Juice7fTests
    {
        // "Script error: OnPreCull – The message may not have any parameters." ----------

        private static readonly string[] ParameterlessMessages =
        {
            "OnPreCull", "OnPreRender", "OnPostRender", "OnRenderObject", "OnWillRenderObject", "OnBecameVisible", "OnBecameInvisible",
            "Awake", "Start", "Update", "LateUpdate", "FixedUpdate", "OnEnable", "OnDisable", "OnDestroy",
        };

        private static IEnumerable<Type> RuntimeBehaviours() =>
            typeof(FeelConfig).Assembly.GetTypes().Where(t => typeof(MonoBehaviour).IsAssignableFrom(t));

        private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        [Test]
        public void MonoBehaviours_UnityMessages_HaveNoParameters()
        {
            var bad = new List<string>();
            foreach (var type in RuntimeBehaviours())
            foreach (var method in type.GetMethods(Declared))
            {
                if (Array.IndexOf(ParameterlessMessages, method.Name) >= 0 && method.GetParameters().Length != 0)
                    bad.Add($"{type.Name}.{method.Name}({method.GetParameters().Length} tham số)");
            }
            Assert.IsEmpty(bad, "Unity báo 'Script error … The message may not have any parameters' cho: " + string.Join(", ", bad));
        }

        [Test]
        public void MonoBehaviours_DoNotUseBuiltInCameraCallbacks_UnderUrp()
        {
            // URP không gọi OnPreCull/OnPreRender/OnPostRender của MonoBehaviour → dùng RenderPipelineManager.begin/endCameraRendering.
            var names = new[] { "OnPreCull", "OnPreRender", "OnPostRender" };
            var found = RuntimeBehaviours().SelectMany(t => t.GetMethods(Declared).Where(m => names.Contains(m.Name)).Select(m => $"{t.Name}.{m.Name}")).ToList();
            Assert.IsEmpty(found, "Dự án dùng URP: " + string.Join(", ", found));
        }

        [Test]
        public void CameraShake_SubscribesOnlyToSrpEvents()
        {
            var shake = typeof(Poinpy.Gameplay.CameraShake);
            Assert.IsNull(shake.GetMethod("OnPreCull", Declared));
            Assert.IsNull(shake.GetMethod("OnPostRender", Declared));
            Assert.IsNotNull(shake.GetMethod("OnBeginSrp", Declared), "Rung phải đi qua beginCameraRendering.");
            Assert.IsNotNull(shake.GetMethod("OnEndSrp", Declared), "Rung phải trả vị trí ở endCameraRendering.");
        }

        // ---------- CoinRollup ----------

        [Test]
        public void CoinRollup_WaitsForDelay_ThenCountsUpToTarget()
        {
            var roll = new CoinRollup();
            roll.Set(50, 0.4f, 0.4f);
            Assert.AreEqual(0, roll.Shown);
            Assert.IsTrue(roll.Rolling);
            Assert.IsFalse(roll.Step(0.3f), "Còn đang chờ coin bay.");
            Assert.AreEqual(0, roll.Shown);
            roll.Step(0.2f); // hết chờ, đếm 0.1s
            Assert.Greater(roll.Shown, 0);
            Assert.Less(roll.Shown, 50);
            roll.Step(1f);
            Assert.AreEqual(50, roll.Shown);
            Assert.IsFalse(roll.Rolling);
        }

        [Test]
        public void CoinRollup_NeverOvershoots_AndNeverGoesBackwards()
        {
            var roll = new CoinRollup();
            roll.Set(7, 0f, 0.35f);
            var last = 0;
            for (var i = 0; i < 100; i++)
            {
                roll.Step(0.016f);
                Assert.GreaterOrEqual(roll.Shown, last);
                Assert.LessOrEqual(roll.Shown, 7);
                last = roll.Shown;
            }
            Assert.AreEqual(7, roll.Shown);
        }

        [Test]
        public void CoinRollup_NewCoinsWhileRolling_RetargetWithoutResetting()
        {
            var roll = new CoinRollup();
            roll.Set(10, 0f, 0.4f);
            roll.Step(0.2f);
            var mid = roll.Shown;
            roll.Set(25, 0.4f, 0.4f);
            Assert.AreEqual(25, roll.Target);
            Assert.AreEqual(mid, roll.Shown, "Không giật lùi/nhảy khi có thêm coin.");
            roll.Step(2f);
            Assert.AreEqual(25, roll.Shown);
        }

        [Test]
        public void CoinRollup_Decrease_OrNegativeDelay_SnapsImmediately()
        {
            var roll = new CoinRollup();
            roll.Snap(100);
            roll.Set(40, 0.4f, 0.4f);
            Assert.AreEqual(40, roll.Shown, "Giảm số: nhảy thẳng.");
            roll.Set(90, -1f, 0.4f);
            Assert.AreEqual(90, roll.Shown, "Delay âm = không hiệu ứng (scene không có icon đích).");
            Assert.IsFalse(roll.Rolling);
        }

        // ---------- FeelConfig ----------

        [Test]
        public void FeelConfig_WipeIsShort_AndJuiceNumbersAreSane()
        {
            var feel = ScriptableObject.CreateInstance<FeelConfig>();
            try
            {
                Assert.That(feel.wipeSeconds * 2f, Is.InRange(0.3f, 0.5f), "Một lần chuyển cảnh ~0.4s.");
                Assert.Greater(feel.deathVignetteSeconds, feel.deathFlashSeconds, "Chớp trắng ngắn hơn vignette đỏ.");
                Assert.That(feel.buffDimAlpha, Is.InRange(0f, 0.6f));
                Assert.Greater(feel.buffPickScale, 1f);
                Assert.GreaterOrEqual(feel.coinRollDelaySeconds, 0.3f, "Chờ coin bay (≈ coinFlySeconds) rồi mới đếm.");
                Assert.Greater(feel.portalPullSeconds, 0f);
                Assert.Greater(feel.hubCloudCount, 0);
                Assert.Greater(feel.hubSparkleMax, 0);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(feel);
            }
        }
    }
}
