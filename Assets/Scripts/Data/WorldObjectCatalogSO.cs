using System;
using UnityEngine;
using LaunchYourCar.Core;

namespace LaunchYourCar.Data
{
    [Serializable]
    public struct BiomePrefabOverride
    {
        public string zoneId;
        public GameObject prefab;
    }

    [Serializable]
    public class WorldObjectDefinition
    {
        public string id;
        public WorldObjectCategory category;
        public GameObject prefab;
        public BiomePrefabOverride[] biomeOverrides;

        [Header("Obstacle")]
        [Range(0f, 100f)] public float speedLossPercent;
        // Oil: steering answers slowly for this long. Walls and oil: the car is shoved sideways at this speed.
        // A coinValue on an obstacle pays out when it is smashed (crate).
        [Min(0f)] public float slipSeconds;
        [Min(0f)] public float sidePushSpeed;

        [Header("Ramp / Launcher")]
        [Range(0f, 60f)] public float launchAngleDegrees;

        [Header("Booster / Launcher")]
        [Min(1f)] public float speedMultiplier = 1f;
        [Min(0f)] public float durationSeconds;
        public bool consumesFuel = true;

        [Header("Pickup")]
        [Min(0f)] public float fuelSeconds;
        [Min(0)] public int coinValue;

        public GameObject GetPrefabForZone(string zoneId)
        {
            if (biomeOverrides != null && !string.IsNullOrEmpty(zoneId))
            {
                for (int i = 0; i < biomeOverrides.Length; i++)
                {
                    if (biomeOverrides[i].zoneId == zoneId && biomeOverrides[i].prefab != null)
                    {
                        return biomeOverrides[i].prefab;
                    }
                }
            }
            return prefab;
        }
    }

    [CreateAssetMenu(fileName = "WorldObjectCatalog", menuName = "LaunchYourCar/Config/World Object Catalog")]
    public class WorldObjectCatalogSO : ScriptableObject
    {
        [SerializeField] private WorldObjectDefinition[] objects =
        {
            new WorldObjectDefinition { id = "cone", category = WorldObjectCategory.Obstacle, speedLossPercent = 10f },
            new WorldObjectDefinition { id = "crate", category = WorldObjectCategory.Obstacle, speedLossPercent = 12f, coinValue = 8 },
            new WorldObjectDefinition { id = "wall_low", category = WorldObjectCategory.Obstacle, speedLossPercent = 40f, sidePushSpeed = 9f },
            new WorldObjectDefinition { id = "ramp_small", category = WorldObjectCategory.Ramp, launchAngleDegrees = 15f, speedMultiplier = 1f },
            new WorldObjectDefinition { id = "ramp_big", category = WorldObjectCategory.Ramp, launchAngleDegrees = 30f, speedMultiplier = 1.1f },
            new WorldObjectDefinition { id = "boost_pad", category = WorldObjectCategory.Booster, speedMultiplier = 1.35f, durationSeconds = 1.5f, consumesFuel = false },
            new WorldObjectDefinition { id = "launch_station", category = WorldObjectCategory.Launcher, speedMultiplier = 1.8f, durationSeconds = 2.0f, launchAngleDegrees = 25f, consumesFuel = false },
            new WorldObjectDefinition { id = "fuel_can", category = WorldObjectCategory.Pickup, fuelSeconds = 1.5f },
            new WorldObjectDefinition { id = "coin", category = WorldObjectCategory.Pickup, coinValue = 1 },
            new WorldObjectDefinition { id = "tire_stack", category = WorldObjectCategory.Obstacle, speedLossPercent = 20f },
            new WorldObjectDefinition { id = "oil_barrel", category = WorldObjectCategory.Obstacle, speedLossPercent = 10f, slipSeconds = 1.5f, sidePushSpeed = 5f },
            new WorldObjectDefinition { id = "road_sign_warning", category = WorldObjectCategory.Obstacle, speedLossPercent = 10f },
            new WorldObjectDefinition { id = "road_sign_arrow", category = WorldObjectCategory.Obstacle, speedLossPercent = 10f },
            new WorldObjectDefinition { id = "construction_gate", category = WorldObjectCategory.Obstacle, speedLossPercent = 25f },
            new WorldObjectDefinition { id = "jersey_barrier", category = WorldObjectCategory.Obstacle, speedLossPercent = 40f, sidePushSpeed = 9f },
            new WorldObjectDefinition { id = "hay_bale", category = WorldObjectCategory.Obstacle, speedLossPercent = 20f },
            new WorldObjectDefinition { id = "stunt_ring", category = WorldObjectCategory.StuntRing, speedLossPercent = 25f, coinValue = 12 }
        };

        public int Count => objects != null ? objects.Length : 0;

        public WorldObjectDefinition GetAt(int index) => objects[index];

        public WorldObjectDefinition FindById(string id)
        {
            if (objects == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < objects.Length; i++)
            {
                if (objects[i].id == id) return objects[i];
            }
            return null;
        }
    }
}
