using System;
using UnityEngine;
using LaunchYourCar.Core;

namespace LaunchYourCar.Data
{
    [Serializable]
    public class ZoneDefinition
    {
        public string id;
        public string displayName;
        [Min(0)] public int startMeters;
        [Min(100)] public int endMeters = 1200;
        [Min(0.1f)] public float frictionMultiplier = 1f;
        [Min(0)] public int firstEnterReward;

        [Header("Chunk Difficulty Weights")]
        [Min(0)] public int easyWeight = 65;
        [Min(0)] public int midWeight = 35;
        [Min(0)] public int hardWeight = 0;

        [Header("Visual Prefab")]
        public GameObject roadChunkPrefab;

        public int GetWeight(ChunkDifficulty difficulty)
        {
            return difficulty switch
            {
                ChunkDifficulty.Easy => easyWeight,
                ChunkDifficulty.Mid => midWeight,
                ChunkDifficulty.Hard => hardWeight,
                _ => 0
            };
        }
    }

    [Serializable]
    public struct OverdriveSettings
    {
        [Min(500)] public int loopLengthMeters;
        [Min(0f)] public float coinBonusPerLoop;
        [Min(0f)] public float obstacleDensityPerLoop;
        [Range(0f, 1f)] public float maxObstacleDensityBonus;
    }

    [CreateAssetMenu(fileName = "ZoneCatalog", menuName = "LaunchYourCar/Config/Zone Catalog")]
    public class ZoneCatalogSO : ScriptableObject
    {
        [SerializeField] private ZoneDefinition[] zones =
        {
            new ZoneDefinition
            {
                id = "meadow",
                displayName = "Sunny Valley",
                startMeters = 0,
                endMeters = 1200,
                frictionMultiplier = 1.00f,
                firstEnterReward = 0,
                easyWeight = 65,
                midWeight = 35,
                hardWeight = 0
            },
            new ZoneDefinition
            {
                id = "desert",
                displayName = "Red Canyon",
                startMeters = 1200,
                endMeters = 2400,
                frictionMultiplier = 1.15f,
                firstEnterReward = 0,
                easyWeight = 25,
                midWeight = 55,
                hardWeight = 20
            },
            new ZoneDefinition
            {
                id = "snow",
                displayName = "Alpine Peaks",
                startMeters = 2400,
                endMeters = 4200,
                frictionMultiplier = 0.55f,
                firstEnterReward = 0,
                easyWeight = 10,
                midWeight = 45,
                hardWeight = 45
            }
        };

        [Header("Overdrive Loop (starts after last live biome — GDD §6.1)")]
        [SerializeField] private OverdriveSettings overdrive = new OverdriveSettings
        {
            loopLengthMeters = 2500,
            coinBonusPerLoop = 0.20f,
            obstacleDensityPerLoop = 0.15f,
            maxObstacleDensityBonus = 0.45f
        };

        public int Count => zones != null ? zones.Length : 0;
        public OverdriveSettings Overdrive => overdrive;

        public int LastBiomeEndMeters
        {
            get
            {
                if (zones == null || zones.Length == 0) return 4200;
                return Mathf.Max(1000, zones[zones.Length - 1].endMeters);
            }
        }

        public ZoneDefinition GetAt(int index) => zones[index];

        public int GetOverdriveLoopIndex(float distanceMeters)
        {
            int endM = LastBiomeEndMeters;
            if (distanceMeters < endM) return 0;
            int loopLen = Mathf.Max(500, overdrive.loopLengthMeters);
            return 1 + Mathf.FloorToInt((distanceMeters - endM) / loopLen);
        }

        public float GetOverdriveCoinMultiplier(float distanceMeters)
        {
            int loop = GetOverdriveLoopIndex(distanceMeters);
            return 1f + loop * overdrive.coinBonusPerLoop;
        }

        public float GetOverdriveDensityBonus(float distanceMeters)
        {
            int loop = GetOverdriveLoopIndex(distanceMeters);
            return Mathf.Min(overdrive.maxObstacleDensityBonus, loop * overdrive.obstacleDensityPerLoop);
        }

        public ZoneDefinition GetZoneForDistance(float distanceMeters)
        {
            if (zones == null || zones.Length == 0) return null;

            int endM = LastBiomeEndMeters;
            if (distanceMeters >= endM)
            {
                // Cycle through live biomes in Overdrive loop so visuals stay varied forever.
                int loopLen = Mathf.Max(500, overdrive.loopLengthMeters);
                float segLen = loopLen / (float)zones.Length;
                int segIdx = Mathf.FloorToInt(((distanceMeters - endM) % loopLen) / Mathf.Max(100f, segLen));
                return zones[Mathf.Clamp(segIdx, 0, zones.Length - 1)];
            }

            ZoneDefinition current = zones[0];
            for (int i = 0; i < zones.Length; i++)
            {
                if (distanceMeters >= zones[i].startMeters)
                {
                    current = zones[i];
                }
            }
            return current;
        }
    }
}
