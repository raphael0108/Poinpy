using Poinpy.Meta;
using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>
    /// Đặt trong scene Game: cung cấp <see cref="GameBalance"/> cho gameplay. Ưu tiên bản của Bootstrap;
    /// khi bấm Play thẳng scene Game (không qua Boot) thì dùng bản gán ở đây.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameContext : MonoBehaviour
    {
        [SerializeField] private GameBalance balance;
        [SerializeField] private SkinCatalog skinCatalog;

        private static GameContext instance;

        public static GameBalance Balance
        {
            get
            {
                if (Bootstrap.Balance != null) return Bootstrap.Balance;
                return instance != null ? instance.balance : null;
            }
        }

        /// <summary>Ưu tiên bản của Bootstrap; Play thẳng scene thì dùng bản gán ở đây.</summary>
        public static SkinCatalog SkinCatalog
        {
            get
            {
                if (Bootstrap.SkinCatalog != null) return Bootstrap.SkinCatalog;
                return instance != null ? instance.skinCatalog : null;
            }
        }

        private void Awake()
        {
            instance = this;
            if (Balance == null)
                Debug.LogError("[GameContext] Chưa gán GameBalance (menu Poinpy/Build/Game Scene sẽ gán).", this);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
