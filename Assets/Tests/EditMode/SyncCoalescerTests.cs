using NUnit.Framework;
using Poinpy.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace Poinpy.Tests
{
    /// <summary>Gộp lần đồng bộ IndexedDB: không gọi chồng, lỗi hiện ra Console.</summary>
    public class SyncCoalescerTests
    {
        private int started;
        private SyncCoalescer sync;

        [SetUp]
        public void SetUp()
        {
            started = 0;
            sync = new SyncCoalescer(() => started++);
        }

        [Test]
        public void Request_WhenIdle_StartsOnce()
        {
            sync.Request();
            Assert.AreEqual(1, started);
            Assert.IsTrue(sync.IsRunning);
        }

        [Test]
        public void Request_WhileRunning_DoesNotStartAgain()
        {
            sync.Request();
            sync.Request();
            sync.Request();
            Assert.AreEqual(1, started);
            Assert.IsTrue(sync.IsPending);
        }

        [Test]
        public void Complete_WithPending_RunsExactlyOneMore()
        {
            sync.Request();
            sync.Request();
            sync.Request();

            sync.Complete("");

            Assert.AreEqual(2, started, "nhiều yêu cầu trong lúc chạy gộp thành một lần chạy lại");
            Assert.IsTrue(sync.IsRunning);
            Assert.IsFalse(sync.IsPending);

            sync.Complete("");
            Assert.AreEqual(2, started);
            Assert.IsFalse(sync.IsRunning);
        }

        [Test]
        public void Complete_WithoutPending_GoesIdle_ThenNextRequestStarts()
        {
            sync.Request();
            sync.Complete(null);
            Assert.IsFalse(sync.IsRunning);

            sync.Request();
            Assert.AreEqual(2, started);
        }

        [Test]
        public void Complete_WithError_LogsToConsole()
        {
            sync.Request();
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("IndexedDB.*quota"));
            sync.Complete("quota exceeded");
            Assert.IsFalse(sync.IsRunning);
        }

        [Test]
        public void Complete_WithErrorAndPending_StillRunsPending()
        {
            sync.Request();
            sync.Request();
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("boom"));
            sync.Complete("boom");
            Assert.AreEqual(2, started);
        }

        [Test]
        public void StartThrows_IsLogged_AndDoesNotWedgeTheQueue()
        {
            var calls = 0;
            var failing = new SyncCoalescer(() =>
            {
                calls++;
                if (calls == 1) throw new System.InvalidOperationException("no fs");
            });

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("no fs"));
            Assert.DoesNotThrow(() => failing.Request());
            Assert.IsFalse(failing.IsRunning);

            failing.Request();
            Assert.AreEqual(2, calls, "lần sau vẫn chạy được");
        }
    }
}
