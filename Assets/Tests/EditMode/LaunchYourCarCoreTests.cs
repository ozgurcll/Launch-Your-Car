using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using LaunchYourCar.Core;
using LaunchYourCar.Data;
using LaunchYourCar.Economy;
using LaunchYourCar.Save;
using LaunchYourCar.World;

namespace LaunchYourCar.Tests.EditMode
{
    public class LaunchYourCarCoreTests
    {
        private sealed class InMemorySaveService : ISaveService
        {
            public SaveData Data = new SaveData();
            public int SaveCallCount;

            public SaveData Load() => Data;
            public void Save(SaveData data) { Data = data; SaveCallCount++; }
            public void Delete() => Data = new SaveData();
        }

        [Test]
        public void UpgradeDefinition_CostFormula_MatchesGddV1()
        {
            var def = new UpgradeDefinition { baseCost = 40, costGrowth = 1.22f, maxLevel = 25 };

            Assert.That(def.GetCostForLevel(0), Is.EqualTo(40));
            Assert.That(def.GetCostForLevel(1), Is.EqualTo(Mathf.RoundToInt(40 * Mathf.Pow(1.22f, 1))));
            Assert.That(def.GetCostForLevel(5), Is.EqualTo(Mathf.RoundToInt(40 * Mathf.Pow(1.22f, 5))));
            Assert.That(def.GetCostForLevel(25), Is.EqualTo(-1));
        }

