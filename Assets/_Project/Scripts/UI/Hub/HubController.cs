using Poinpy.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    public class HubController : MonoBehaviour
    {
        [Header("Khung chung")]
        [SerializeField] private HubTopBar topBar;
        [SerializeField] private GameObject bottomBar;
        [SerializeField] private GameObject previewRoot;
        [Tooltip("Home, Gacha, Shop, Wardrobe, Tutorial, Ranking – đúng thứ tự enum HubScreen.")]
        [SerializeField] private GameObject[] screens;
        [SerializeField] private Button[] backButtons;

        [Header("Bottom bar")]
        [SerializeField] private Button gachaTab;
        [SerializeField] private Button shopTab;
        [SerializeField] private Button playButton;
        [SerializeField] private Button wardrobeTab;
        [SerializeField] private Button rankingTab;
        [Tooltip("Chấm đỏ trên ô Xếp hạng khi có thành tựu đã đạt mà chưa nhận thưởng.")]
        [SerializeField] private GameObject rankingDot;

        [Header("Popup")]
        [SerializeField] private PopupAnimator modePopup;
        [SerializeField] private Button soloButton;
        [SerializeField] private Button coopButton;
        [SerializeField] private Button modeCloseButton;
        [SerializeField] private PopupAnimator settingsPopup;
        [SerializeField] private Button settingsCloseButton;
        [Tooltip("Xem lại hướng dẫn (trong Cài đặt) mở màn Tutorial Hub.")]
        [SerializeField] private Button replayTutorialButton;
        [SerializeField] private ConfirmPopup confirmPopup;
        [SerializeField] private RateTablePopup rateTablePopup;
        [SerializeField] private Toast toast;

        public static HubController Current { get; private set; }

        public HubScreen CurrentScreen { get; private set; } = HubScreen.Home;
        public ConfirmPopup Confirm => confirmPopup;
        public HubTopBar TopBar => topBar;
        public bool BackLocked { get; set; }
        public Toast Toast => toast;
        public bool IsModePopupOpen => modePopup.IsOpen;
        public bool IsSettingsOpen => settingsPopup.IsOpen;
        public bool RankingDotVisible => rankingDot != null && rankingDot.activeSelf;

        private void OnEnable()
        {
            RefreshRankingDot();
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed += RefreshRankingDot;
        }

        private void OnDisable()
        {
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed -= RefreshRankingDot;
        }

        private void RefreshRankingDot()
        {
            if (rankingDot == null) return;
            var data = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            rankingDot.SetActive(data != null && Meta.AchievementTracker.ClaimableCount(data, Meta.AchievementTable.Current) > 0);
        }

        private void Awake()
        {
            Current = this;
            gachaTab.onClick.AddListener(() => Show(HubScreen.Gacha));
            shopTab.onClick.AddListener(() => Show(HubScreen.Shop));
            wardrobeTab.onClick.AddListener(() => Show(HubScreen.Wardrobe));
            rankingTab.onClick.AddListener(() => Show(HubScreen.Ranking));
            playButton.onClick.AddListener(modePopup.Open);
            modeCloseButton.onClick.AddListener(modePopup.Close);
            soloButton.onClick.AddListener(StartSolo);
            coopButton.interactable = false;
            topBar.SettingsButton.onClick.AddListener(settingsPopup.Open);
            settingsCloseButton.onClick.AddListener(settingsPopup.Close);
            replayTutorialButton.onClick.AddListener(OpenTutorialHub);
            foreach (var back in backButtons) back.onClick.AddListener(() => Show(HubScreen.Home));

            modePopup.Close();
            settingsPopup.Close();
            confirmPopup.Close();
            if (rateTablePopup != null) rateTablePopup.Close();
            toast.gameObject.SetActive(false);
            Show(HubScreen.Home);
            if (HubLaunchIntent.ConsumeTutorialHub()) Show(HubScreen.Tutorial);
        }

        private void OpenTutorialHub()
        {
            settingsPopup.Close();
            Show(HubScreen.Tutorial);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) HandleBack();
        }

        public void Show(HubScreen screen)
        {
            if (BackLocked && screen != CurrentScreen) return;
            CurrentScreen = screen;
            for (var i = 0; i < screens.Length; i++) screens[i].SetActive(i == (int)screen);
            var home = screen == HubScreen.Home;
            bottomBar.SetActive(home);
            if (previewRoot != null) previewRoot.SetActive(home);
        }

        public bool HandleBack()
        {
            if (BackLocked) return true;
            if (confirmPopup.IsOpen) { confirmPopup.Close(); return true; }
            if (rateTablePopup != null && rateTablePopup.IsOpen) { rateTablePopup.Close(); return true; }
            if (settingsPopup.IsOpen) { settingsPopup.Close(); return true; }
            if (modePopup.IsOpen) { modePopup.Close(); return true; }
            if (CurrentScreen != HubScreen.Home) { Show(HubScreen.Home); return true; }
            return false;
        }

        private void StartSolo()
        {
            soloButton.interactable = false;
            Run.RunLauncher.Begin(Bootstrap.Balance);
            if (!SceneLoader.Load(SceneId.Game))
            {
                Run.RunLauncher.Clear();
                soloButton.interactable = true;
            }
        }
    }
}
