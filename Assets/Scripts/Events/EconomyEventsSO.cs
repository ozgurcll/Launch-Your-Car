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
        public event Action<string> ToastRequested;

        public void RaiseCoinsChanged(int totalCoins) => CoinsChanged?.Invoke(totalCoins);
        public void RaiseBestDistanceChanged(int bestMeters) => BestDistanceChanged?.Invoke(bestMeters);
        public void RaiseUpgradePurchased(string upgradeId, int newLevel) => UpgradePurchased?.Invoke(upgradeId, newLevel);
        public void RaiseStatsRecalculated(PlayerStats stats) => StatsRecalculated?.Invoke(stats);
        public void RaiseToastRequested(string message) => ToastRequested?.Invoke(message);
    }
}