        [Test]
        public void ChargeConfig_EvaluateOutcome_MatchesAllFourTiers()
        {
            ChargeConfigSO cfg = ScriptableObject.CreateInstance<ChargeConfigSO>();
            try
            {
                Assert.That(cfg.TargetGreenSeconds, Is.EqualTo(2.40f).Within(0.001f));
                Assert.That(cfg.DecayWhenOutsideGreen, Is.False);
                Assert.That(cfg.AppliesCoinMultToMilestones, Is.False);

                LaunchOutcome weak = cfg.EvaluateByGreenTime(0.79f);
                Assert.That(weak.Tier, Is.EqualTo(LaunchTier.Weak));
                Assert.That(weak.SegmentsFilled, Is.EqualTo(0));
                Assert.That(weak.SpeedMultiplier, Is.EqualTo(0.85f).Within(0.001f));
                Assert.That(weak.CoinMultiplier, Is.EqualTo(1.00f).Within(0.001f));

                LaunchOutcome good = cfg.EvaluateByGreenTime(0.80f);
                Assert.That(good.Tier, Is.EqualTo(LaunchTier.Good));
                Assert.That(good.SegmentsFilled, Is.EqualTo(1));
                Assert.That(good.SpeedMultiplier, Is.EqualTo(1.00f).Within(0.001f));
                Assert.That(good.CoinMultiplier, Is.EqualTo(1.25f).Within(0.001f));

                LaunchOutcome great = cfg.EvaluateByGreenTime(1.60f);
                Assert.That(great.Tier, Is.EqualTo(LaunchTier.Great));
                Assert.That(great.SegmentsFilled, Is.EqualTo(2));
                Assert.That(great.SpeedMultiplier, Is.EqualTo(1.15f).Within(0.001f));
                Assert.That(great.CoinMultiplier, Is.EqualTo(1.50f).Within(0.001f));

                LaunchOutcome perfect = cfg.EvaluateByGreenTime(2.40f);
                Assert.That(perfect.Tier, Is.EqualTo(LaunchTier.Perfect));
                Assert.That(perfect.SegmentsFilled, Is.EqualTo(3));
                Assert.That(perfect.SpeedMultiplier, Is.EqualTo(1.30f).Within(0.001f));
                Assert.That(perfect.CoinMultiplier, Is.EqualTo(2.00f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(cfg);
            }
        }

        [Test]
        public void GameFeelConfig_AndSaveDataV4_MatchSpecDefaults()
        {
            GameFeelConfigSO feel = ScriptableObject.CreateInstance<GameFeelConfigSO>();
            try
            {
                Assert.That(feel.MaxHitStopDurationSec, Is.LessThanOrEqualTo(0.075f));
                Assert.That(feel.TraumaDecayPerSec, Is.EqualTo(1.6f).Within(0.001f));
                Assert.That(feel.BaseFov, Is.EqualTo(60f).Within(0.001f));
                Assert.That(feel.MaxSpeedFov, Is.EqualTo(74f).Within(0.001f));
                Assert.That(feel.MaxFlashesPerSecond, Is.LessThanOrEqualTo(3));

                Assert.That(feel.SkillTreeJuice.openFocusDurationSec, Is.EqualTo(0.28f).Within(0.001f));
                Assert.That(feel.SkillTreeJuice.edgeUnlockFillSec, Is.EqualTo(0.28f).Within(0.001f));
                Assert.That(feel.SkillTreeJuice.buyPopScale, Is.EqualTo(1.28f).Within(0.001f));
                Assert.That(feel.SkillTreeJuice.prestigeHoldSec, Is.EqualTo(1.00f).Within(0.001f));

                // Verify v3 -> v5 SaveData migration sets screenShakeStrength = 1.0 and targetFrameRate = 60.
                SaveData legacy = new SaveData { version = 3, screenShakeStrength = 0f, targetFrameRate = 0 };
                legacy.EnsureInitialized();
                Assert.That(legacy.version, Is.EqualTo(5));
                Assert.That(legacy.screenShakeStrength, Is.EqualTo(1.0f).Within(0.001f));
                Assert.That(legacy.targetFrameRate, Is.EqualTo(60));
                Assert.That(legacy.reduceFlashing, Is.False);
                Assert.That(legacy.reduceMotion, Is.False);
                Assert.That(legacy.colorblindMode, Is.False);

                // Verify UIPaletteSO separates standard vs colorblind fuel/charge colors.
                UIPaletteSO palette = ScriptableObject.CreateInstance<UIPaletteSO>();
                try
                {
                    Assert.That(palette.GetTheme(false).fuelHigh, Is.Not.EqualTo(palette.GetTheme(true).fuelHigh));
                    Assert.That(palette.GetTheme(false).chargeSeg1Good, Is.Not.EqualTo(palette.GetTheme(true).chargeSeg1Good));
                }
                finally
                {
                    Object.DestroyImmediate(palette);
                }
            }
            finally
            {
                Object.DestroyImmediate(feel);
            }
        }

        [Test]
        public void UpgradeManager_V1CapsAndVehicles_MatchGddV1()
        {
            GameObject go = new GameObject("TestUpgradeMgr");
            CarConfigSO carCfg = ScriptableObject.CreateInstance<CarConfigSO>();
            ChargeConfigSO chargeCfg = ScriptableObject.CreateInstance<ChargeConfigSO>();
            UpgradeCatalogSO catalog = ScriptableObject.CreateInstance<UpgradeCatalogSO>();
            VehicleCatalogSO vehicles = ScriptableObject.CreateInstance<VehicleCatalogSO>();

            try
            {
                UpgradeManager mgr = go.AddComponent<UpgradeManager>();
                SetSOField(mgr, "carConfig", carCfg);
                SetSOField(mgr, "chargeConfig", chargeCfg);
                SetSOField(mgr, "upgradeCatalog", catalog);
                SetSOField(mgr, "vehicleCatalog", vehicles);

                var memSave = new InMemorySaveService();
                memSave.Data.coins = 500000;
                memSave.Data.bestDistanceMeters = 9000;
                mgr.Initialize(memSave);

                // Fuel lv1 = 6.0 + 0.65 = 6.65s
                Assert.That(mgr.TryPurchaseUpgrade("fuel"), Is.True);
                Assert.That(mgr.CurrentStats.FuelSeconds, Is.EqualTo(6.65f).Within(0.001f));

                // Nitro lv0 = 0 charges; lv1 = 1 charge; lv4 = 1 + floor(3/3) = 2 charges
                Assert.That(mgr.CurrentStats.NitroMaxCharges, Is.EqualTo(0));
                mgr.TryPurchaseUpgrade("nitro");
                Assert.That(mgr.CurrentStats.NitroMaxCharges, Is.EqualTo(1));
                for (int i = 0; i < 3; i++) mgr.TryPurchaseUpgrade("nitro");
                Assert.That(mgr.CurrentStats.NitroMaxCharges, Is.EqualTo(2));

                // 11 vehicles loaded; CarTune disabled by default per Game Designer
                Assert.That(vehicles.Count, Is.EqualTo(11));
                Assert.That(vehicles.CarTuneEnabled, Is.False);

                // Purchase Dune Buggy (unlock 250m, cost 450)
                Assert.That(mgr.GetVehicleState("car_01_dune_buggy"), Is.EqualTo(VehicleUnlockState.Unlocked));
                Assert.That(mgr.TryPurchaseVehicle("car_01_dune_buggy"), Is.True);
                Assert.That(mgr.GetVehicleState("car_01_dune_buggy"), Is.EqualTo(VehicleUnlockState.Equipped));
                Assert.That(mgr.CurrentStats.PerkType, Is.EqualTo(VehiclePerkType.Featherframe));
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(carCfg);
                Object.DestroyImmediate(chargeCfg);
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(vehicles);
            }
        }

        [Test]
        public void ZoneCatalog_OverdriveLoop_ScalesCoinsAndDensity()
        {
            ZoneCatalogSO zones = ScriptableObject.CreateInstance<ZoneCatalogSO>();
            try
            {
                Assert.That(zones.LastBiomeEndMeters, Is.EqualTo(4200));
                Assert.That(zones.GetOverdriveLoopIndex(3000), Is.EqualTo(0));
                Assert.That(zones.GetOverdriveLoopIndex(4200), Is.EqualTo(1));
                Assert.That(zones.GetOverdriveCoinMultiplier(4200), Is.EqualTo(1.20f).Within(0.001f));
                Assert.That(zones.GetOverdriveDensityBonus(12000), Is.EqualTo(0.45f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(zones);
            }
        }

        [Test]
        public void EconomyConfig_AdReviveAndMilestones_MatchGddV1()
        {
            EconomyConfigSO eco = ScriptableObject.CreateInstance<EconomyConfigSO>();
            try
            {
                Assert.That(eco.Milestones.Length, Is.EqualTo(9));
                Assert.That(eco.Milestones[8].distanceMeters, Is.EqualTo(10000));
                Assert.That(eco.Milestones[8].coinReward, Is.EqualTo(8000));
                Assert.That(eco.GetNitroRefillCost(0), Is.EqualTo(14));
                Assert.That(eco.GetNitroRefillCost(1), Is.EqualTo(21));
                Assert.That(eco.GetAdReviveFuelSeconds(0), Is.EqualTo(5.0f).Within(0.001f));
                Assert.That(eco.GetAdReviveFuelSeconds(1), Is.EqualTo(3.5f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(eco);
            }
        }

        [Test]
        public void EconomyConfig_LuckyRunAndWelcomeBonus_FollowChanceAndFirstRunRules()
        {
            EconomyConfigSO eco = ScriptableObject.CreateInstance<EconomyConfigSO>();
            try
            {
                Assert.That(eco.LuckyRun.chance, Is.EqualTo(0.35f).Within(0.001f));
                Assert.That(eco.LuckyRunBonuses.Length, Is.EqualTo(3));

                // First runs never roll a Lucky Run, so it cannot hide the Welcome Bonus.
                Assert.That(eco.TryRollLuckyRunBonus(1, 0.0f, 0.0f, out _), Is.False);
                Assert.That(eco.TryRollLuckyRunBonus(2, 0.35f, 0.0f, out _), Is.False);

                Assert.That(eco.TryRollLuckyRunBonus(2, 0.34f, 0.0f, out LuckyRunBonusDefinition pickup), Is.True);
                Assert.That(pickup.type, Is.EqualTo(LuckyRunBonusType.PickupCoins));
                Assert.That(pickup.multiplier, Is.EqualTo(2.0f).Within(0.001f));

                Assert.That(eco.TryRollLuckyRunBonus(10, 0.0f, 0.5f, out LuckyRunBonusDefinition distance), Is.True);
                Assert.That(distance.type, Is.EqualTo(LuckyRunBonusType.DistanceCoins));

                Assert.That(eco.TryRollLuckyRunBonus(10, 0.0f, 1.0f, out LuckyRunBonusDefinition stunt), Is.True);
                Assert.That(stunt.type, Is.EqualTo(LuckyRunBonusType.StuntCoins));

                Assert.That(eco.GetWelcomeBonusCoins(0, 38), Is.EqualTo(22));
                Assert.That(eco.GetWelcomeBonusCoins(1, 60), Is.EqualTo(0));
                Assert.That(eco.GetWelcomeBonusCoins(1, 75), Is.EqualTo(0));
                Assert.That(eco.GetWelcomeBonusCoins(2, 0), Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(eco);
            }
        }

        [Test]
        public void ChunkAssets_EveryObstacleRow_KeepsOneGhostLaneFreeForTheCar()
        {
            // 4 ghost lanes of 2.75m; the car body is 2.15m wide.
            float[] laneCenters = { -4.125f, -1.375f, 1.375f, 4.125f };
            const float carHalfWidth = 1.075f;

            var catalog = AssetDatabase.LoadAssetAtPath<WorldObjectCatalogSO>("Assets/ScriptableObjects/Configs/WorldObjectCatalog.asset");
            Assert.That(catalog, Is.Not.Null);

            string[] guids = AssetDatabase.FindAssets("t:ChunkDefinitionSO", new[] { "Assets/ScriptableObjects/Chunks" });
            Assert.That(guids.Length, Is.EqualTo(15));

            foreach (string guid in guids)
            {
                var chunk = AssetDatabase.LoadAssetAtPath<ChunkDefinitionSO>(AssetDatabase.GUIDToAssetPath(guid));
                ChunkObjectPlacement[] placements = chunk.Placements;

                for (int i = 0; i < placements.Length; i++)
                {
                    bool anyLaneFree = false;
                    for (int lane = 0; lane < laneCenters.Length && !anyLaneFree; lane++)
                    {
                        bool laneFree = true;
                        for (int j = 0; j < placements.Length && laneFree; j++)
                        {
                            if (Mathf.Abs(placements[j].localZ - placements[i].localZ) > 4f) continue;

                            WorldObjectDefinition def = catalog.FindById(placements[j].objectId);
                            if (def == null || def.category != WorldObjectCategory.Obstacle) continue;

                            float halfWidth = GetColliderHalfWidth(def.prefab);
                            laneFree = Mathf.Abs(placements[j].localX - laneCenters[lane]) >= halfWidth + carHalfWidth;
                        }
                        anyLaneFree = laneFree;
                    }

                    Assert.That(anyLaneFree, Is.True, $"{chunk.name}: no free lane at z={placements[i].localZ}");
                }
            }
        }

        private static float GetColliderHalfWidth(GameObject prefab)
        {
            Collider col = prefab.GetComponentInChildren<Collider>();
            if (col is BoxCollider box) return box.size.x * 0.5f * box.transform.lossyScale.x;
            if (col is SphereCollider sphere) return sphere.radius * sphere.transform.lossyScale.x;
            if (col is CapsuleCollider capsule) return capsule.radius * capsule.transform.lossyScale.x;
            return 0f;
        }

        [Test]
        public void ObstacleImpactUtility_SidePush_PointsAwayFromObstacleCenter()
        {
            Assert.That(ObstacleImpactUtility.GetSidePushDirection(-2.75f, -1.375f), Is.EqualTo(1f));
            Assert.That(ObstacleImpactUtility.GetSidePushDirection(-2.75f, -4.125f), Is.EqualTo(-1f));
            Assert.That(ObstacleImpactUtility.GetSidePushDirection(0f, 1.375f), Is.EqualTo(1f));

            // Dead-center hits are pushed toward the middle of the road.
            Assert.That(ObstacleImpactUtility.GetSidePushDirection(2.75f, 2.75f), Is.EqualTo(-1f));
            Assert.That(ObstacleImpactUtility.GetSidePushDirection(-2.75f, -2.75f), Is.EqualTo(1f));
        }

        [Test]
        public void WorldObjectCatalog_ObstacleFamilies_HaveTheirOwnEffect()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<WorldObjectCatalogSO>("Assets/ScriptableObjects/Configs/WorldObjectCatalog.asset");
            var defaults = ScriptableObject.CreateInstance<WorldObjectCatalogSO>();
            Assert.That(catalog, Is.Not.Null);

            Assert.That(catalog.FindById("oil_barrel").slipSeconds, Is.GreaterThan(0f));
            Assert.That(catalog.FindById("oil_barrel").sidePushSpeed, Is.GreaterThan(0f));
            Assert.That(catalog.FindById("crate").coinValue, Is.GreaterThan(0));
            Assert.That(catalog.FindById("wall_low").sidePushSpeed, Is.GreaterThan(0f));
            Assert.That(catalog.FindById("jersey_barrier").sidePushSpeed, Is.GreaterThan(0f));

            // Light obstacles stay plain speed bumps, and the asset matches the code defaults.
            for (int i = 0; i < catalog.Count; i++)
            {
                WorldObjectDefinition def = catalog.GetAt(i);
                if (def.category != WorldObjectCategory.Obstacle) continue;

                WorldObjectDefinition fallback = defaults.FindById(def.id);
                Assert.That(fallback, Is.Not.Null, def.id);
                Assert.That(def.speedLossPercent, Is.EqualTo(fallback.speedLossPercent), def.id);
                Assert.That(def.slipSeconds, Is.EqualTo(fallback.slipSeconds), def.id);
                Assert.That(def.sidePushSpeed, Is.EqualTo(fallback.sidePushSpeed), def.id);
                Assert.That(def.coinValue, Is.EqualTo(fallback.coinValue), def.id);
            }

            Object.DestroyImmediate(defaults);
        }

        [Test]
        public void ChunkSelectionUtility_RingRaise_FollowsRampSkillFlightPath()
        {
            // Big ramp (30 deg), ring 12 m behind it: +30% launch velocity lifts the path by 12 * sin(30) * 0.3 = 1.8 m.
            Assert.That(ChunkSelectionUtility.GetRingRaiseMeters(12f, 30f, 1.3f), Is.EqualTo(1.8f).Within(0.001f));
            Assert.That(ChunkSelectionUtility.GetRingRaiseMeters(12f, 30f, 1f), Is.EqualTo(0f));
            Assert.That(ChunkSelectionUtility.GetRingRaiseMeters(12f, 30f, 0f), Is.EqualTo(0f));
            Assert.That(ChunkSelectionUtility.GetRingRaiseMeters(0f, 30f, 1.3f), Is.EqualTo(0f));
        }

        [Test]
        public void StuntRingUtility_PassesThroughHoleAndHitsFrameBaseOrPosts()
        {
            StuntRingShape shape = StuntRingShape.Default;
            Vector3 carExtents = new Vector3(1.075f, 0.925f, 2.125f);

            // Half-buried ring (Easy): an arch. The two middle ghost lanes drive or hop through, the outer lanes clip the frame.
            Vector3 buried = new Vector3(0f, -2.7f, 47f);
            Assert.That(Evaluate(buried, new Vector3(0f, 1.05f, 47f)), Is.EqualTo(StuntRingContact.Pass));
            Assert.That(Evaluate(buried, new Vector3(-1.375f, 1.05f, 47f)), Is.EqualTo(StuntRingContact.Pass));
            Assert.That(Evaluate(buried, new Vector3(1.375f, 2.2f, 47f)), Is.EqualTo(StuntRingContact.Pass));
            Assert.That(Evaluate(buried, new Vector3(4.125f, 1.05f, 47f)), Is.EqualTo(StuntRingContact.Hit));
            Assert.That(Evaluate(buried, new Vector3(-4.125f, 1.05f, 47f)), Is.EqualTo(StuntRingContact.Hit));
            Assert.That(Evaluate(buried, new Vector3(5.5f, 1.05f, 47f)), Is.EqualTo(StuntRingContact.Miss));

            // Raised ring (Mid/Hard): a big-ramp flight passes, a low or wide flight clips the frame, the road below is free.
            Vector3 raised = new Vector3(0f, 2.1f, 60f);
            Assert.That(Evaluate(raised, new Vector3(1.375f, 6.25f, 60f)), Is.EqualTo(StuntRingContact.Pass));
            Assert.That(Evaluate(raised, new Vector3(0f, 3.7f, 60f)), Is.EqualTo(StuntRingContact.Hit));
            Assert.That(Evaluate(raised, new Vector3(3.9f, 7.3f, 60f)), Is.EqualTo(StuntRingContact.Hit));
            Assert.That(Evaluate(raised, new Vector3(0f, 1.05f, 60f)), Is.EqualTo(StuntRingContact.Miss));
            Assert.That(Evaluate(raised, new Vector3(4.125f, 1.05f, 60f)), Is.EqualTo(StuntRingContact.Miss));

            // Ring standing on the road: the base slab and the posts are solid for a car on the ground.
            Vector3 standing = new Vector3(0f, 0f, 60f);
            Assert.That(Evaluate(standing, new Vector3(4.2f, 0.3f, 60f)), Is.EqualTo(StuntRingContact.Hit));
            Assert.That(Evaluate(standing, new Vector3(3.6f, 2.6f, 60f)), Is.EqualTo(StuntRingContact.Hit));
            Assert.That(Evaluate(standing, new Vector3(5.5f, 3.4f, 60f)), Is.EqualTo(StuntRingContact.Miss));

            StuntRingContact Evaluate(Vector3 ringOrigin, Vector3 carCenter) =>
                StuntRingUtility.Evaluate(shape, ringOrigin, carCenter, carExtents);
        }

        [Test]
        public void ChunkSelectionUtility_RespectsConsecutiveGuardAnd60_25_15Weights()
        {
            Assert.That(ChunkSelectionUtility.RollChunkType(0.30f), Is.EqualTo(ChunkType.ObstacleOnly));
            Assert.That(ChunkSelectionUtility.RollChunkType(0.70f), Is.EqualTo(ChunkType.StuntRamp));
            Assert.That(ChunkSelectionUtility.RollChunkType(0.95f), Is.EqualTo(ChunkType.BoostOrLaunch));

            // Stunt rings are only reachable from a ramp launch, so they depend on the chunk's ramp.
            Assert.That(ChunkSelectionUtility.IsRamp("ramp_small"), Is.True);
            Assert.That(ChunkSelectionUtility.IsRamp("ramp_big"), Is.True);
            Assert.That(ChunkSelectionUtility.IsRamp("boost_pad"), Is.False);
            Assert.That(ChunkSelectionUtility.RequiresRampLaunch("stunt_ring"), Is.True);
            Assert.That(ChunkSelectionUtility.RequiresRampLaunch("coin"), Is.False);

            ChunkDefinitionSO c1 = ScriptableObject.CreateInstance<ChunkDefinitionSO>();
            ChunkDefinitionSO c2 = ScriptableObject.CreateInstance<ChunkDefinitionSO>();
            try
            {
                SetSOString(c1, "chunkId", "chunk_a");
                SetSOString(c2, "chunkId", "chunk_b");
                var defs = new List<ChunkDefinitionSO> { c1, c2 };
                var buffer = new List<ChunkDefinitionSO>();

                ChunkDefinitionSO chosen = ChunkSelectionUtility.SelectChunk(
                    defs, "meadow", ChunkDifficulty.Easy,
                    lastChunkId: "chunk_a", consecutiveCount: 1, maxConsecutiveSameType: 1,
                    reusableBuffer: buffer, randomIndexSeed: 0);

                Assert.That(chosen, Is.Not.Null);
                Assert.That(chosen.ChunkId, Is.EqualTo("chunk_b"));
            }
            finally
            {
                Object.DestroyImmediate(c1);
                Object.DestroyImmediate(c2);
            }
        }

        [Test]
        public void PrestigeAndSkillTree_FormulasAndCycleReset_PreserveOwnedCarsAndApplyMemory()
        {
            GameObject go = new GameObject("TestPrestige");
            CarConfigSO carCfg = ScriptableObject.CreateInstance<CarConfigSO>();
            ChargeConfigSO chargeCfg = ScriptableObject.CreateInstance<ChargeConfigSO>();
            UpgradeCatalogSO upgCat = ScriptableObject.CreateInstance<UpgradeCatalogSO>();
            VehicleCatalogSO vehCat = ScriptableObject.CreateInstance<VehicleCatalogSO>();
            SkillTreeCatalogSO skillCat = ScriptableObject.CreateInstance<SkillTreeCatalogSO>();
            PrestigeConfigSO prestigeCfg = ScriptableObject.CreateInstance<PrestigeConfigSO>();

            try
            {
                UpgradeManager upg = go.AddComponent<UpgradeManager>();
                SetSOField(upg, "carConfig", carCfg);
                SetSOField(upg, "chargeConfig", chargeCfg);
                SetSOField(upg, "upgradeCatalog", upgCat);
                SetSOField(upg, "vehicleCatalog", vehCat);
                SetSOField(upg, "prestigeConfig", prestigeCfg);

                SkillTreeManager tree = go.AddComponent<SkillTreeManager>();
                SetSOField(tree, "catalog", skillCat);
                SetSOField(tree, "upgradeManager", upg);

                PrestigeManager prestige = go.AddComponent<PrestigeManager>();
                SetSOField(prestige, "prestigeConfig", prestigeCfg);
                SetSOField(prestige, "upgradeManager", upg);

                var memSave = new InMemorySaveService();
                memSave.Data.coins = 50000;
                memSave.Data.cycleBestDistanceMeters = 1020; // >= 850m P0 target (+20% overDist)
                memSave.Data.allTimeBestDistanceMeters = 1020;
                memSave.Data.bestDistanceMeters = 1020;
                memSave.Data.TryOwnCar("car_01_dune_buggy");
                memSave.Data.SetPermanentPerkLevel("pp_keep_equip", 1);
                memSave.Data.SetPermanentPerkLevel("pp_start_coins", 2);
                upg.Initialize(memSave);

                // Skill tree parent/prestige gates
                Assert.That(tree.GetNodeState("eco_coins"), Is.EqualTo(SkillNodeState.Available));
                Assert.That(tree.GetNodeState("eco_magnet"), Is.EqualTo(SkillNodeState.PrestigeLocked));
                Assert.That(tree.TryPurchaseNode("eco_coins"), Is.True);
                Assert.That(tree.GetNodeLevel("eco_coins"), Is.EqualTo(1));

                // Execute Prestige P0 -> P1
                Assert.That(prestige.CanPrestige, Is.True);
                int expectedPP = prestige.CalculatePendingPP();
                Assert.That(expectedPP, Is.GreaterThanOrEqualTo(3));
                Assert.That(prestige.TryExecutePrestige(), Is.True);

                Assert.That(prestige.CurrentPrestigeLevel, Is.EqualTo(1));
                Assert.That(prestige.PrestigePoints, Is.EqualTo(expectedPP));
                Assert.That(prestige.CycleBestDistance, Is.EqualTo(0));
                Assert.That(memSave.Data.coins, Is.EqualTo(600)); // 300 * P1 * lv2
                Assert.That(memSave.Data.IsCarOwned("car_01_dune_buggy"), Is.True); // Owned cars NEVER wiped
                Assert.That(tree.GetNodeLevel("eco_coins"), Is.EqualTo(0)); // Normal node reset
                Assert.That(tree.GetNodeLevel("air_wings"), Is.EqualTo(1)); // pp_keep_equip kept Lv.1
                Assert.That(tree.GetNodeLevel("spd_nitro"), Is.EqualTo(1));
                Assert.That(tree.GetNodeState("eco_magnet"), Is.EqualTo(SkillNodeState.ParentLocked)); // P1 gate unlocked, needs eco_coins
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(carCfg);
                Object.DestroyImmediate(chargeCfg);
                Object.DestroyImmediate(upgCat);
                Object.DestroyImmediate(vehCat);
                Object.DestroyImmediate(skillCat);
                Object.DestroyImmediate(prestigeCfg);
            }
        }

        [Test]
        public void Localization_ResolveLanguage_UsesSavedChoiceBeforeDeviceLanguage()
        {
            Assert.That(new SaveData().languageCode, Is.Empty);

            // No choice saved yet: the device language decides, anything but Turkish falls back to English.
            Assert.That(Localization.ResolveLanguage("", SystemLanguage.Turkish), Is.EqualTo(GameLanguage.Turkish));
            Assert.That(Localization.ResolveLanguage(null, SystemLanguage.German), Is.EqualTo(GameLanguage.English));

            Assert.That(Localization.ResolveLanguage(Localization.EnglishCode, SystemLanguage.Turkish), Is.EqualTo(GameLanguage.English));
            Assert.That(Localization.ResolveLanguage(Localization.TurkishCode, SystemLanguage.English), Is.EqualTo(GameLanguage.Turkish));
            Assert.That(Localization.GetCode(GameLanguage.Turkish), Is.EqualTo(Localization.TurkishCode));
        }

        [Test]
        public void Localization_Lookup_FallsBackToKeyAndTranslatesSavedMissionText()
        {
            var table = ScriptableObject.CreateInstance<LocalizationTableSO>();
            int changes = 0;
            System.Action onChanged = () => changes++;

            try
            {
                table.entries.Add(new LocalizedTextEntry { key = "NEW BEST!", turkish = "YENİ REKOR!" });
                table.entries.Add(new LocalizedTextEntry { key = "ARAÇLAR", english = "CARS" });
                table.entries.Add(new LocalizedTextEntry { key = "Use {0} ramps in 1 run", turkish = "1 turda {0} rampa kullan" });
                table.entries.Add(new LocalizedTextEntry { key = "Need {0} coins", turkish = "{0} altın {broken" });

                Localization.Initialize(table, GameLanguage.Turkish);
                Localization.LanguageChanged += onChanged;

                Assert.That(Localization.Get("NEW BEST!"), Is.EqualTo("YENİ REKOR!"));
                Assert.That(Localization.Get("ARAÇLAR"), Is.EqualTo("ARAÇLAR"));
                Assert.That(Localization.Get("No entry"), Is.EqualTo("No entry"));
                Assert.That(Localization.ToUpper("Nitro Sistemi"), Is.EqualTo("NİTRO SİSTEMİ"));

                // Saved mission texts carry the number already; only the first one is the target.
                Assert.That(Localization.FormatBaked("Use 1 ramps in 1 run", 1), Is.EqualTo("1 turda 1 rampa kullan"));
                Assert.That(Localization.FormatBaked("Use 12 ramps in 1 run", 12), Is.EqualTo("1 turda 12 rampa kullan"));

                // A translation with a broken placeholder falls back to the source text.
                Assert.That(Localization.Format("Need {0} coins", 40), Is.EqualTo("Need 40 coins"));

                Localization.SetLanguage(GameLanguage.English);
                Localization.SetLanguage(GameLanguage.English);
                Assert.That(changes, Is.EqualTo(1));
                Assert.That(Localization.Get("NEW BEST!"), Is.EqualTo("NEW BEST!"));
                Assert.That(Localization.Get("ARAÇLAR"), Is.EqualTo("CARS"));
            }
            finally
            {
                Localization.LanguageChanged -= onChanged;
                Localization.Initialize(null, GameLanguage.English);
                Object.DestroyImmediate(table);
            }
        }

        [Test]
        public void LocalizationTable_CoversEveryCatalogTextAndKeepsPlaceholders()
        {
            var table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>("Assets/ScriptableObjects/Configs/LocalizationTable.asset");
            Assert.That(table, Is.Not.Null);
            Assert.That(table.entries.Count, Is.GreaterThan(0));

            foreach (LocalizedTextEntry entry in table.entries)
            {
                AssertSamePlaceholders(entry.key, entry.english);
                AssertSamePlaceholders(entry.key, entry.turkish);
            }

            // Every name and description a catalog shows to the player needs its Turkish text.
            var textFields = new List<string>
            {
                "displayName", "description", "tierLabel", "perkTitle", "perkDescription",
                "popLabel", "toastText", "unlockedBiomeLabel", "descriptionFormat"
            };

            string[] guids = AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/ScriptableObjects/Configs" });
            foreach (string guid in guids)
            {
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset == null || asset is LocalizationTableSO) continue;

                SerializedProperty prop = new SerializedObject(asset).GetIterator();
                bool enterChildren = true;
                while (prop.Next(enterChildren))
                {
                    enterChildren = prop.propertyType != SerializedPropertyType.String;
                    if (prop.propertyType != SerializedPropertyType.String || !textFields.Contains(prop.name)) continue;
                    if (string.IsNullOrEmpty(prop.stringValue)) continue;

                    Assert.That(table.TryGet(prop.stringValue, GameLanguage.Turkish, out _), Is.True,
                        $"{asset.name}: \"{prop.stringValue}\" has no Turkish text");
                }
            }
        }

        private static void AssertSamePlaceholders(string key, string translation)
        {
            if (string.IsNullOrEmpty(translation)) return;

            var expected = new List<string>();
            var actual = new List<string>();
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(key, @"\{(\d+)"))
            {
                if (!expected.Contains(m.Groups[1].Value)) expected.Add(m.Groups[1].Value);
            }
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(translation, @"\{(\d+)"))
            {
                if (!actual.Contains(m.Groups[1].Value)) actual.Add(m.Groups[1].Value);
            }

            Assert.That(actual, Is.EquivalentTo(expected), $"Placeholders differ for \"{key}\"");
        }

        private static void SetSOField(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetSOString(Object target, string field, string value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
