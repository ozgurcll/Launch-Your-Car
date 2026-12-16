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

    [Serializable]
    public struct ResultsDoubleCoinAdSettings
    {
        public bool enabled;
        [Min(1)] public int minEligibleCoins;
        public bool appliesToMilestones;
    }

    [CreateAssetMenu(fileName = "EconomyConfig", menuName = "LaunchYourCar/Config/Economy Config")]
    public class EconomyConfigSO : ScriptableObject
    {
        [Header("Distance Reward (GDD v1.0 §7.1)")]
        [SerializeField, Min(0.01f)] private float coinsPerMeter = 0.2f;

        [Header("Nitro Refill (GDD v1.0 §5.2)")]
        [SerializeField, Min(1)] private int nitroRefillBaseCost = 14;
        [SerializeField, Min(1f)] private float nitroRefillGrowth = 1.5f;
        [SerializeField, Min(0f)] private float nitroRefillGracePeriodSeconds = 0.6f;

        [Header("Rewarded Ad Extra Fuel (GDD v1.0 §7.4)")]
        [SerializeField] private AdReviveSettings adRevive = new AdReviveSettings
        {
            extraFuelSeconds = 5.0f,
            decayPerUse = 0.7f,
            maxPerRun = 2,
            showWhenFuelBelowPct = 25f,
            minSpeedToShow = 5f
        };

        [Header("Results 2x Coin Rewarded Ad (GDD v1.0 §7.4)")]
        [SerializeField] private ResultsDoubleCoinAdSettings resultsDoubleCoinAd = new ResultsDoubleCoinAdSettings
        {
            enabled = true,
            minEligibleCoins = 100,
            appliesToMilestones = false
        };

        [Header("Milestones — 9 Tiers (GDD v1.0 §7.2)")]
        [SerializeField] private MilestoneDefinition[] milestones =
        {
            new MilestoneDefinition { distanceMeters = 250,   coinReward = 50 },
            new MilestoneDefinition { distanceMeters = 500,   coinReward = 100 },
            new MilestoneDefinition { distanceMeters = 1000,  coinReward = 250 },
            new MilestoneDefinition { distanceMeters = 1600,  coinReward = 450 },
            new MilestoneDefinition { distanceMeters = 2500,  coinReward = 800 },
            new MilestoneDefinition { distanceMeters = 3500,  coinReward = 1400 },
            new MilestoneDefinition { distanceMeters = 5000,  coinReward = 2500 },
            new MilestoneDefinition { distanceMeters = 7500,  coinReward = 4500 },
            new MilestoneDefinition { distanceMeters = 10000, coinReward = 8000 }
        };

        public float CoinsPerMeter => coinsPerMeter;
        public int NitroRefillBaseCost => nitroRefillBaseCost;
        public float NitroRefillGrowth => nitroRefillGrowth;
        public float NitroRefillGracePeriodSeconds => nitroRefillGracePeriodSeconds;
        public AdReviveSettings AdRevive => adRevive;
        public ResultsDoubleCoinAdSettings ResultsDoubleCoinAd => resultsDoubleCoinAd;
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
