using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;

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

        public void ConfigureMode(bool settingsOnly)
        {
            if (titleText != null) titleText.SetText(settingsOnly ? "SETTINGS" : "PAUSED");
            if (resumeLabelText != null) resumeLabelText.SetText(settingsOnly ? "CLOSE" : "RESUME");
            if (restartButton != null) restartButton.gameObject.SetActive(!settingsOnly);
            if (garageButton != null) garageButton.gameObject.SetActive(!settingsOnly);
        }

        private void OnEnable()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(HandleResume);
            if (restartButton != null) restartButton.onClick.AddListener(HandleRestart);
            if (garageButton != null) garageButton.onClick.AddListener(HandleGarage);
            if (dimmerButton != null) dimmerButton.onClick.AddListener(HandleResume);

            SyncTogglesFromSave();

            if (soundToggle != null) soundToggle.onValueChanged.AddListener(HandleSoundChanged);
            if (hapticsToggle != null) hapticsToggle.onValueChanged.AddListener(HandleHapticsChanged);
        }

        private void OnDisable()
        {
            if (resumeButton != null) resumeButton.onClick.RemoveListener(HandleResume);
            if (restartButton != null) restartButton.onClick.RemoveListener(HandleRestart);
            if (garageButton != null) garageButton.onClick.RemoveListener(HandleGarage);
            if (dimmerButton != null) dimmerButton.onClick.RemoveListener(HandleResume);
            if (soundToggle != null) soundToggle.onValueChanged.RemoveListener(HandleSoundChanged);
            if (hapticsToggle != null) hapticsToggle.onValueChanged.RemoveListener(HandleHapticsChanged);
        }

        private void SyncTogglesFromSave()
        {
            if (upgradeManager == null || upgradeManager.SaveData == null) return;

            if (soundToggle != null) soundToggle.SetIsOnWithoutNotify(upgradeManager.SaveData.soundEnabled);
            if (hapticsToggle != null) hapticsToggle.SetIsOnWithoutNotify(upgradeManager.SaveData.hapticsEnabled);
        }

        private void HandleResume() => uiRequests?.RaiseResume();
        private void HandleRestart() => uiRequests?.RaiseRestartRun();
        private void HandleGarage() => uiRequests?.RaiseReturnToGarage();
        private void HandleSoundChanged(bool on) => uiRequests?.RaiseSoundToggle(on);
        private void HandleHapticsChanged(bool on) => uiRequests?.RaiseHapticsToggle(on);
    }
}
