using System;
using UnityEngine;
using LaunchYourCar.Core;

namespace LaunchYourCar.Events
{
    [CreateAssetMenu(fileName = "EconomyEvents", menuName = "LaunchYourCar/Events/Economy Events")]
    public class EconomyEventsSO : ScriptableObject
    {
        public event Action<int> CoinsChanged;
        public event Action<int> BestDistanceChanged;
        public event Action<string, int> UpgradePurchased;
        public event Action<PlayerStats> StatsRecalculated;
        public event Action<string> VehicleEquipped;
        public event Action<string> VehiclePurchased;
        public event Action<string, int> VehicleTuned;
        public event Action MissionsChanged;
        public event Action<int> DoubleCoinsGranted;
        public event Action<string, int> SkillNodePurchased;
        public event Action<string, int> PermanentPerkPurchased;
        public event Action<int, int> PrestigeCompleted;
        public event Action<string> ToastRequested;

        public void RaiseCoinsChanged(int totalCoins) => CoinsChanged?.Invoke(totalCoins);
        public void RaiseBestDistanceChanged(int bestMeters) => BestDistanceChanged?.Invoke(bestMeters);
        public void RaiseUpgradePurchased(string upgradeId, int newLevel) => UpgradePurchased?.Invoke(upgradeId, newLevel);
        public void RaiseStatsRecalculated(PlayerStats stats) => StatsRecalculated?.Invoke(stats);
        public void RaiseVehicleEquipped(string carId) => VehicleEquipped?.Invoke(carId);
        public void RaiseVehiclePurchased(string carId) => VehiclePurchased?.Invoke(carId);
        public void RaiseVehicleTuned(string carId, int newTuneLevel) => VehicleTuned?.Invoke(carId, newTuneLevel);
        public void RaiseMissionsChanged() => MissionsChanged?.Invoke();
        public void RaiseDoubleCoinsGranted(int bonusCoins) => DoubleCoinsGranted?.Invoke(bonusCoins);
        public void RaiseSkillNodePurchased(string nodeId, int newLevel) => SkillNodePurchased?.Invoke(nodeId, newLevel);
        public void RaisePermanentPerkPurchased(string perkId, int newLevel) => PermanentPerkPurchased?.Invoke(perkId, newLevel);
        public void RaisePrestigeCompleted(int newPrestigeLevel, int totalPP) => PrestigeCompleted?.Invoke(newPrestigeLevel, totalPP);
        public void RaiseToastRequested(string message) => ToastRequested?.Invoke(message);
    }
}
