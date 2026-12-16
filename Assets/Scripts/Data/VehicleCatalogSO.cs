using System;
using UnityEngine;
using LaunchYourCar.Core;

namespace LaunchYourCar.Data
{
    [Serializable]
    public class VehicleDefinition
    {
        public string id;
        public int sortOrder;
        public string displayName;
        public string tierLabel = "T0";
        public string prefabName;
        public GameObject prefab;
        public Sprite icon;

        [Header("Unlock (GDD §4.1)")]
        [Min(0)] public int unlockDistanceMeters;
        [Min(0)] public int unlockCost;

        [Header("Stats (GDD §4.2)")]
        [Min(0.5f)] public float speedMult = 1f;
        [Min(0f)] public float fuelBonusSeconds;
        [Min(0.5f)] public float steerMult = 1f;
        [Range(0f, 0.5f)] public float airGravityBonus;
        [Range(0f, 0.5f)] public float bounceBonus;
        [Range(0.2f, 1.5f)] public float landingLossMult = 1f;
        [Range(0.1f, 1.5f)] public float obstacleLossMult = 1f;
        [Range(0f, 1f)] public float coinBonus;
        [Min(0)] public int extraNitroCharges;

        [Header("Feel (GDD §8)")]
        [Range(2f, 20f)] public float rollAngleDeg = 9f;
        [Range(0.7f, 1f)] public float landingSquash = 0.9f;

        [Header("Signature Perk")]
        public VehiclePerkType perkType = VehiclePerkType.None;
        public string perkTitle;
        public string perkDescription;
        public float perkParamA;
        public float perkParamB;
    }

    [CreateAssetMenu(fileName = "VehicleCatalog", menuName = "LaunchYourCar/Config/Vehicle Catalog")]
    public class VehicleCatalogSO : ScriptableObject
    {
        [Header("Car Tune 1★ -> 5★ (GDD §4.3 — default disabled for v1.0 playtest)")]
        [SerializeField] private bool carTuneEnabled = false;
        [SerializeField, Min(1)] private int maxTuneLevel = 5;
        [SerializeField, Min(0f)] private float statBonusPerTuneLevel = 0.08f;
        [SerializeField, Min(0f)] private float perkBonusPerTuneLevel = 0.10f;
        [SerializeField, Min(0.05f)] private float tuneCostMultOfPrice = 0.35f;
        [SerializeField, Min(1f)] private float tuneCostGrowth = 1.65f;
        [SerializeField, Min(10)] private int starterTuneBaseCost = 150;

