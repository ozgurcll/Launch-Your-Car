using System.Collections.Generic;
using UnityEngine;
using LaunchYourCar.Core;
using LaunchYourCar.Data;
using LaunchYourCar.Events;
using LaunchYourCar.Gameplay;
using LaunchYourCar.Save;

namespace LaunchYourCar.Economy
{
    public class MissionManager : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private MissionCatalogSO missionCatalog;
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private StuntComboTracker stuntTracker;

        [Header("Events")]
        [SerializeField] private RunEventsSO runEvents;
        [SerializeField] private EconomyEventsSO economyEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        private int _rampsThisRun;
        private int _nearMissesThisRun;
        private int _lastCommittedAirSeconds;

        private void OnEnable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged += HandlePhaseChanged;
                runEvents.LaunchExecuted += HandleLaunchExecuted;
                runEvents.RampLaunched += HandleRampLaunched;
                runEvents.CoinPickedUp += HandleCoinPickedUp;
                runEvents.FuelPickedUp += HandleFuelPickedUp;
                runEvents.StuntPopRequested += HandleStuntPop;
                runEvents.RunEnded += HandleRunEnded;
            }

            if (uiRequests != null)
            {
                uiRequests.MissionClaimRequested += HandleClaimRequested;
            }
        }

        private void OnDisable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged -= HandlePhaseChanged;
                runEvents.LaunchExecuted -= HandleLaunchExecuted;
                runEvents.RampLaunched -= HandleRampLaunched;
                runEvents.CoinPickedUp -= HandleCoinPickedUp;
                runEvents.FuelPickedUp -= HandleFuelPickedUp;
                runEvents.StuntPopRequested -= HandleStuntPop;
                runEvents.RunEnded -= HandleRunEnded;
            }

            if (uiRequests != null)
            {
                uiRequests.MissionClaimRequested -= HandleClaimRequested;
            }
        }

        private void Start()
        {
            EnsureActiveMissions();
        }

        public IReadOnlyList<MissionProgressEntry> ActiveMissions
        {
            get
            {
                EnsureActiveMissions();
                return upgradeManager != null && upgradeManager.SaveData != null
                    ? upgradeManager.SaveData.activeMissions
                    : null;
            }
        }

        public bool HasAnyClaimableMission()
        {
            IReadOnlyList<MissionProgressEntry> list = ActiveMissions;
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].IsCompleted && !list[i].claimed) return true;
            }
            return false;
        }

        public bool TryClaimMission(int slotIndex)
        {
            if (upgradeManager == null || upgradeManager.SaveData == null) return false;
            List<MissionProgressEntry> list = upgradeManager.SaveData.activeMissions;
            if (slotIndex < 0 || slotIndex >= list.Count) return false;

            MissionProgressEntry entry = list[slotIndex];
            if (entry == null || !entry.IsCompleted || entry.claimed) return false;

            int reward = entry.rewardCoins;
            upgradeManager.SaveData.completedMissionCount++;
            list[slotIndex] = CreateNextMission(list, upgradeManager.SaveData.completedMissionCount);

            upgradeManager.AddCoins(reward, saveImmediately: false);
            upgradeManager.SaveNow();

            economyEvents?.RaiseToastRequested(Localization.Format("Mission Complete! +{0}", reward));
            economyEvents?.RaiseMissionsChanged();
            return true;
        }

        private void EnsureActiveMissions()
        {
            if (missionCatalog == null || upgradeManager == null || upgradeManager.SaveData == null) return;
            List<MissionProgressEntry> list = upgradeManager.SaveData.activeMissions;
            int targetSlots = missionCatalog.ActiveSlots;

            bool changed = false;
            while (list.Count < targetSlots)
            {
                list.Add(CreateNextMission(list, upgradeManager.SaveData.completedMissionCount));
                changed = true;
            }

            if (changed)
            {
                upgradeManager.SaveNow();
                economyEvents?.RaiseMissionsChanged();
            }
        }

        private MissionProgressEntry CreateNextMission(List<MissionProgressEntry> existing, int completedCount)
        {
            int count = missionCatalog.TemplateCount;
            if (count == 0) return new MissionProgressEntry { missionId = "empty", description = "Play a run", target = 1, rewardCoins = 50 };

            // Pick a template type not currently active if possible.
            MissionTemplate chosen = missionCatalog.GetTemplate(Random.Range(0, count));
            for (int attempt = 0; attempt < count; attempt++)
            {
                MissionTemplate candidate = missionCatalog.GetTemplate((completedCount + attempt + Random.Range(0, count)) % count);
                bool duplicate = false;
                for (int i = 0; i < existing.Count; i++)
                {
                    if (existing[i] != null && existing[i].type == candidate.type)
                    {
                        duplicate = true;
                        break;
                    }
                }
                if (!duplicate)
                {
                    chosen = candidate;
                    break;
                }
            }

            int tierIdx = Mathf.Clamp(completedCount / 3, 0, Mathf.Max(0, chosen.tierTargets.Length - 1));
            int target = chosen.tierTargets != null && chosen.tierTargets.Length > 0 ? chosen.tierTargets[tierIdx] : 3;
            int reward = missionCatalog.ComputeReward(chosen.baseRewardCoins, completedCount);

            int initialProgress = 0;
            if (chosen.type == MissionType.DriveUniqueCars && upgradeManager != null && upgradeManager.SaveData != null)
            {
                initialProgress = Mathf.Min(target, upgradeManager.SaveData.drivenCarIds.Count);
            }

            return new MissionProgressEntry
            {
                missionId = $"{chosen.templateId}_{completedCount}_{Random.Range(100, 999)}",
                type = chosen.type,
                description = string.Format(chosen.descriptionFormat, target),
                target = target,
                progress = initialProgress,
                rewardCoins = reward,
                claimed = false
            };
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.Charging)
            {
                _rampsThisRun = 0;
                _nearMissesThisRun = 0;
                _lastCommittedAirSeconds = 0;
            }
        }

        private void HandleLaunchExecuted(LaunchOutcome outcome)
        {
            if (outcome.Tier == LaunchTier.Perfect)
            {
                AddProgress(MissionType.PerfectLaunchCount, 1);
            }

            if (upgradeManager != null && upgradeManager.SaveData != null)
            {
                SetMaxProgress(MissionType.DriveUniqueCars, upgradeManager.SaveData.drivenCarIds.Count);
            }
        }

        private void HandleRampLaunched(float _, float __)
        {
            _rampsThisRun++;
            SetMaxProgress(MissionType.UseRampsSingleRun, _rampsThisRun);
        }

        private void HandleCoinPickedUp(int amount) => AddProgress(MissionType.CollectCoinsTotal, amount);

        private void HandleFuelPickedUp(float _) => AddProgress(MissionType.CollectFuelTotal, 1);

        private void HandleStuntPop(string label, int _)
        {
            if (label == "CLOSE!")
            {
                _nearMissesThisRun++;
                SetMaxProgress(MissionType.NearMissSingleRun, _nearMissesThisRun);
            }
        }

        private void HandleRunEnded(RunResult _)
        {
            if (stuntTracker != null)
            {
                int airWhole = Mathf.FloorToInt(stuntTracker.TotalAirSecondsThisRun);
                int delta = airWhole - _lastCommittedAirSeconds;
                if (delta > 0)
                {
                    _lastCommittedAirSeconds = airWhole;
                    AddProgress(MissionType.AirTimeTotal, delta);
                }
            }

            upgradeManager?.SaveNow();
            economyEvents?.RaiseMissionsChanged();
        }

        private void HandleClaimRequested(int slotIndex) => TryClaimMission(slotIndex);

        private void AddProgress(MissionType type, int delta)
        {
            if (delta <= 0 || upgradeManager == null || upgradeManager.SaveData == null) return;
            List<MissionProgressEntry> list = upgradeManager.SaveData.activeMissions;
            bool changed = false;

            for (int i = 0; i < list.Count; i++)
            {
                MissionProgressEntry m = list[i];
                if (m == null || m.type != type || m.IsCompleted) continue;
                m.progress = Mathf.Min(m.target, m.progress + delta);
                changed = true;
            }

            if (changed) economyEvents?.RaiseMissionsChanged();
        }

        private void SetMaxProgress(MissionType type, int value)
        {
            if (upgradeManager == null || upgradeManager.SaveData == null) return;
            List<MissionProgressEntry> list = upgradeManager.SaveData.activeMissions;
            bool changed = false;

            for (int i = 0; i < list.Count; i++)
            {
                MissionProgressEntry m = list[i];
                if (m == null || m.type != type || m.IsCompleted) continue;
                if (value > m.progress)
                {
                    m.progress = Mathf.Min(m.target, value);
                    changed = true;
                }
            }

            if (changed) economyEvents?.RaiseMissionsChanged();
        }
    }
}
