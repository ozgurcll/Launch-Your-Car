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
        [Min(0.1f)] public float frictionMultiplier = 1f;
        [Min(0)] public int firstEnterReward;

        [Header("Chunk Difficulty Weights")]
        [Min(0)] public int easyWeight = 70;
        [Min(0)] public int midWeight = 30;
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

    [CreateAssetMenu(fileName = "ZoneCatalog", menuName = "LaunchYourCar/Config/Zone Catalog")]
    public class ZoneCatalogSO : ScriptableObject
    {
        [SerializeField] private ZoneDefinition[] zones =
        {
            new ZoneDefinition
            {
                id = "meadow",
                displayName = "Sunny Meadow",
                startMeters = 0,
                frictionMultiplier = 1.0f,
                firstEnterReward = 0,
                easyWeight = 70,
                midWeight = 30,
                hardWeight = 0
            },
            new ZoneDefinition
            {
                id = "desert",
                displayName = "Sunny Desert",
                startMeters = 1000,
                frictionMultiplier = 1.2f,
                firstEnterReward = 250,
                easyWeight = 30,
                midWeight = 60,
                hardWeight = 10
            },
            new ZoneDefinition
            {
                id = "snow",
                displayName = "Snowy Peaks",
                startMeters = 2200,
                frictionMultiplier = 0.5f,
                firstEnterReward = 600,
                easyWeight = 10,
                midWeight = 50,
                hardWeight = 40
            }
        };

        public int Count => zones != null ? zones.Length : 0;

        public ZoneDefinition GetAt(int index) => zones[index];

        public ZoneDefinition GetZoneForDistance(float distanceMeters)
        {
            if (zones == null || zones.Length == 0) return null;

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