        [Header("11 Vehicles (Ordered by Progression)")]
        [SerializeField] private VehicleDefinition[] vehicles =
        {
            new VehicleDefinition
            {
                id = "starter_truck", sortOrder = 0, displayName = "Starter Truck", tierLabel = "T0 · BALANCED",
                prefabName = "PF_StarterTruck", unlockDistanceMeters = 0, unlockCost = 0,
                speedMult = 1.00f, fuelBonusSeconds = 0.0f, steerMult = 1.00f, airGravityBonus = 0.00f,
                bounceBonus = 0.00f, landingLossMult = 1.00f, obstacleLossMult = 1.00f, coinBonus = 0.00f, extraNitroCharges = 0,
                rollAngleDeg = 9.0f, landingSquash = 0.90f,
                perkType = VehiclePerkType.None, perkTitle = "All-Rounder", perkDescription = "Balanced starter handling"
            },
            new VehicleDefinition
            {
                id = "car_01_dune_buggy", sortOrder = 1, displayName = "Dune Buggy", tierLabel = "T1 · GLIDER",
                prefabName = "PF_Car_01_DuneBuggy", unlockDistanceMeters = 250, unlockCost = 450,
                speedMult = 1.07f, fuelBonusSeconds = 0.5f, steerMult = 1.20f, airGravityBonus = 0.15f,
                bounceBonus = 0.05f, landingLossMult = 0.95f, obstacleLossMult = 1.00f, coinBonus = 0.00f, extraNitroCharges = 0,
                rollAngleDeg = 12.0f, landingSquash = 0.92f,
                perkType = VehiclePerkType.Featherframe, perkTitle = "Featherframe", perkDescription = "-15% air gravity, +5% bounce",
                perkParamA = 0.15f, perkParamB = 0.05f
            },
            new VehicleDefinition
            {
                id = "car_02_muscle_car", sortOrder = 2, displayName = "Muscle Car", tierLabel = "T1 · DRAG",
                prefabName = "PF_Car_02_MuscleCar", unlockDistanceMeters = 650, unlockCost = 1200,
                speedMult = 1.16f, fuelBonusSeconds = 0.5f, steerMult = 1.00f, airGravityBonus = 0.00f,
                bounceBonus = 0.00f, landingLossMult = 1.00f, obstacleLossMult = 1.00f, coinBonus = 0.05f, extraNitroCharges = 0,
                rollAngleDeg = 7.5f, landingSquash = 0.93f,
                perkType = VehiclePerkType.Supercharger, perkTitle = "Supercharger", perkDescription = "+15% Great/Perfect launch speed, +5% coins",
                perkParamA = 0.15f, perkParamB = 0.0f
            },
            new VehicleDefinition
            {
                id = "car_03_school_bus", sortOrder = 3, displayName = "School Bus", tierLabel = "T2 · JUGGERNAUT",
                prefabName = "PF_Car_03_SchoolBus", unlockDistanceMeters = 1200, unlockCost = 2600,
                speedMult = 1.16f, fuelBonusSeconds = 1.5f, steerMult = 0.85f, airGravityBonus = 0.00f,
                bounceBonus = 0.05f, landingLossMult = 0.90f, obstacleLossMult = 0.50f, coinBonus = 0.05f, extraNitroCharges = 0,
                rollAngleDeg = 7.0f, landingSquash = 0.85f,
                perkType = VehiclePerkType.HeavyBumper, perkTitle = "Heavy Bumper", perkDescription = "-50% obstacle loss; cones don't slow you",
                perkParamA = 0.50f, perkParamB = 1.0f
            },
            new VehicleDefinition
            {
                id = "car_04_ice_cream_van", sortOrder = 4, displayName = "Ice Cream Van", tierLabel = "T2 · FARMER",
                prefabName = "PF_Car_04_IceCreamVan", unlockDistanceMeters = 1700, unlockCost = 4800,
                speedMult = 1.22f, fuelBonusSeconds = 1.5f, steerMult = 0.95f, airGravityBonus = 0.00f,
                bounceBonus = 0.05f, landingLossMult = 0.95f, obstacleLossMult = 0.90f, coinBonus = 0.35f, extraNitroCharges = 0,
                rollAngleDeg = 10.5f, landingSquash = 0.87f,
                perkType = VehiclePerkType.SweetMagnet, perkTitle = "Sweet Magnet", perkDescription = "3.5m coin magnet +35% coin bonus",
                perkParamA = 3.5f, perkParamB = 0.35f
            },
            new VehicleDefinition
            {
                id = "car_05_rally_hatch", sortOrder = 5, displayName = "Rally Hatch", tierLabel = "T2 · BOOST",
                prefabName = "PF_Car_05_RallyHatch", unlockDistanceMeters = 2400, unlockCost = 8500,
                speedMult = 1.32f, fuelBonusSeconds = 2.0f, steerMult = 1.18f, airGravityBonus = 0.05f,
                bounceBonus = 0.10f, landingLossMult = 0.90f, obstacleLossMult = 0.85f, coinBonus = 0.10f, extraNitroCharges = 0,
                rollAngleDeg = 11.0f, landingSquash = 0.91f,
                perkType = VehiclePerkType.TurboGrip, perkTitle = "Turbo Grip", perkDescription = "+25% Boost/Nitro duration; ignores sand drag",
                perkParamA = 0.25f, perkParamB = 1.0f
            },
            new VehicleDefinition
            {
                id = "car_06_fire_truck", sortOrder = 6, displayName = "Fire Truck", tierLabel = "T3 · TANKER",
                prefabName = "PF_Car_06_FireTruck", unlockDistanceMeters = 3200, unlockCost = 14500,
                speedMult = 1.38f, fuelBonusSeconds = 3.0f, steerMult = 0.88f, airGravityBonus = 0.00f,
                bounceBonus = 0.10f, landingLossMult = 0.85f, obstacleLossMult = 0.65f, coinBonus = 0.10f, extraNitroCharges = 0,
                rollAngleDeg = 6.5f, landingSquash = 0.84f,
                perkType = VehiclePerkType.MegaTank, perkTitle = "Mega Tank", perkDescription = "+40% fuel cans; Clutch Save grants 2s boost",
                perkParamA = 0.40f, perkParamB = 2.0f
            },
            new VehicleDefinition
            {
                id = "car_08_military_jeep", sortOrder = 7, displayName = "Military Jeep", tierLabel = "T3 · ARMORED",
                prefabName = "PF_Car_08_MilitaryJeep", unlockDistanceMeters = 4200, unlockCost = 23000,
                speedMult = 1.45f, fuelBonusSeconds = 2.5f, steerMult = 1.02f, airGravityBonus = 0.05f,
                bounceBonus = 0.15f, landingLossMult = 0.70f, obstacleLossMult = 0.40f, coinBonus = 0.15f, extraNitroCharges = 0,
                rollAngleDeg = 7.0f, landingSquash = 0.88f,
                perkType = VehiclePerkType.ArmoredChassis, perkTitle = "Armored Chassis", perkDescription = "-60% obstacle loss, -30% landing loss",
                perkParamA = 0.60f, perkParamB = 0.30f
            },
            new VehicleDefinition
            {
                id = "car_09_monster_van", sortOrder = 8, displayName = "Monster Van", tierLabel = "T3 · BOUNCER",
                prefabName = "PF_Car_09_MonsterVan", unlockDistanceMeters = 5200, unlockCost = 36000,
                speedMult = 1.55f, fuelBonusSeconds = 3.0f, steerMult = 0.94f, airGravityBonus = 0.10f,
                bounceBonus = 0.25f, landingLossMult = 0.75f, obstacleLossMult = 0.60f, coinBonus = 0.20f, extraNitroCharges = 0,
                rollAngleDeg = 9.5f, landingSquash = 0.80f,
                perkType = VehiclePerkType.MegaBounce, perkTitle = "Mega Bounce", perkDescription = "+25% bounce, +15% ramp exit speed, +20% coins",
                perkParamA = 0.25f, perkParamB = 0.15f
            },
            new VehicleDefinition
            {
                id = "car_07_cyber_wedge", sortOrder = 9, displayName = "Cyber Wedge", tierLabel = "T4 · AERO NITRO",
                prefabName = "PF_Car_07_CyberWedge", unlockDistanceMeters = 6500, unlockCost = 58000,
                speedMult = 1.70f, fuelBonusSeconds = 3.5f, steerMult = 1.15f, airGravityBonus = 0.12f,
                bounceBonus = 0.15f, landingLossMult = 0.85f, obstacleLossMult = 0.75f, coinBonus = 0.25f, extraNitroCharges = 1,
                rollAngleDeg = 5.5f, landingSquash = 0.94f,
                perkType = VehiclePerkType.FluxCapacitor, perkTitle = "Flux Capacitor", perkDescription = "+1 Nitro, 0 fuel drain on Nitro, +20% green zone",
                perkParamA = 0.20f, perkParamB = 0.0f
            },
            new VehicleDefinition
            {
                id = "car_10_jet_racer", sortOrder = 10, displayName = "Jet Racer", tierLabel = "T4 · APEX JET",
                prefabName = "PF_Car_10_JetRacer", unlockDistanceMeters = 8000, unlockCost = 95000,
                speedMult = 1.90f, fuelBonusSeconds = 4.0f, steerMult = 1.12f, airGravityBonus = 0.25f,
                bounceBonus = 0.20f, landingLossMult = 0.80f, obstacleLossMult = 0.70f, coinBonus = 0.35f, extraNitroCharges = 1,
                rollAngleDeg = 5.0f, landingSquash = 0.94f,
                perkType = VehiclePerkType.AfterburnerWings, perkTitle = "Afterburner Wings", perkDescription = "-25% air gravity, +1 Nitro, ramp boost, +35% coins",
                perkParamA = 1.25f, perkParamB = 1.0f
            }
        };

