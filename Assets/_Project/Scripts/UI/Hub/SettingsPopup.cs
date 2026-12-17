using Poinpy.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    public class SettingsPopup : MonoBehaviour
    {
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Button viButton;
        [SerializeField] private Button enButton;
        [SerializeField] private UiSkinElement viElement;
        [SerializeField] private UiSkinElement enElement;
        [SerializeField] private Button goalButton;
        [SerializeField] private UiSwitch goalSwitch;
        [SerializeField] private Button shakeButton;
        [SerializeField] private UiSwitch shakeSwitch;
        [SerializeField] private Outline viOutline;
        [SerializeField] private Outline enOutline;
        [SerializeField] private TMP_Text viLabel;
        [SerializeField] private TMP_Text enLabel;
        [SerializeField] private Button replayButton;
        [Tooltip("Ba nút Thấp / Vừa / Cao (theo thứ tự GraphicsQuality).")]
        [SerializeField] private Button[] qualityButtons;
        [SerializeField] private UiSkinElement[] qualityElements;
        [SerializeField] private Outline[] qualityOutlines;
        [SerializeField] private TMP_Text[] qualityLabels;

        private static readonly Color IdleText = new Color(1f, 1f, 1f, 0.6f);

        private bool wired;
        private bool volumeDirty;

        public Button ReplayButton => replayButton;
        public Slider MusicSlider => musicSlider;
        public Slider SfxSlider => sfxSlider;
        public bool StageGoalOn { get; private set; } = true;
        public bool ScreenShakeOn { get; private set; } = true;
        public int GraphicsQualityLevel { get; private set; } = GraphicsQuality.Default;

        private static SaveSystem Save => SaveSystem.Instance;

        private void Wire()
        {
            if (wired) return;
            wired = true;
            musicSlider.onValueChanged.AddListener(_ => OnVolumeDragged());
            sfxSlider.onValueChanged.AddListener(_ => OnVolumeDragged());
            foreach (var slider in new[] { musicSlider, sfxSlider })
            {
                var notifier = slider.GetComponent<SliderReleaseNotifier>() ?? slider.gameObject.AddComponent<SliderReleaseNotifier>();
                notifier.Released += FlushVolumes;
            }
            sfxSlider.GetComponent<SliderReleaseNotifier>().Released += () => AudioManager.Play(SfxId.SliderSample);
            viButton.onClick.AddListener(() => SelectLanguage(SaveSettings.LanguageVi));
            enButton.onClick.AddListener(() => SelectLanguage(SaveSettings.LanguageEn));
            goalButton.onClick.AddListener(() => SetStageGoal(!StageGoalOn));
            shakeButton.onClick.AddListener(() => SetScreenShake(!ScreenShakeOn));
            for (var i = 0; i < qualityButtons.Length; i++)
            {
                var level = i;
                qualityButtons[i].onClick.AddListener(() => SetGraphicsQuality(level));
            }
        }

        private void OnVolumeDragged()
        {
            volumeDirty = true;
            if (AudioManager.Instance != null) AudioManager.Instance.SetVolumes(musicSlider.value, sfxSlider.value);
        }

        private void OnEnable()
        {
            Wire();
            var settings = Save != null ? Save.Data.settings : new SaveSettings();
            musicSlider.SetValueWithoutNotify(settings.musicVolume);
            sfxSlider.SetValueWithoutNotify(settings.sfxVolume);
            volumeDirty = false;
            StageGoalOn = settings.showStageGoal;
            ScreenShakeOn = settings.screenShake;
            GraphicsQualityLevel = GraphicsQuality.Normalize(settings.graphicsQuality);
            ShowLanguage(Localization.Language);
            ShowStageGoal();
            ShowScreenShake();
            ShowGraphicsQuality();
        }

        private void OnDisable() => FlushVolumes();

        public void FlushVolumes()
        {
            if (!volumeDirty) return;
            volumeDirty = false;
            if (Save != null) Save.SetVolumes(musicSlider.value, sfxSlider.value);
        }

        public void SelectLanguage(string language)
        {
            if (!SaveSettings.IsValidLanguage(language)) return;
            Localization.SetLanguage(language);
            ShowLanguage(language);
            if (Save != null) Save.SetLanguage(language);
        }

        public void SetStageGoal(bool on)
        {
            StageGoalOn = on;
            ShowStageGoal();
            if (Save != null) Save.SetShowStageGoal(on);
        }

        public void SetScreenShake(bool on)
        {
            ScreenShakeOn = on;
            ShowScreenShake();
            if (Save != null) Save.SetScreenShake(on);
        }

        public void SetGraphicsQuality(int level)
        {
            GraphicsQualityLevel = GraphicsQuality.Normalize(level);
            ShowGraphicsQuality();
            GraphicsQualityService.Set(GraphicsQualityLevel);
        }

        private void ShowGraphicsQuality()
        {
            for (var i = 0; i < qualityButtons.Length; i++)
                Style(qualityElements[i], qualityOutlines[i], qualityLabels[i], i == GraphicsQualityLevel);
        }

        private void ShowLanguage(string language)
        {
            Style(viElement, viOutline, viLabel, language == SaveSettings.LanguageVi);
            Style(enElement, enOutline, enLabel, language == SaveSettings.LanguageEn);
        }

        private static void Style(UiSkinElement element, Outline outline, TMP_Text label, bool selected)
        {
            element.ConfigureButton(selected ? UiButtonStyle.Orange : UiButtonStyle.Gray, UiButtonShape.Large);
            element.Apply(UiSkin.Current);
            if (outline != null) outline.enabled = selected;
            if (label != null) label.color = selected ? Color.white : IdleText;
        }

        private void ShowStageGoal() => goalSwitch.SetIsOn(StageGoalOn, false);

        private void ShowScreenShake() => shakeSwitch.SetIsOn(ScreenShakeOn, false);
    }
}
