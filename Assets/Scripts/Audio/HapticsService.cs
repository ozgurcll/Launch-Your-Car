using UnityEngine;
using LaunchYourCar.Core;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;

namespace LaunchYourCar.Audio
{
    public class HapticsService : MonoBehaviour
    {
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private RunEventsSO runEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;
        [SerializeField, Min(0.02f)] private float minIntervalSeconds = 0.06f;

        private bool _enabled = true;
        private float _lastTriggerTime = -10f;

        private void OnEnable()
        {
            if (runEvents != null)
            {
                runEvents.HapticRequested += HandleHapticRequested;
            }

            if (uiRequests != null)
            {
                uiRequests.HapticsToggleChanged += HandleHapticsToggleChanged;
            }
        }

        private void OnDisable()
        {
            if (runEvents != null)
            {
                runEvents.HapticRequested -= HandleHapticRequested;
            }

            if (uiRequests != null)
            {
                uiRequests.HapticsToggleChanged -= HandleHapticsToggleChanged;
            }
        }

        private void Start()
        {
            if (upgradeManager != null && upgradeManager.SaveData != null)
            {
                _enabled = upgradeManager.SaveData.hapticsEnabled;
            }
        }

        private void HandleHapticsToggleChanged(bool enabled)
        {
            _enabled = enabled;
        }

        private void HandleHapticRequested(HapticTier tier)
        {
            TriggerHaptic(tier);
        }

        public void TriggerHaptic(HapticTier tier = HapticTier.Light)
        {
            if (!_enabled) return;

            float now = Time.unscaledTime;
            if (now - _lastTriggerTime < minIntervalSeconds) return;
            _lastTriggerTime = now;

#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
