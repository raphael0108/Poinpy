using NUnit.Framework;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Tests
{
    public class InputGateTests
    {
        private static readonly Vector2 Screen1080 = new Vector2(1080f, 1920f);

        [Test]
        public void All_AllowsEverything()
        {
            var g = InputGate.All;
            Assert.IsTrue(g.AllowsPress(new Vector2(10f, 10f), Screen1080));
            Assert.IsTrue(g.AllowsAimView);
            Assert.IsTrue(g.AllowsLaunch);
            Assert.IsTrue(g.AllowsDive);
        }

        [Test]
        public void None_BlocksEverything()
        {
            var g = InputGate.None;
            Assert.IsFalse(g.AllowsPress(new Vector2(500f, 500f), Screen1080));
            Assert.IsFalse(g.AllowsLaunch);
            Assert.IsFalse(g.AllowsDive);
        }

        [Test]
        public void PressArea_RejectsOutside()
        {
            var g = new InputGate { allowAim = true, allowLaunch = true }.WithPressArea(new Rect(0f, 0f, 1f, 0.5f));
            Assert.IsTrue(g.AllowsPress(new Vector2(500f, 900f), Screen1080));
            Assert.IsFalse(g.AllowsPress(new Vector2(500f, 1000f), Screen1080));
        }

        [Test]
        public void AimOnly_DoesNotLaunch()
        {
            var g = new InputGate { allowAim = true };
            Assert.IsTrue(g.AllowsAimView);
            Assert.IsFalse(g.AllowsLaunch);
        }

        [Test]
        public void LaunchWithoutAim_DoesNotLaunch()
        {
            var g = new InputGate { allowLaunch = true };
            Assert.IsFalse(g.AllowsLaunch);
        }

        [Test]
        public void DiveOnly_AllowsPressButNoAim()
        {
            var g = new InputGate { allowDive = true };
            Assert.IsTrue(g.AllowsPress(Vector2.one, Screen1080));
            Assert.IsFalse(g.AllowsAimView);
            Assert.IsTrue(g.AllowsDive);
        }
    }
}
