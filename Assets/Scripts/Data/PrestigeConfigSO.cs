using System;
using UnityEngine;

namespace LaunchYourCar.Data
{
    [Serializable]
    public class PrestigeTierDefinition
    {
        [Min(0)] public int level;
        [Min(100)] public int reqDistance;
        public string unlockedBiomeLabel;
        public string[] unlockCarIds;
    }

    [CreateAssetMenu(fileName = "PrestigeConfig", menuName = "LaunchYourCar/Config/Prestige Config")]
    public class PrestigeConfigSO : ScriptableObject
    {
        [Header("Coin Multiplier & PP Formula (GDD §6)")]
        [SerializeField] private float coinMultLinear = 0.50f;
        [SerializeField] private float coinMultPower = 0.15f;
        [SerializeField] private float coinMultExponent = 1.50f;
        [SerializeField] private int basePPStart = 3;
        [SerializeField] private int basePPPerLevel = 2;
        [SerializeField] private float overDistancePPBonusFactor = 0.50f;
        [SerializeField, Min(0.2f)] private float confirmHoldSeconds = 1.0f;

        [Header("Infinite Scaling (P7+)")]
        [SerializeField] private float infiniteReqBase = 900f;
        [SerializeField] private float infiniteReqGrowth = 1.42f;

        [Header("Prestige Tiers (P0 -> P6)")]
        [SerializeField] private PrestigeTierDefinition[] tiers =
        {
            new PrestigeTierDefinition { level = 0, reqDistance = 850,   unlockedBiomeLabel = "Red Canyon (1,200m)",     unlockCarIds = new[] { "car_03_school_bus", "car_04_ice_cream_van" } },
            new PrestigeTierDefinition { level = 1, reqDistance = 1700,  unlockedBiomeLabel = "Alpine Peaks (2,400m)",   unlockCarIds = new[] { "car_05_rally_hatch" } },
            new PrestigeTierDefinition { level = 2, reqDistance = 2800,  unlockedBiomeLabel = "Deep Alpine / Overdrive", unlockCarIds = new[] { "car_06_fire_truck", "car_08_military_jeep" } },
            new PrestigeTierDefinition { level = 3, reqDistance = 4500,  unlockedBiomeLabel = "Overdrive Loop +1",       unlockCarIds = new[] { "car_09_monster_van" } },
            new PrestigeTierDefinition { level = 4, reqDistance = 6800,  unlockedBiomeLabel = "Overdrive Loop +2",       unlockCarIds = new[] { "car_07_cyber_wedge" } },
            new PrestigeTierDefinition { level = 5, reqDistance = 9500,  unlockedBiomeLabel = "Overdrive Loop +3",       unlockCarIds = new[] { "car_10_jet_racer" } },
            new PrestigeTierDefinition { level = 6, reqDistance = 13000, unlockedBiomeLabel = "Endless Overdrive",       unlockCarIds = Array.Empty<string>() }
        };

        public float ConfirmHoldSeconds => confirmHoldSeconds;

        public int GetRequiredDistance(int currentPrestigeLevel)
        {
            int p = Mathf.Max(0, currentPrestigeLevel);
            if (tiers != null && p < tiers.Length && tiers[p] != null)
            {
                return tiers[p].reqDistance;
            }
            return Mathf.RoundToInt(infiniteReqBase * Mathf.Pow(infiniteReqGrowth, p));
        }

        public PrestigeTierDefinition GetTierDefinition(int currentPrestigeLevel)
        {
            int p = Mathf.Max(0, currentPrestigeLevel);
            if (tiers != null && p < tiers.Length) return tiers[p];
            return null;
        }

        public float GetCoinMultiplier(int prestigeLevel)
        {
            int p = Mathf.Max(0, prestigeLevel);
            if (p == 0) return 1f;
            return 1f + coinMultLinear * p + coinMultPower * Mathf.Pow(p, coinMultExponent);
        }

        public int GetBasePP(int currentPrestigeLevel)
        {
            int p = Mathf.Max(0, currentPrestigeLevel);
            return basePPStart + basePPPerLevel * p;
        }

        public int CalculateEarnedPP(int currentPrestigeLevel, int cycleBestDistance, int extraPPPerkLevel)
        {
            int req = Mathf.Max(1, GetRequiredDistance(currentPrestigeLevel));
            if (cycleBestDistance < req) return 0;

            float overRatio = Mathf.Max(0f, (cycleBestDistance - req) / (float)req);
            float basePP = GetBasePP(currentPrestigeLevel);
            float extraMult = 1f + 0.20f * Mathf.Max(0, extraPPPerkLevel);
            return Mathf.FloorToInt(basePP * (1f + overDistancePPBonusFactor * overRatio) * extraMult);
        }
    }
}
