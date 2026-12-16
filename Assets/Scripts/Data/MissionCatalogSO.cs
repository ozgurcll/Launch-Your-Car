using System;
using UnityEngine;
using LaunchYourCar.Core;

namespace LaunchYourCar.Data
{
    [Serializable]
    public class MissionTemplate
    {
        public string templateId;
        public MissionType type;
        public string descriptionFormat = "Complete {0}";
        public int[] tierTargets = { 3, 5, 8 };
        [Min(10)] public int baseRewardCoins = 80;
    }

    [CreateAssetMenu(fileName = "MissionCatalog", menuName = "LaunchYourCar/Config/Mission Catalog")]
    public class MissionCatalogSO : ScriptableObject
    {
        [SerializeField, Min(1)] private int activeSlots = 3;
        [SerializeField, Min(0f)] private float rewardScalePerTier = 0.15f;

        [SerializeField] private MissionTemplate[] templates =
        {
            new MissionTemplate { templateId = "ramps",   type = MissionType.UseRampsSingleRun,  descriptionFormat = "Use {0} ramps in 1 run",      tierTargets = new[] { 2, 4, 6 },   baseRewardCoins = 80 },
            new MissionTemplate { templateId = "coins",   type = MissionType.CollectCoinsTotal,  descriptionFormat = "Collect {0} coins",           tierTargets = new[] { 40, 120, 300 }, baseRewardCoins = 90 },
            new MissionTemplate { templateId = "perfect", type = MissionType.PerfectLaunchCount, descriptionFormat = "Hit {0} Perfect launches",    tierTargets = new[] { 1, 2, 3 },   baseRewardCoins = 100 },
            new MissionTemplate { templateId = "nearmiss",type = MissionType.NearMissSingleRun,  descriptionFormat = "{0} Near Misses in 1 run",    tierTargets = new[] { 3, 6, 10 },  baseRewardCoins = 95 },
            new MissionTemplate { templateId = "airtime", type = MissionType.AirTimeTotal,       descriptionFormat = "Stay airborne {0}s total",    tierTargets = new[] { 6, 15, 30 }, baseRewardCoins = 85 },
            new MissionTemplate { templateId = "fuel",    type = MissionType.CollectFuelTotal,   descriptionFormat = "Pick up {0} fuel cans",       tierTargets = new[] { 2, 5, 10 },  baseRewardCoins = 90 },
            new MissionTemplate { templateId = "cars",    type = MissionType.DriveUniqueCars,    descriptionFormat = "Drive {0} different cars",    tierTargets = new[] { 2, 3, 5 },   baseRewardCoins = 120 }
        };

        public int ActiveSlots => activeSlots;
        public int TemplateCount => templates != null ? templates.Length : 0;

        public MissionTemplate GetTemplate(int index) => templates[index];

        public int ComputeReward(int baseReward, int completedTierCount)
        {
            return Mathf.RoundToInt(baseReward * (1f + rewardScalePerTier * Mathf.Max(0, completedTierCount)));
        }
    }
}
