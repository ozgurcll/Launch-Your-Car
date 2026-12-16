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

        private bool _enabled = true;

        private void OnEnable()
        {
            if (runEvents != null)
            {
                runEvents.LaunchExecuted += HandleLaunchExecuted;
                runEvents.ObstacleHit += HandleObstacleHit;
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
                runEvents.LaunchExecuted -= HandleLaunchExecuted;
                runEvents.ObstacleHit -= HandleObstacleHit;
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

        private void HandleLaunchExecuted(LaunchOutcome _) => TriggerHaptic();
        private void HandleObstacleHit(string _) => TriggerHaptic();

        public void TriggerHaptic()
        {
            if (!_enabled) return;
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
