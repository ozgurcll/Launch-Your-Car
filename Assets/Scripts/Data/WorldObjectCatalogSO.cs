using System;
using UnityEngine;
using LaunchYourCar.Core;

namespace LaunchYourCar.Data
{
    [Serializable]
    public class WorldObjectDefinition
    {
        public string id;
        public WorldObjectCategory category;
        public GameObject prefab;

        [Header("Obstacle")]
        [Range(0f, 100f)] public float speedLossPercent;

        [Header("Ramp / Launcher")]
        [Range(0f, 60f)] public float launchAngleDegrees;

        [Header("Booster / Launcher")]
        [Min(1f)] public float speedMultiplier = 1f;
        [Min(0f)] public float durationSeconds;
        public bool consumesFuel = true;

        [Header("Pickup")]
        [Min(0f)] public float fuelSeconds;
        [Min(0)] public int coinValue;
    }

    [CreateAssetMenu(fileName = "WorldObjectCatalog", menuName = "LaunchYourCar/Config/World Object Catalog")]
    public class WorldObjectCatalogSO : ScriptableObject
    {
        [SerializeField] private WorldObjectDefinition[] objects =
        {
            new WorldObjectDefinition { id = "cone", category = WorldObjectCategory.Obstacle, speedLossPercent = 10f },
            new WorldObjectDefinition { id = "crate", category = WorldObjectCategory.Obstacle, speedLossPercent = 25f },
            new WorldObjectDefinition { id = "wall_low", category = WorldObjectCategory.Obstacle, speedLossPercent = 40f },
            new WorldObjectDefinition { id = "ramp_small", category = WorldObjectCategory.Ramp, launchAngleDegrees = 15f, speedMultiplier = 1f },
            new WorldObjectDefinition { id = "ramp_big", category = WorldObjectCategory.Ramp, launchAngleDegrees = 30f, speedMultiplier = 1.1f },
            new WorldObjectDefinition { id = "boost_pad", category = WorldObjectCategory.Booster, speedMultiplier = 1.35f, durationSeconds = 1.5f, consumesFuel = false },
            new WorldObjectDefinition { id = "launch_station", category = WorldObjectCategory.Launcher, speedMultiplier = 1.8f, durationSeconds = 2.0f, launchAngleDegrees = 25f, consumesFuel = false },
            new WorldObjectDefinition { id = "fuel_can", category = WorldObjectCategory.Pickup, fuelSeconds = 1.5f },
            new WorldObjectDefinition { id = "coin", category = WorldObjectCategory.Pickup, coinValue = 1 }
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
