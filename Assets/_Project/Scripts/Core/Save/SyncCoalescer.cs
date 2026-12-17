using System;
using UnityEngine;

namespace Poinpy.Core
{
    public class SyncCoalescer
    {
        private readonly Action start;
        private bool running;
        private bool pending;

        public SyncCoalescer(Action start)
        {
            this.start = start ?? throw new ArgumentNullException(nameof(start));
        }

        public bool IsRunning => running;
        public bool IsPending => pending;

        public void Request()
        {
            if (running)
            {
                pending = true;
                return;
            }

            running = true;
            try { start(); }
            catch (Exception e)
            {
                running = false;
                pending = false;
                Debug.LogError($"[SyncCoalescer] Không bắt đầu được đồng bộ: {e}");
            }
        }

        public void Complete(string error)
        {
            running = false;
            if (!string.IsNullOrEmpty(error)) Debug.LogError($"[SyncCoalescer] Đồng bộ IndexedDB lỗi: {error}");

            if (!pending) return;
            pending = false;
            Request();
        }
    }
}
