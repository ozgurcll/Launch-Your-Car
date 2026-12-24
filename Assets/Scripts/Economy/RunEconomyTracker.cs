using System.Collections.Generic;
using UnityEngine;
using LaunchYourCar.Core;
using LaunchYourCar.Data;
using LaunchYourCar.Events;
using LaunchYourCar.Gameplay;
using LaunchYourCar.Save;
using LaunchYourCar.Services;

namespace LaunchYourCar.Economy
{
    public class RunEconomyTracker : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private EconomyConfigSO economyConfig;
        [SerializeField] private ChargeConfigSO chargeConfig;
        [SerializeField] private ZoneCatalogSO zoneCatalog;
        [SerializeField] private StuntComboTracker stuntTracker;
        [SerializeField] private MonoBehaviour rewardedAdServiceComponent;

        [Header("Events")]
        [SerializeField] private RunEventsSO runEvents;
        [SerializeField] private EconomyEventsSO economyEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        private readonly List<int> _pendingMilestones = new List<int>(10);
        private readonly List<string> _pendingZones = new List<string>(4);

        private IRewardedAdService _adService;
        private int _pickedCoins;
        private int _milestoneCoins;
        private int _currentDistanceMeters;
        private int _nextJackpotMeters = 500;
        private LaunchTier _lastLaunchTier = LaunchTier.Good;
        private float _lastLaunchCoinMult = 1f;
        private bool _runActive;
        private int _lastDoubleEligibleCoins;
        private bool _doubleAdClaimedThisResult;
        private int _runStartBestMeters;
        private bool _bestPassedThisRun;
        private bool _hasLuckyRunBonus;
        private bool _luckyRunRolled;
        private LuckyRunBonusDefinition _luckyRunBonus;

        public int PickedCoins => _pickedCoins;
        public int BonusCoins => _milestoneCoins;

        private void Awake()
        {
            _adService = rewardedAdServiceComponent as IRewardedAdService;
            if (_adService == null) _adService = GetComponent<IRewardedAdService>();
        }

