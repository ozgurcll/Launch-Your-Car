using System;
using UnityEngine;
using LaunchYourCar.Core;

namespace LaunchYourCar.Data
{
    [Serializable]
    public class UpgradeDefinition
    {
        public string id;
        public string displayName;
        public string effectLabelFormat = "+{0}";
        public UpgradeCategory category;
        public UpgradeStatType statType;
        public Sprite icon;

        [Header("Scaling (GDD v1.0 §5)")]
        [Min(0f)] public float perLevelValue;
        [Min(0f)] public float secondaryPerLevelValue;
        [Min(0f)] public float baseValue;
        [Min(1)] public int baseCost = 40;
        [Min(1f)] public float costGrowth = 1.22f;
        [Min(1)] public int maxLevel = 25;

        [Header("Nitro & Visual Tiers")]
        [Min(1)] public int levelsPerExtraCharge = 3;
        public int[] visualTierThresholds;

        public int GetCostForLevel(int currentLevel)
        {
            if (currentLevel >= maxLevel) return -1;
            return Mathf.RoundToInt(baseCost * Mathf.Pow(costGrowth, currentLevel));
        }

        public int GetVisualTier(int level)
        {
            if (level <= 0 || visualTierThresholds == null || visualTierThresholds.Length == 0) return 0;
            int tier = 0;
            for (int i = 0; i < visualTierThresholds.Length; i++)
            {
                if (level >= visualTierThresholds[i]) tier = i + 1;
            }
            return tier;
        }
    }

    [CreateAssetMenu(fileName = "UpgradeCatalog", menuName = "LaunchYourCar/Config/Upgrade Catalog")]
    public class UpgradeCatalogSO : ScriptableObject
    {
        [SerializeField] private UpgradeDefinition[] upgrades =
        {
            new UpgradeDefinition
            {
                id = "fuel",
                displayName = "Fuel Tank",
                effectLabelFormat = "+{0:0.00}s",
                category = UpgradeCategory.Passive,
                statType = UpgradeStatType.FuelSeconds,
                perLevelValue = 0.65f,
                baseCost = 40,
                costGrowth = 1.22f,
                maxLevel = 25
            },
            new UpgradeDefinition
            {
                id = "speed",
                displayName = "Top Speed",
                effectLabelFormat = "+{0:0}%",
                category = UpgradeCategory.Passive,
                statType = UpgradeStatType.MaxSpeed,
                perLevelValue = 0.07f,
                baseCost = 50,
                costGrowth = 1.22f,
                maxLevel = 25
            },
            new UpgradeDefinition
            {
                id = "income",
                displayName = "Coin Income",
                effectLabelFormat = "+{0:0}%",
                category = UpgradeCategory.Passive,
                statType = UpgradeStatType.CoinMultiplier,
                perLevelValue = 0.10f,
                baseCost = 60,
                costGrowth = 1.22f,
                maxLevel = 25
            },
            new UpgradeDefinition
            {
                id = "launch",
                displayName = "Launch Zone",
                effectLabelFormat = "+{0:0}%",
                category = UpgradeCategory.Passive,
                statType = UpgradeStatType.LaunchGreenWidth,
                perLevelValue = 0.01f,
                baseCost = 70,
                costGrowth = 1.22f,
                maxLevel = 15
            },
            new UpgradeDefinition
            {
                id = "wings",
                displayName = "Glider Wings",
                effectLabelFormat = "-{0:0}% Glide",
                category = UpgradeCategory.Equipment,
                statType = UpgradeStatType.AirGravityReduction,
                perLevelValue = 0.04f,
                baseCost = 150,
                costGrowth = 1.24f,
                maxLevel = 12,
                visualTierThresholds = new[] { 1, 6, 10 }
            },
            new UpgradeDefinition
            {
                id = "big_tires",
                displayName = "Big Tires",
                effectLabelFormat = "+{0:0}% Bounce",
                category = UpgradeCategory.Equipment,
                statType = UpgradeStatType.BounceAndLanding,
                perLevelValue = 0.05f,
                secondaryPerLevelValue = 0.04f,
                baseCost = 120,
                costGrowth = 1.24f,
                maxLevel = 12,
                visualTierThresholds = new[] { 1, 6, 10 }
            },
            new UpgradeDefinition
            {
                id = "nitro",
                displayName = "Nitro Boost",
                effectLabelFormat = "+{0:0.00}s",
                category = UpgradeCategory.Equipment,
                statType = UpgradeStatType.Nitro,
                baseValue = 1.5f,
                perLevelValue = 0.15f,
                levelsPerExtraCharge = 3,
                baseCost = 200,
                costGrowth = 1.25f,
                maxLevel = 12,
                visualTierThresholds = new[] { 1, 5, 10 }
            }
        };

        public int Count => upgrades != null ? upgrades.Length : 0;

        public UpgradeDefinition GetAt(int index) => upgrades[index];

        public UpgradeDefinition FindById(string id)
        {
            if (upgrades == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < upgrades.Length; i++)
            {
                if (upgrades[i].id == id) return upgrades[i];
            }
            return null;
        }
    }
}
