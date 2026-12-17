using Poinpy.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Poinpy.Core
{
    public static class SceneLoader
    {
        public static readonly SceneId[] BuildOrder = { SceneId.Boot, SceneId.Hub, SceneId.Game, SceneId.Tutorial };

        public const string ScenesFolder = "Assets/_Project/Scenes";

        public static bool IsLoading { get; private set; }

        public static string GetSceneName(SceneId id) => id.ToString();

        public static string GetScenePath(SceneId id) => $"{ScenesFolder}/{GetSceneName(id)}.unity";

        public static bool TryGetSceneId(string scenePath, out SceneId id)
        {
            id = SceneId.Boot;
            if (string.IsNullOrEmpty(scenePath)) return false;
            var normalized = scenePath.Replace('\\', '/');
            foreach (var candidate in BuildOrder)
            {
                if (string.Equals(normalized, GetScenePath(candidate), System.StringComparison.OrdinalIgnoreCase))
                {
                    id = candidate;
                    return true;
                }
            }
            return false;
        }

        public static bool Load(SceneId id)
        {
            if (IsLoading)
            {
                Debug.LogWarning($"[SceneLoader] Đang load scene khác, bỏ qua yêu cầu {id}.");
                return false;
            }

            if (!Application.CanStreamedLevelBeLoaded(GetSceneName(id)))
            {
                Debug.LogError($"[SceneLoader] Không load được scene {id} – đã có trong Build Settings chưa? (menu Poinpy/Setup/Build Scenes)");
                return false;
            }

            IsLoading = true;
            GameEvents.RaiseSceneLoadStarted(id);

            SceneTransition.Ensure().LoadScene(id, () =>
            {
                IsLoading = false;
                GameEvents.RaiseSceneLoaded(id);
            }, () => IsLoading = false);
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => IsLoading = false;
    }
}
