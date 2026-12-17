#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>
    /// Đẩy <c>/idbfs</c> xuống IndexedDB (<c>FS.syncfs</c>) sau khi ghi save. Thư mục cố định nằm ngoài
    /// <c>persistentDataPath</c> nên không được Unity tự đồng bộ. Kết quả JS trả về bằng SendMessage.
    /// </summary>
    public class WebGLFsSync : MonoBehaviour
    {
        private const string ObjectName = "PoinpyFsSync";

        [DllImport("__Internal")]
        private static extern void PoinpyFs_Sync(string gameObjectName, string methodName);

        private SyncCoalescer coalescer;

        public static WebGLFsSync Create()
        {
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            var sync = go.AddComponent<WebGLFsSync>();
            sync.coalescer = new SyncCoalescer(() => PoinpyFs_Sync(ObjectName, nameof(OnSyncResult)));
            return sync;
        }

        public void Request() => coalescer.Request();

        // Gọi từ PoinpyFs.jslib qua SendMessage; message rỗng = thành công.
        private void OnSyncResult(string message) => coalescer.Complete(message);
    }
}
#endif
