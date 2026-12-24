using System;
using UnityEngine;
using LaunchYourCar.Core;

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

    [Serializable]
    public struct LuckyRunSettings
    {
        public bool enabled;
        [Range(0f, 1f)] public float chance;
        [Min(0)] public int minRunsCompleted;
    }

    [Serializable]
    public struct LuckyRunBonusDefinition
    {
        public LuckyRunBonusType type;
        [Min(1f)] public float multiplier;
        public string toastText;
    }

    [Serializable]
    public struct WelcomeBonusSettings
    {
        public bool enabled;
        [Min(0)] public int runCount;
        [Min(0)] public int guaranteedCoinsPerRun;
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

        [Header("Lucky Run Bonus (random per-run coin boost)")]
        [SerializeField] private LuckyRunSettings luckyRun = new LuckyRunSettings
        {
            enabled = true,
            chance = 0.35f,
            minRunsCompleted = 2
        };

        [SerializeField] private LuckyRunBonusDefinition[] luckyRunBonuses =
        {
            new LuckyRunBonusDefinition { type = LuckyRunBonusType.PickupCoins,   multiplier = 2.0f, toastText = "LUCKY RUN! 2x PICKUP COINS" },
            new LuckyRunBonusDefinition { type = LuckyRunBonusType.DistanceCoins, multiplier = 1.5f, toastText = "LUCKY RUN! 1.5x DISTANCE COINS" },
            new LuckyRunBonusDefinition { type = LuckyRunBonusType.StuntCoins,    multiplier = 2.0f, toastText = "LUCKY RUN! 2x STUNT COINS" }
        };

        [Header("Welcome Bonus (first runs always afford the cheapest Skill Tree node)")]
        [SerializeField] private WelcomeBonusSettings welcomeBonus = new WelcomeBonusSettings
        {
            enabled = true,
            runCount = 2,
            guaranteedCoinsPerRun = 60
        };

        public float CoinsPerMeter => coinsPerMeter;
        public int NitroRefillBaseCost => nitroRefillBaseCost;
        public float NitroRefillGrowth => nitroRefillGrowth;
        public float NitroRefillGracePeriodSeconds => nitroRefillGracePeriodSeconds;
        public AdReviveSettings AdRevive => adRevive;
        public ResultsDoubleCoinAdSettings ResultsDoubleCoinAd => resultsDoubleCoinAd;
        public MilestoneDefinition[] Milestones => milestones;
        public LuckyRunSettings LuckyRun => luckyRun;
        public LuckyRunBonusDefinition[] LuckyRunBonuses => luckyRunBonuses;
        public WelcomeBonusSettings WelcomeBonus => welcomeBonus;

        public int GetNitroRefillCost(int usesThisRun)
        {
            return Mathf.RoundToInt(nitroRefillBaseCost * Mathf.Pow(nitroRefillGrowth, usesThisRun));
        }

        public float GetAdReviveFuelSeconds(int usesThisRun)
        {
            return adRevive.extraFuelSeconds * Mathf.Pow(adRevive.decayPerUse, usesThisRun);
        }

        // Rolls are passed in (0..1) so the result stays deterministic in EditMode tests.
        public bool TryRollLuckyRunBonus(int runsCompleted, float chanceRoll01, float pickRoll01, out LuckyRunBonusDefinition bonus)
        {
            bonus = default;
            if (!luckyRun.enabled || luckyRunBonuses == null || luckyRunBonuses.Length == 0) return false;
            if (runsCompleted < luckyRun.minRunsCompleted) return false;
            if (Mathf.Clamp01(chanceRoll01) >= luckyRun.chance) return false;

            int index = Mathf.Min(luckyRunBonuses.Length - 1, Mathf.FloorToInt(Mathf.Clamp01(pickRoll01) * luckyRunBonuses.Length));
            bonus = luckyRunBonuses[index];
            return true;
        }

        public int GetWelcomeBonusCoins(int runsCompleted, int earnedCoins)
        {
            if (!welcomeBonus.enabled || runsCompleted >= welcomeBonus.runCount) return 0;
            return Mathf.Max(0, welcomeBonus.guaranteedCoinsPerRun - earnedCoins);
        }
    }
}
