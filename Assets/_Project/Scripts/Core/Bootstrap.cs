using Poinpy.Meta;
using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Core
{
    public class Bootstrap : MonoBehaviour
    {
        [SerializeField] private GameBalance balance;
        [SerializeField] private SkinCatalog skinCatalog;
        [SerializeField] private SceneId firstScene = SceneId.Hub;

        public static Bootstrap Instance { get; private set; }
        public static GameBalance Balance => Instance != null ? Instance.balance : null;
        public static SkinCatalog SkinCatalog => Instance != null ? Instance.skinCatalog : null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (balance == null)
                Debug.LogError("[Bootstrap] Chưa gán GameBalance (menu Poinpy/Setup/Build Scenes sẽ gán).", this);

            Instance = this;
            DontDestroyOnLoad(gameObject);

            var save = SaveSystem.Create(gameObject, balance != null ? balance.defaultSkinId : SaveData.DefaultSkinId);
            if (skinCatalog != null && balance != null && SkinInventory.Sanitize(save.Data, skinCatalog, balance.defaultSkinId))
                save.Commit();
#if UNITY_EDITOR
            FtueRouter.ForceFtue = UnityEditor.SessionState.GetBool(FtueRouter.EditorForceKey, false);
            UnityEditor.SessionState.EraseBool(FtueRouter.EditorForceKey);
#endif
            var defaultSkin = balance != null ? balance.defaultSkinId : SaveData.DefaultSkinId;
            if (FtueRouter.ShouldAutoComplete(save.Data, defaultSkin)) save.SetFtueCompleted(true);
            Localization.SetLanguage(save.Data.settings.language);
            GraphicsQualityService.ApplySaved();
            AudioManager.Create(gameObject, save.Data.settings);
            AchievementService.Create(gameObject);
            AchievementPopupLayer.Create(gameObject);
        }

        private void Start()
        {
            if (Instance != this) return;
#if UNITY_EDITOR
            if (TryLoadEditorReturnScene()) return;
#endif
            if (DevShortcuts.Enabled && Poinpy.Run.RunLauncher.TryQueueDev(balance != null ? balance.stagesPerRun : 4))
            {
                SceneLoader.Load(SceneId.Game);
                return;
            }
            var save = SaveSystem.Instance;
            var skin = balance != null ? balance.defaultSkinId : SaveData.DefaultSkinId;
            SceneLoader.Load(FtueRouter.FirstScene(save != null ? save.Data : null, skin, firstScene));
        }

#if UNITY_EDITOR
        public const string EditorReturnSceneKey = "Poinpy.PlayFromBoot.ReturnScene";

        private static bool TryLoadEditorReturnScene()
        {
            var path = UnityEditor.SessionState.GetString(EditorReturnSceneKey, string.Empty);
            UnityEditor.SessionState.EraseString(EditorReturnSceneKey);
            if (string.IsNullOrEmpty(path)) return false;

            if (SceneLoader.TryGetSceneId(path, out var id))
                return id != SceneId.Boot && SceneLoader.Load(id);

            if (!System.IO.File.Exists(path)) return false;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                path, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            return true;
        }
#endif

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
