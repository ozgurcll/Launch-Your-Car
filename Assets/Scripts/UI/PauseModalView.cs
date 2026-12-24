using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;
using LaunchYourCar.Data;
using LaunchYourCar.Core;

namespace LaunchYourCar.UI
{
    public class PauseModalView : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private UpgradeManager upgradeManager;

        [Header("Events")]
        [SerializeField] private UIRequestEventsSO uiRequests;

        [Header("Controls")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Button resumeButton;
        [SerializeField] private TMP_Text resumeLabelText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button garageButton;
        [SerializeField] private Button dimmerButton;
        [SerializeField] private Toggle soundToggle;
        [SerializeField] private Toggle hapticsToggle;

        [Header("Accessibility & Performance Controls (Optional UI Prefab Slots)")]
        [SerializeField] private Slider screenShakeSlider;
        [SerializeField] private Toggle reduceMotionToggle;
        [SerializeField] private Toggle reduceFlashingToggle;
        [SerializeField] private Toggle colorblindToggle;
        [SerializeField] private Toggle batterySaverToggle;

        [Header("Language")]
        [SerializeField] private Button languageButton;
        [SerializeField] private TMP_Text languageValueText;

        private bool _settingsOnly;

        public void ConfigureMode(bool settingsOnly)
        {
            _settingsOnly = settingsOnly;
            if (titleText != null) titleText.SetText(settingsOnly ? Localization.Get("SETTINGS") : Localization.Get("PAUSED"));
            if (resumeLabelText != null) resumeLabelText.SetText(settingsOnly ? Localization.Get("CLOSE") : Localization.Get("RESUME"));
            if (restartButton != null) restartButton.gameObject.SetActive(!settingsOnly);
            if (garageButton != null) garageButton.gameObject.SetActive(!settingsOnly);
        }

        private void OnEnable()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(HandleResume);
            if (restartButton != null) restartButton.onClick.AddListener(HandleRestart);
            if (garageButton != null) garageButton.onClick.AddListener(HandleGarage);
            if (dimmerButton != null) dimmerButton.onClick.AddListener(HandleResume);
            if (languageButton != null) languageButton.onClick.AddListener(HandleLanguageClicked);
            Localization.LanguageChanged += HandleLanguageChanged;

            SyncTogglesFromSave();
            RefreshLanguageLabel();

            if (soundToggle != null) soundToggle.onValueChanged.AddListener(HandleSoundChanged);
            if (hapticsToggle != null) hapticsToggle.onValueChanged.AddListener(HandleHapticsChanged);
            if (screenShakeSlider != null) screenShakeSlider.onValueChanged.AddListener(HandleShakeChanged);
            if (reduceMotionToggle != null) reduceMotionToggle.onValueChanged.AddListener(HandleReduceMotionChanged);
            if (reduceFlashingToggle != null) reduceFlashingToggle.onValueChanged.AddListener(HandleReduceFlashingChanged);
            if (colorblindToggle != null) colorblindToggle.onValueChanged.AddListener(HandleColorblindChanged);
            if (batterySaverToggle != null) batterySaverToggle.onValueChanged.AddListener(HandleBatterySaverChanged);
        }

        private void OnDisable()
        {
            if (resumeButton != null) resumeButton.onClick.RemoveListener(HandleResume);
            if (restartButton != null) restartButton.onClick.RemoveListener(HandleRestart);
            if (garageButton != null) garageButton.onClick.RemoveListener(HandleGarage);
            if (dimmerButton != null) dimmerButton.onClick.RemoveListener(HandleResume);
            if (languageButton != null) languageButton.onClick.RemoveListener(HandleLanguageClicked);
            Localization.LanguageChanged -= HandleLanguageChanged;
            if (soundToggle != null) soundToggle.onValueChanged.RemoveListener(HandleSoundChanged);
            if (hapticsToggle != null) hapticsToggle.onValueChanged.RemoveListener(HandleHapticsChanged);
            if (screenShakeSlider != null) screenShakeSlider.onValueChanged.RemoveListener(HandleShakeChanged);
            if (reduceMotionToggle != null) reduceMotionToggle.onValueChanged.RemoveListener(HandleReduceMotionChanged);
            if (reduceFlashingToggle != null) reduceFlashingToggle.onValueChanged.RemoveListener(HandleReduceFlashingChanged);
            if (colorblindToggle != null) colorblindToggle.onValueChanged.RemoveListener(HandleColorblindChanged);
            if (batterySaverToggle != null) batterySaverToggle.onValueChanged.RemoveListener(HandleBatterySaverChanged);
        }

        private void SyncTogglesFromSave()
        {
            if (upgradeManager == null || upgradeManager.SaveData == null) return;

            var save = upgradeManager.SaveData;
            if (soundToggle != null) soundToggle.SetIsOnWithoutNotify(save.soundEnabled);
            if (hapticsToggle != null) hapticsToggle.SetIsOnWithoutNotify(save.hapticsEnabled);
            if (screenShakeSlider != null) screenShakeSlider.SetValueWithoutNotify(save.screenShakeStrength);
            if (reduceMotionToggle != null) reduceMotionToggle.SetIsOnWithoutNotify(save.reduceMotion);
            if (reduceFlashingToggle != null) reduceFlashingToggle.SetIsOnWithoutNotify(save.reduceFlashing);
            if (colorblindToggle != null) colorblindToggle.SetIsOnWithoutNotify(save.colorblindMode);
            if (batterySaverToggle != null) batterySaverToggle.SetIsOnWithoutNotify(save.targetFrameRate <= 30);
        }

        // The button shows the active language in its own name; the table maps "ENGLISH" to it.
        private void RefreshLanguageLabel()
        {
            if (languageValueText != null) languageValueText.text = Localization.Get("ENGLISH");
        }

        private void HandleLanguageClicked()
        {
            GameLanguage next = Localization.Language == GameLanguage.Turkish ? GameLanguage.English : GameLanguage.Turkish;
            uiRequests?.RaiseLanguage(next);
        }

        private void HandleLanguageChanged()
        {
            ConfigureMode(_settingsOnly);
            RefreshLanguageLabel();
        }

        private void HandleResume() => uiRequests?.RaiseResume();
        private void HandleRestart() => uiRequests?.RaiseRestartRun();
        private void HandleGarage() => uiRequests?.RaiseReturnToGarage();
        private void HandleSoundChanged(bool on) => uiRequests?.RaiseSoundToggle(on);
        private void HandleHapticsChanged(bool on) => uiRequests?.RaiseHapticsToggle(on);
        private void HandleShakeChanged(float strength01) => uiRequests?.RaiseScreenShakeStrength(strength01);
        private void HandleReduceMotionChanged(bool on) => uiRequests?.RaiseReduceMotion(on);
        private void HandleReduceFlashingChanged(bool on) => uiRequests?.RaiseReduceFlashing(on);
        private void HandleColorblindChanged(bool on) => uiRequests?.RaiseColorblindMode(on);
        private void HandleBatterySaverChanged(bool on) => uiRequests?.RaiseTargetFps(on ? 30 : 60);
    }
}