        public bool CarTuneEnabled => carTuneEnabled;
        public int MaxTuneLevel => maxTuneLevel;
        public int Count => vehicles != null ? vehicles.Length : 0;

        public VehicleDefinition GetAt(int index) => vehicles[index];

        public VehicleDefinition FindById(string carId)
        {
            if (vehicles == null || string.IsNullOrEmpty(carId)) return vehicles != null && vehicles.Length > 0 ? vehicles[0] : null;
            for (int i = 0; i < vehicles.Length; i++)
            {
                if (vehicles[i] != null && vehicles[i].id == carId) return vehicles[i];
            }
            return vehicles.Length > 0 ? vehicles[0] : null;
        }

        public float GetTuneStatMultiplier(int tuneLevel)
        {
            if (!carTuneEnabled || tuneLevel <= 1) return 1f;
            return 1f + statBonusPerTuneLevel * (Mathf.Clamp(tuneLevel, 1, maxTuneLevel) - 1);
        }

        public float GetTunePerkMultiplier(int tuneLevel)
        {
            if (!carTuneEnabled || tuneLevel <= 1) return 1f;
            return 1f + perkBonusPerTuneLevel * (Mathf.Clamp(tuneLevel, 1, maxTuneLevel) - 1);
        }

        public int GetTuneCost(VehicleDefinition def, int currentTuneLevel)
        {
            if (!carTuneEnabled || def == null || currentTuneLevel >= maxTuneLevel) return -1;
            float baseCost = def.unlockCost > 0 ? def.unlockCost * tuneCostMultOfPrice : starterTuneBaseCost;
            return Mathf.RoundToInt(baseCost * Mathf.Pow(tuneCostGrowth, Mathf.Max(0, currentTuneLevel - 1)));
        }
    }
}
