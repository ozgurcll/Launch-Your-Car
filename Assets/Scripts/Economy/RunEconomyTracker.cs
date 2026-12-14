using UnityEngine;
using LaunchYourCar.Core;
using LaunchYourCar.Data;
using LaunchYourCar.Events;
using LaunchYourCar.Save;

namespace LaunchYourCar.Economy
{
    public class RunEconomyTracker : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private EconomyConfigSO economyConfig;
        [SerializeField] private ChargeConfigSO chargeConfig;

        [Header("Events")]
        [SerializeField] private RunEventsSO runEvents;
        [SerializeField] private EconomyEventsSO economyEvents;

        private int _pickedCoins;
        private int _bonusCoins;
        private int _currentDistanceMeters;
        private LaunchTier _lastLaunchTier = LaunchTier.Good;
        private bool _runActive;

        public int PickedCoins => _pickedCoins;
        public int BonusCoins => _bonusCoins;

        private void OnEnable()
        {
            if (runEvents == null) return;
            runEvents.PhaseChanged += HandlePhaseChanged;
            runEvents.LaunchExecuted += HandleLaunchExecuted;
            runEvents.DistanceChanged += HandleDistanceChanged;
            runEvents.CoinPickedUp += HandleCoinPickedUp;
            runEvents.ZoneEntered += HandleZoneEntered;
        }

        private void OnDisable()
        {
            if (runEvents == null) return;
            runEvents.PhaseChanged -= HandlePhaseChanged;
            runEvents.LaunchExecuted -= HandleLaunchExecuted;
            runEvents.DistanceChanged -= HandleDistanceChanged;
            runEvents.CoinPickedUp -= HandleCoinPickedUp;
            runEvents.ZoneEntered -= HandleZoneEntered;
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.Charging)
            {
                _pickedCoins = 0;
                _bonusCoins = 0;
                _currentDistanceMeters = 0;
                _lastLaunchTier = LaunchTier.Good;
                _runActive = true;
            }
            else if (phase == GamePhase.Garage)
            {
                _runActive = false;
            }
        }

        private void HandleLaunchExecuted(LaunchOutcome outcome)
        {
            _lastLaunchTier = outcome.Tier;
        }

        private void HandleCoinPickedUp(int baseAmount)
        {
            if (!_runActive || baseAmount <= 0) return;

            float mult = upgradeManager != null ? upgradeManager.CurrentStats.CoinMultiplier : 1f;
            int gained = Mathf.Max(1, Mathf.RoundToInt(baseAmount * mult));
            _pickedCoins += gained;
        }

        private void HandleDistanceChanged(int meters)
        {
            if (!_runActive) return;

            _currentDistanceMeters = meters;
            CheckMilestones(meters);
        }

        private void HandleZoneEntered(string zoneId, string displayName, int firstEnterReward)
        {
            if (!_runActive || upgradeManager == null) return;

            SaveData save = upgradeManager.SaveData;
            if (save == null) return;

            if (save.TryUnlockZone(zoneId) && firstEnterReward > 0)
            {
                _bonusCoins += firstEnterReward;
                economyEvents?.RaiseToastRequested($"{displayName}! +{firstEnterReward}");
            }
        }

        private void CheckMilestones(int meters)
        {
            if (economyConfig == null || upgradeManager == null) return;

            SaveData save = upgradeManager.SaveData;
            MilestoneDefinition[] milestones = economyConfig.Milestones;
            if (save == null || milestones == null) return;

            for (int i = 0; i < milestones.Length; i++)
            {
                if (meters >= milestones[i].distanceMeters && save.TryClaimMilestone(milestones[i].distanceMeters))
                {
                    int reward = milestones[i].coinReward;
                    _bonusCoins += reward;
                    runEvents?.RaiseMilestoneReached(milestones[i].distanceMeters, reward);
                    economyEvents?.RaiseToastRequested($"{milestones[i].distanceMeters}m! +{reward}");
                }
            }
        }

        public RunResult FinalizeRun()
        {
            _runActive = false;

            float coinsPerMeter = economyConfig != null ? economyConfig.CoinsPerMeter : 0.2f;
            float coinMult = upgradeManager != null ? upgradeManager.CurrentStats.CoinMultiplier : 1f;
            int distanceCoins = Mathf.FloorToInt(_currentDistanceMeters * coinsPerMeter * coinMult);
            int totalCoins = distanceCoins + _pickedCoins + _bonusCoins;

            int previousBest = 0;
            int newBest = _currentDistanceMeters;
            bool isNewBest = false;

            if (upgradeManager != null && upgradeManager.SaveData != null)
            {
                SaveData save = upgradeManager.SaveData;
                previousBest = save.bestDistanceMeters;
                if (_currentDistanceMeters > save.bestDistanceMeters)
                {
                    save.bestDistanceMeters = _currentDistanceMeters;
                    isNewBest = true;
                    economyEvents?.RaiseBestDistanceChanged(save.bestDistanceMeters);
                }
                newBest = save.bestDistanceMeters;

                save.totalRunsCompleted++;
                int hintCount = chargeConfig != null ? chargeConfig.HintRunCount : 3;
                if (save.totalRunsCompleted >= hintCount)
                {
                    save.tutorialDone = true;
                }

                upgradeManager.AddCoins(totalCoins, saveImmediately: false);
                upgradeManager.SaveNow();
            }

            string suggestedId = upgradeManager != null ? upgradeManager.GetCheapestUpgradeId() : null;

            return new RunResult
            {
                DistanceMeters = _currentDistanceMeters,
                PreviousBestMeters = previousBest,
                BestDistanceMeters = newBest,
                IsNewBest = isNewBest,
                LaunchTier = _lastLaunchTier,
                DistanceCoins = distanceCoins,
                PickupCoins = _pickedCoins,
                BonusCoins = _bonusCoins,
                TotalCoins = totalCoins,
                SuggestedUpgradeId = suggestedId
            };
        }
    }
}
