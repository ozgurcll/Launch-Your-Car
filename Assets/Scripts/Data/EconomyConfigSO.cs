using System;
using UnityEngine;

namespace LaunchYourCar.Data
{
    [Serializable]
    public struct MilestoneDefinition
    {
        [Min(1)] public int distanceMeters;
        [Min(1)] public int coinReward;
    }

    [Serializable]
    public struct AdReviveSettings
    {
        [Min(0.5f)] public float extraFuelSeconds;
        [Range(0.1f, 1f)] public float decayPerUse;
        [Min(0)] public int maxPerRun;
        [Range(0f, 100f)] public float showWhenFuelBelowPct;
        [Min(0f)] public float minSpeedToShow;
    }

    [CreateAssetMenu(fileName = "EconomyConfig", menuName = "LaunchYourCar/Config/Economy Config")]
    public class EconomyConfigSO : ScriptableObject
    {
        [Header("Distance Reward (GDD §5)")]
        [SerializeField, Min(0.01f)] private float coinsPerMeter = 0.2f;

        [Header("Nitro Refill (GDD §4.2)")]
        [SerializeField, Min(1)] private int nitroRefillBaseCost = 14;
        [SerializeField, Min(1f)] private float nitroRefillGrowth = 1.5f;

        [Header("Rewarded Ad Extra Fuel (GDD §4.4)")]
        [SerializeField] private AdReviveSettings adRevive = new AdReviveSettings
        {
            extraFuelSeconds = 5.0f,
            decayPerUse = 0.7f,
            maxPerRun = 2,
            showWhenFuelBelowPct = 25f,
            minSpeedToShow = 5f
        };

        [Header("Milestones (GDD §5)")]
        [SerializeField] private MilestoneDefinition[] milestones =
        {
            new MilestoneDefinition { distanceMeters = 250, coinReward = 50 },
            new MilestoneDefinition { distanceMeters = 500, coinReward = 100 },
            new MilestoneDefinition { distanceMeters = 1000, coinReward = 250 },
            new MilestoneDefinition { distanceMeters = 2500, coinReward = 600 },
            new MilestoneDefinition { distanceMeters = 5000, coinReward = 1500 }
        };

        public float CoinsPerMeter => coinsPerMeter;
        public int NitroRefillBaseCost => nitroRefillBaseCost;
        public float NitroRefillGrowth => nitroRefillGrowth;
        public AdReviveSettings AdRevive => adRevive;
        public MilestoneDefinition[] Milestones => milestones;

        public int GetNitroRefillCost(int usesThisRun)
        {
            return Mathf.RoundToInt(nitroRefillBaseCost * Mathf.Pow(nitroRefillGrowth, usesThisRun));
        }

        public float GetAdReviveFuelSeconds(int usesThisRun)
        {
            return adRevive.extraFuelSeconds * Mathf.Pow(adRevive.decayPerUse, usesThisRun);
        }
    }
}