        private void OnEnable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged += HandlePhaseChanged;
                runEvents.LaunchExecuted += HandleLaunchExecuted;
                runEvents.DistanceChanged += HandleDistanceChanged;
                runEvents.CoinPickedUp += HandleCoinPickedUp;
                runEvents.ZoneEntered += HandleZoneEntered;
            }

            if (uiRequests != null)
            {
                uiRequests.ResultsDoubleCoinsAdRequested += HandleDoubleCoinsAdRequested;
            }
        }

        private void OnDisable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged -= HandlePhaseChanged;
                runEvents.LaunchExecuted -= HandleLaunchExecuted;
                runEvents.DistanceChanged -= HandleDistanceChanged;
                runEvents.CoinPickedUp -= HandleCoinPickedUp;
                runEvents.ZoneEntered -= HandleZoneEntered;
            }

            if (uiRequests != null)
            {
                uiRequests.ResultsDoubleCoinsAdRequested -= HandleDoubleCoinsAdRequested;
            }
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.Charging)
            {
                _pickedCoins = 0;
                _milestoneCoins = 0;
                _currentDistanceMeters = 0;
                _nextJackpotMeters = 500;
                _lastLaunchTier = LaunchTier.Good;
                _lastLaunchCoinMult = 1f;
                _pendingMilestones.Clear();
                _pendingZones.Clear();
                _lastDoubleEligibleCoins = 0;
                _doubleAdClaimedThisResult = false;
                _runStartBestMeters = upgradeManager != null ? upgradeManager.BestDistanceMeters : 0;
                _bestPassedThisRun = false;
                _runActive = true;

                // The roll is kept until the run is finalized, so restarting from pause cannot re-roll it.
                if (!_luckyRunRolled)
                {
                    _luckyRunRolled = true;
                    RollLuckyRunBonus();
                }
            }
            else if (phase == GamePhase.Garage)
            {
                _pendingMilestones.Clear();
                _pendingZones.Clear();
                _runActive = false;
            }
        }

        private void HandleLaunchExecuted(LaunchOutcome outcome)
        {
            _lastLaunchTier = outcome.Tier;
            _lastLaunchCoinMult = outcome.CoinMultiplier >= 1f ? outcome.CoinMultiplier : 1f;
        }

        private void HandleCoinPickedUp(int baseAmount)
        {
            if (!_runActive || baseAmount <= 0) return;

            float mult = upgradeManager != null ? upgradeManager.CurrentStats.CoinMultiplier : 1f;
            float pickupMult = upgradeManager != null && upgradeManager.CurrentStats.PickupCoinMultiplier > 0.01f
                ? upgradeManager.CurrentStats.PickupCoinMultiplier : 1f;
            int gained = Mathf.Max(1, Mathf.RoundToInt(baseAmount * mult * pickupMult));
            _pickedCoins += gained;
        }

        private void HandleDistanceChanged(int meters)
        {
            if (!_runActive) return;

            _currentDistanceMeters = meters;
            CheckMilestones(meters);
            CheckDistanceJackpot(meters);
            CheckBestDistancePassed(meters);
        }

        // Personal best marker: celebrate the moment this run passes the previous record.
        private void CheckBestDistancePassed(int meters)
        {
            if (_bestPassedThisRun || _runStartBestMeters <= 0 || meters <= _runStartBestMeters) return;

            _bestPassedThisRun = true;
            economyEvents?.RaiseToastRequested(Localization.Get("NEW BEST!"));
            runEvents?.RaiseHapticRequested(HapticTier.Success);
        }

        // Lucky Run: some runs roll a random coin boost, announced while charging.
        private void RollLuckyRunBonus()
        {
            _hasLuckyRunBonus = false;
            if (economyConfig == null || upgradeManager == null || upgradeManager.SaveData == null) return;

            int runsCompleted = upgradeManager.SaveData.totalRunsCompleted;
            _hasLuckyRunBonus = economyConfig.TryRollLuckyRunBonus(runsCompleted, Random.value, Random.value, out _luckyRunBonus);
            if (_hasLuckyRunBonus && !string.IsNullOrEmpty(_luckyRunBonus.toastText))
            {
                economyEvents?.RaiseToastRequested(Localization.Get(_luckyRunBonus.toastText));
            }
        }

        private float GetLuckyRunMultiplier(LuckyRunBonusType type)
        {
            return _hasLuckyRunBonus && _luckyRunBonus.type == type ? Mathf.Max(1f, _luckyRunBonus.multiplier) : 1f;
        }

        // Results "next goal" line: nearest unclaimed milestone or locked car.
        // Milestones restart with each Rebirth cycle, cars unlock on the all-time best.
        private void FindNextGoal(int bestMeters, out int goalMeters, out int remainingMeters, out int rewardCoins, out string carName)
        {
            goalMeters = 0;
            remainingMeters = 0;
            rewardCoins = 0;
            carName = null;
            if (upgradeManager == null || upgradeManager.SaveData == null) return;

            SaveData save = upgradeManager.SaveData;
            int cycleBestMeters = save.cycleBestDistanceMeters;
            MilestoneDefinition[] milestones = economyConfig != null ? economyConfig.Milestones : null;
            if (milestones != null)
            {
                for (int i = 0; i < milestones.Length; i++)
                {
                    int dist = milestones[i].distanceMeters;
                    if (dist <= cycleBestMeters || save.IsMilestoneClaimed(dist)) continue;
                    if (goalMeters <= 0 || dist < goalMeters)
                    {
                        goalMeters = dist;
                        remainingMeters = dist - cycleBestMeters;
                        rewardCoins = milestones[i].coinReward;
                    }
                }
            }

            VehicleDefinition nextCar = upgradeManager.FindNextLockedVehicle(bestMeters);
            if (nextCar != null && (goalMeters <= 0 || nextCar.unlockDistanceMeters - bestMeters < remainingMeters))
            {
                goalMeters = nextCar.unlockDistanceMeters;
                remainingMeters = nextCar.unlockDistanceMeters - bestMeters;
                rewardCoins = 0;
                carName = nextCar.displayName;
            }
        }

        // eco_jackpot (Gold Rain): surprise coin burst every 500m (Skill Tree Spec §4.2).
        private void CheckDistanceJackpot(int meters)
        {
            if (upgradeManager == null) return;
            float jackpotBonus = upgradeManager.CurrentStats.DistanceJackpotBonus;
            if (jackpotBonus <= 0.01f) return;

            while (meters >= _nextJackpotMeters)
            {
                int burst = Mathf.RoundToInt(100f * jackpotBonus * upgradeManager.CurrentStats.CoinMultiplier);
                _pickedCoins += burst;
                economyEvents?.RaiseToastRequested(Localization.Format("GOLD RAIN! +{0}", burst));
                _nextJackpotMeters += 500;
            }
        }

        private void HandleZoneEntered(string zoneId, string displayName, int firstEnterReward)
        {
            if (!_runActive || upgradeManager == null || string.IsNullOrEmpty(zoneId)) return;

            SaveData save = upgradeManager.SaveData;
            if (save == null) return;

            if (!save.IsZoneUnlocked(zoneId) && !_pendingZones.Contains(zoneId))
            {
                _pendingZones.Add(zoneId);
                if (firstEnterReward > 0)
                {
                    _milestoneCoins += firstEnterReward;
                    economyEvents?.RaiseToastRequested(Localization.Format("{0}! +{1}", Localization.Get(displayName), firstEnterReward));
                }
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
                int dist = milestones[i].distanceMeters;
                if (meters >= dist && !save.IsMilestoneClaimed(dist) && !_pendingMilestones.Contains(dist))
                {
                    _pendingMilestones.Add(dist);
                    int reward = milestones[i].coinReward;
                    _milestoneCoins += reward;
                    runEvents?.RaiseMilestoneReached(dist, reward);
                    economyEvents?.RaiseToastRequested($"{dist}m! +{reward}");
                }
            }
        }

        public RunResult FinalizeRun()
        {
            _runActive = false;

            float coinsPerMeter = economyConfig != null ? economyConfig.CoinsPerMeter : 0.2f;
            float coinMult = upgradeManager != null ? upgradeManager.CurrentStats.CoinMultiplier : 1f;
            float overdriveMult = zoneCatalog != null ? zoneCatalog.GetOverdriveCoinMultiplier(_currentDistanceMeters) : 1f;

            float launchCoinMult = _lastLaunchCoinMult >= 1f ? _lastLaunchCoinMult : 1f;
            int distanceCoins = Mathf.FloorToInt(_currentDistanceMeters * coinsPerMeter * coinMult * overdriveMult * launchCoinMult
                                                 * GetLuckyRunMultiplier(LuckyRunBonusType.DistanceCoins));
            int pickupCoins = Mathf.FloorToInt(_pickedCoins * launchCoinMult * GetLuckyRunMultiplier(LuckyRunBonusType.PickupCoins));
            int rawStuntCoins = stuntTracker != null ? stuntTracker.CollectFinalStuntCoins() : 0;
            int stuntCoins = Mathf.FloorToInt(rawStuntCoins * launchCoinMult * GetLuckyRunMultiplier(LuckyRunBonusType.StuntCoins));
            // GDD v1.0 §3.1 & §7.1: launchCoinMult applies to Distance + Pickup + Stunt coins, never to Milestones.
            int bonusCoins = stuntCoins + _milestoneCoins;
            int totalCoins = distanceCoins + pickupCoins + bonusCoins;

            // GDD v1.0 §7.4: Results 2x Coin Ad doubles distance + pickup + stunt coins (excludes milestones).
            int eligibleForDouble = distanceCoins + pickupCoins + stuntCoins;
            if (economyConfig != null)
            {
                ResultsDoubleCoinAdSettings cfg = economyConfig.ResultsDoubleCoinAd;
                if (!cfg.enabled || eligibleForDouble < cfg.minEligibleCoins)
                {
                    eligibleForDouble = 0;
                }
            }
            _lastDoubleEligibleCoins = eligibleForDouble;
            _doubleAdClaimedThisResult = false;

            int previousBest = 0;
            int newBest = _currentDistanceMeters;
            bool isNewBest = false;
            string unlockedCarId = null;
            string unlockedCarName = null;
            int welcomeBonusCoins = 0;

            if (upgradeManager != null && upgradeManager.SaveData != null)
            {
                SaveData save = upgradeManager.SaveData;

                for (int i = 0; i < _pendingZones.Count; i++) save.TryUnlockZone(_pendingZones[i]);
                for (int i = 0; i < _pendingMilestones.Count; i++) save.TryClaimMilestone(_pendingMilestones[i]);

                if (_currentDistanceMeters > save.cycleBestDistanceMeters)
                {
                    save.cycleBestDistanceMeters = _currentDistanceMeters;
                }

                previousBest = Mathf.Max(save.allTimeBestDistanceMeters, save.bestDistanceMeters);
                if (_currentDistanceMeters > previousBest)
                {
                    save.bestDistanceMeters = _currentDistanceMeters;
                    save.allTimeBestDistanceMeters = _currentDistanceMeters;
                    isNewBest = true;
                    economyEvents?.RaiseBestDistanceChanged(save.allTimeBestDistanceMeters);
                }
                newBest = Mathf.Max(save.allTimeBestDistanceMeters, save.bestDistanceMeters);

                VehicleDefinition unlockedCar = upgradeManager.CheckNewlyUnlockedVehicle(newBest);
                if (unlockedCar != null)
                {
                    unlockedCarId = unlockedCar.id;
                    unlockedCarName = unlockedCar.displayName;
                }

                // Welcome Bonus: tops the first runs up so the cheapest Skill Tree node is always affordable.
                if (economyConfig != null)
                {
                    welcomeBonusCoins = economyConfig.GetWelcomeBonusCoins(save.totalRunsCompleted, totalCoins);
                    if (welcomeBonusCoins > 0)
                    {
                        _milestoneCoins += welcomeBonusCoins;
                        bonusCoins += welcomeBonusCoins;
                        totalCoins += welcomeBonusCoins;
                        economyEvents?.RaiseToastRequested(Localization.Format("WELCOME BONUS! +{0}", welcomeBonusCoins));
                    }
                }

                save.totalRunsCompleted++;
                int hintCount = chargeConfig != null ? chargeConfig.HintRunCount : 3;
                if (save.totalRunsCompleted >= hintCount)
                {
                    save.tutorialDone = true;
                }

                upgradeManager.AddCoins(totalCoins, saveImmediately: false);
                upgradeManager.SaveNow();
            }

            _pendingZones.Clear();
            _pendingMilestones.Clear();

            string suggestedId = upgradeManager != null ? upgradeManager.GetCheapestUpgradeId() : null;
            FindNextGoal(newBest, out int nextGoalMeters, out int nextGoalRemaining, out int nextGoalReward, out string nextGoalCarName);
            _luckyRunRolled = false;

            return new RunResult
            {
                DistanceMeters = _currentDistanceMeters,
                PreviousBestMeters = previousBest,
                BestDistanceMeters = newBest,
                IsNewBest = isNewBest,
                LaunchTier = _lastLaunchTier,
                LaunchCoinMultiplier = launchCoinMult,
                DistanceCoins = distanceCoins,
                PickupCoins = pickupCoins,
                StuntCoins = stuntCoins,
                MilestoneCoins = _milestoneCoins,
                BonusCoins = bonusCoins,
                TotalCoins = totalCoins,
                DoubleAdEligibleCoins = eligibleForDouble,
                SuggestedUpgradeId = suggestedId,
                NewlyUnlockedCarId = unlockedCarId,
                NewlyUnlockedCarName = unlockedCarName,
                WelcomeBonusCoins = welcomeBonusCoins,
                NextGoalMeters = nextGoalMeters,
                NextGoalRemainingMeters = nextGoalRemaining,
                NextGoalRewardCoins = nextGoalReward,
                NextGoalCarName = nextGoalCarName
            };
        }

        private void HandleDoubleCoinsAdRequested()
        {
            if (_doubleAdClaimedThisResult || _lastDoubleEligibleCoins <= 0) return;

            if (_adService == null || !_adService.IsAdReady)
            {
                economyEvents?.RaiseToastRequested(Localization.Get("No ad available"));
                return;
            }

            int bonus = _lastDoubleEligibleCoins;
            _adService.ShowRewardedAd(
                onCompleted: () =>
                {
                    if (this == null || !isActiveAndEnabled || _doubleAdClaimedThisResult) return;
                    _doubleAdClaimedThisResult = true;
                    upgradeManager?.AddCoins(bonus, saveImmediately: true);
                    economyEvents?.RaiseDoubleCoinsGranted(bonus);
                    economyEvents?.RaiseToastRequested(Localization.Format("2x COINS! +{0}", bonus));
                },
                onFailed: () =>
                {
                    if (this == null || !isActiveAndEnabled) return;
                    economyEvents?.RaiseToastRequested(Localization.Get("No ad available"));
                });
        }
    }
}
