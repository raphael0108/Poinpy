using Poinpy.Meta;
using UnityEngine;

namespace Poinpy.Core
{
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
