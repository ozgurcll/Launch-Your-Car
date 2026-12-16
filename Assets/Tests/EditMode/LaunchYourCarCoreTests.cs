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
        public void UpgradeDefinition_CostFormula_MatchesGdd()
        {
            var def = new UpgradeDefinition { baseCost = 40, costGrowth = 1.22f, maxLevel = 20 };

            Assert.That(def.GetCostForLevel(0), Is.EqualTo(40));
            Assert.That(def.GetCostForLevel(1), Is.EqualTo(Mathf.RoundToInt(40 * Mathf.Pow(1.22f, 1))));
            Assert.That(def.GetCostForLevel(5), Is.EqualTo(Mathf.RoundToInt(40 * Mathf.Pow(1.22f, 5))));
            Assert.That(def.GetCostForLevel(20), Is.EqualTo(-1));
        }

        [Test]
        public void ChargeConfig_EvaluateOutcome_MatchesAllFourTiers()
        {
            ChargeConfigSO cfg = ScriptableObject.CreateInstance<ChargeConfigSO>();
            try
            {
                Assert.That(cfg.EvaluateOutcome(0.10f).Tier, Is.EqualTo(LaunchTier.Weak));
                Assert.That(cfg.EvaluateOutcome(0.10f).SpeedMultiplier, Is.EqualTo(0.85f).Within(0.001f));

                Assert.That(cfg.EvaluateOutcome(0.25f).Tier, Is.EqualTo(LaunchTier.Good));
                Assert.That(cfg.EvaluateOutcome(0.59f).SpeedMultiplier, Is.EqualTo(1.00f).Within(0.001f));

                Assert.That(cfg.EvaluateOutcome(0.60f).Tier, Is.EqualTo(LaunchTier.Great));
                Assert.That(cfg.EvaluateOutcome(0.89f).SpeedMultiplier, Is.EqualTo(1.15f).Within(0.001f));

                Assert.That(cfg.EvaluateOutcome(0.90f).Tier, Is.EqualTo(LaunchTier.Perfect));
                Assert.That(cfg.EvaluateOutcome(1.00f).SpeedMultiplier, Is.EqualTo(1.30f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(cfg);
            }
        }

        [Test]
        public void UpgradeManager_PurchaseAndStats_RespectCapsAndFormula()
        {
            GameObject go = new GameObject("TestUpgradeMgr");
            CarConfigSO carCfg = ScriptableObject.CreateInstance<CarConfigSO>();
            ChargeConfigSO chargeCfg = ScriptableObject.CreateInstance<ChargeConfigSO>();
            UpgradeCatalogSO catalog = ScriptableObject.CreateInstance<UpgradeCatalogSO>();

            try
            {
                UpgradeManager mgr = go.AddComponent<UpgradeManager>();
                SetSOField(mgr, "carConfig", carCfg);
                SetSOField(mgr, "chargeConfig", chargeCfg);
                SetSOField(mgr, "upgradeCatalog", catalog);

                var memSave = new InMemorySaveService();
                memSave.Data.coins = 100000;
                mgr.Initialize(memSave);

                // Buy fuel lv1 (cost 40)
                Assert.That(mgr.TryPurchaseUpgrade("fuel"), Is.True);
                Assert.That(mgr.GetLevel("fuel"), Is.EqualTo(1));
                Assert.That(mgr.CurrentStats.FuelSeconds, Is.EqualTo(6.8f).Within(0.001f));

                // Max wings (10 levels -> -40% air gravity cap)
                for (int i = 0; i < 12; i++) mgr.TryPurchaseUpgrade("wings");
                Assert.That(mgr.GetLevel("wings"), Is.EqualTo(10));
                Assert.That(mgr.CurrentStats.AirGravityReduction, Is.EqualTo(0.40f).Within(0.001f));

                // Max launch (15 levels -> 0.20 + 0.15 = 0.35 cap)
                for (int i = 0; i < 15; i++) mgr.TryPurchaseUpgrade("launch");
                Assert.That(mgr.CurrentStats.LaunchGreenWidth, Is.EqualTo(0.35f).Within(0.001f));

                // Nitro lv3 -> charges = 1 + floor(3/3) = 2, duration = 1.5 + 0.45 = 1.95
                for (int i = 0; i < 3; i++) mgr.TryPurchaseUpgrade("nitro");
                Assert.That(mgr.CurrentStats.NitroMaxCharges, Is.EqualTo(2));
                Assert.That(mgr.CurrentStats.NitroDuration, Is.EqualTo(1.95f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(carCfg);
                Object.DestroyImmediate(chargeCfg);
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void EconomyConfig_AdReviveAndNitroRefill_MatchFormulas()
        {
            EconomyConfigSO eco = ScriptableObject.CreateInstance<EconomyConfigSO>();
            try
            {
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
        public void ChunkSelectionUtility_NeverExceedsThreeConsecutiveSameType()
        {
            ChunkDefinitionSO c1 = ScriptableObject.CreateInstance<ChunkDefinitionSO>();
            ChunkDefinitionSO c2 = ScriptableObject.CreateInstance<ChunkDefinitionSO>();
            try
            {
                SetSOString(c1, "chunkId", "chunk_a");
                SetSOString(c2, "chunkId", "chunk_b");
                var defs = new List<ChunkDefinitionSO> { c1, c2 };
                var buffer = new List<ChunkDefinitionSO>();

                ChunkDefinitionSO chosen = ChunkSelectionUtility.SelectChunk(
                    defs,
                    "meadow",
                    ChunkDifficulty.Easy,
                    lastChunkId: "chunk_a",
                    consecutiveCount: 3,
                    maxConsecutiveSameType: 3,
                    reusableBuffer: buffer,
                    randomIndexSeed: 0);

                Assert.That(chosen, Is.Not.Null);
                Assert.That(chosen.ChunkId, Is.EqualTo("chunk_b"));
            }
            finally
            {
                Object.DestroyImmediate(c1);
                Object.DestroyImmediate(c2);
            }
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
