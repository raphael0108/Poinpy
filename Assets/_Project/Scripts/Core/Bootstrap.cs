using Poinpy.Meta;
using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>
    /// Đặt trong scene Boot. Sống suốt game (DontDestroyOnLoad), giữ <see cref="GameBalance"/>,
    /// rồi chuyển sang Hub. Service toàn cục (SaveSystem, Economy, Audio) sẽ được gắn vào đây.
    /// </summary>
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
            if (FtueRouter.ShouldAutoComplete(save.Data, defaultSkin)) save.SetFtueCompleted(true); // người chơi cũ
            Localization.SetLanguage(save.Data.settings.language);
            GraphicsQualityService.ApplySaved(); // 30/60 fps theo Chất lượng đồ hoạ đã lưu
            AudioManager.Create(gameObject, save.Data.settings); // áp âm lượng từ save trước khi phát nhạc (Start → SceneLoader.Load)
            AchievementService.Create(gameObject); // thành tựu + chỉ số + bảng xếp hạng
            AchievementPopupLayer.Create(gameObject); // popup "Đạt thành tựu!" nhỏ, không chặn chơi
        }

        private void Start()
        {
            if (Instance != this) return;
#if UNITY_EDITOR
            if (TryLoadEditorReturnScene()) return;
#endif
            var save = SaveSystem.Instance;
            var skin = balance != null ? balance.defaultSkinId : SaveData.DefaultSkinId;
            SceneLoader.Load(FtueRouter.FirstScene(save != null ? save.Data : null, skin, firstScene));
        }

#if UNITY_EDITOR
        /// <summary>Khoá SessionState do menu Poinpy/Play From Boot ghi: scene đang mở lúc bấm Play.</summary>
        public const string EditorReturnSceneKey = "Poinpy.PlayFromBoot.ReturnScene";

        /// <summary>Editor-only: bấm Play ở scene nào thì sau khi qua Boot quay lại đúng scene đó (thay vì Hub).</summary>
        private static bool TryLoadEditorReturnScene()
        {
            var path = UnityEditor.SessionState.GetString(EditorReturnSceneKey, string.Empty);
            UnityEditor.SessionState.EraseString(EditorReturnSceneKey);
            if (string.IsNullOrEmpty(path)) return false;

            if (SceneLoader.TryGetSceneId(path, out var id))
                return id != SceneId.Boot && SceneLoader.Load(id);

            // Scene thử nghiệm không nằm trong Build Settings (vd. AnimTest).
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
