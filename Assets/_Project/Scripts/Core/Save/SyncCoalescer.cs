using System;
using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>
    /// Gộp các yêu cầu đồng bộ: đang chạy một lần thì yêu cầu mới chỉ đánh dấu "cần chạy lại" (một lần duy nhất khi lần
    /// trước xong), không gọi chồng. Lỗi (từ <c>start</c> hoặc từ <see cref="Complete"/>) được log ra Console.
    /// </summary>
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

        /// <summary>Lần đồng bộ đang chạy đã xong. <paramref name="error"/> rỗng/null = thành công.</summary>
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
