using Poinpy.Core;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.DebugTools
{
    public static class FtueDebugMenu
    {
        [MenuItem("Poinpy/Debug/Reset FTUE", priority = 44)]
        private static void ResetFtue()
        {
            SessionState.SetBool(FtueRouter.EditorForceKey, true);
            SaveDebugMenu.EditSave(d => d.ftueCompleted = false);
            Debug.Log("[FtueDebugMenu] Đã đặt FTUE chưa xong. Bấm Poinpy/Play From Boot để vào Tutorial.");
        }

        [MenuItem("Poinpy/Debug/Skip FTUE", priority = 45)]
        private static void SkipFtue()
        {
            SessionState.EraseBool(FtueRouter.EditorForceKey);
            SaveDebugMenu.EditSave(d => d.ftueCompleted = true);
            Debug.Log("[FtueDebugMenu] Đã đánh dấu FTUE hoàn thành.");
        }
    }
}
