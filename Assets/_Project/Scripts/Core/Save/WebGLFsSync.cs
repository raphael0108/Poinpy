#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
using UnityEngine;

namespace Poinpy.Core
{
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

        private void OnSyncResult(string message) => coalescer.Complete(message);
    }
}
#endif
