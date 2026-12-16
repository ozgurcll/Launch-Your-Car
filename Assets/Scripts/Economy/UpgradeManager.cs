using UnityEngine;
using LaunchYourCar.Core;
using LaunchYourCar.Data;
using LaunchYourCar.Events;
using LaunchYourCar.Save;

namespace LaunchYourCar.Economy
{
    public struct UpgradeDisplayInfo
    {
        public string Id;
        public string DisplayName;
        public UpgradeCategory Category;
        public UpgradeStatType StatType;
        public Sprite Icon;
        public int Level;
        public int MaxLevel;
        public int NextCost;
        public bool IsMaxed;
        public bool CanAfford;
        public float PerLevelValue;
        public string EffectLabelFormat;
    }

    public class UpgradeManager : MonoBehaviour
    {
        [Header("Configs")]
        [SerializeField] private CarConfigSO carConfig;
        [SerializeField] private ChargeConfigSO chargeConfig;
        [SerializeField] private UpgradeCatalogSO upgradeCatalog;

        [Header("Events")]
        [SerializeField] private EconomyEventsSO economyEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        private ISaveService _saveService;
        private SaveData _saveData;
        private PlayerStats _currentStats;

        public SaveData SaveData => _saveData;
        public PlayerStats CurrentStats => _currentStats;
        public UpgradeCatalogSO Catalog => upgradeCatalog;
        public int Coins => _saveData != null ? _saveData.coins : 0;
        public int BestDistanceMeters => _saveData != null ? _saveData.bestDistanceMeters : 0;

        private void Awake()
        {
            Initialize(new JsonSaveService());
        }

        public void Initialize(ISaveService saveService)
        {
            _saveService = saveService;
            _saveData = _saveService.Load();
            RecalculateStats(notify: false);
        }

        private void OnEnable()
        {
            if (uiRequests != null)
            {
                uiRequests.UpgradeBuyRequested += HandleUpgradeBuyRequested;
                uiRequests.SoundToggleChanged += HandleSoundToggleChanged;
                uiRequests.HapticsToggleChanged += HandleHapticsToggleChanged;
            }
        }

        private void OnDisable()
        {
            if (uiRequests != null)
            {
                uiRequests.UpgradeBuyRequested -= HandleUpgradeBuyRequested;
                uiRequests.SoundToggleChanged -= HandleSoundToggleChanged;
                uiRequests.HapticsToggleChanged -= HandleHapticsToggleChanged;
            }
        }

        private void Start()
        {
            if (economyEvents != null)
            {
                economyEvents.RaiseCoinsChanged(_saveData.coins);
                economyEvents.RaiseBestDistanceChanged(_saveData.bestDistanceMeters);
                economyEvents.RaiseStatsRecalculated(_currentStats);
            }
        }

        public int GetLevel(string upgradeId)
        {
            return _saveData != null ? _saveData.GetUpgradeLevel(upgradeId) : 0;
        }

        public bool TryGetDisplayInfo(string upgradeId, out UpgradeDisplayInfo info)
        {
            info = default;
            if (upgradeCatalog == null || _saveData == null) return false;

            UpgradeDefinition def = upgradeCatalog.FindById(upgradeId);
            if (def == null) return false;

            int lvl = _saveData.GetUpgradeLevel(upgradeId);
            bool maxed = lvl >= def.maxLevel;
            int cost = maxed ? -1 : def.GetCostForLevel(lvl);

            info = new UpgradeDisplayInfo
            {
                Id = def.id,
                DisplayName = def.displayName,
                Category = def.category,
                StatType = def.statType,
                Icon = def.icon,
                Level = lvl,
                MaxLevel = def.maxLevel,
                NextCost = cost,
                IsMaxed = maxed,
                CanAfford = !maxed && _saveData.coins >= cost,
                PerLevelValue = def.perLevelValue,
                EffectLabelFormat = def.effectLabelFormat
            };
            return true;
        }

        public bool TryPurchaseUpgrade(string upgradeId)
        {
            if (upgradeCatalog == null || _saveData == null) return false;

            UpgradeDefinition def = upgradeCatalog.FindById(upgradeId);
            if (def == null) return false;

            int currentLevel = _saveData.GetUpgradeLevel(upgradeId);
            if (currentLevel >= def.maxLevel) return false;

            int cost = def.GetCostForLevel(currentLevel);
            if (_saveData.coins < cost) return false;

            _saveData.coins -= cost;
            int newLevel = currentLevel + 1;
            _saveData.SetUpgradeLevel(upgradeId, newLevel);

            RecalculateStats(notify: true);
            SaveNow();

            if (economyEvents != null)
            {
                economyEvents.RaiseCoinsChanged(_saveData.coins);
                economyEvents.RaiseUpgradePurchased(upgradeId, newLevel);
            }

            return true;
        }

        public bool TrySpendCoins(int amount)
        {
            if (_saveData == null || amount <= 0 || _saveData.coins < amount) return false;

            _saveData.coins -= amount;
            SaveNow();
            economyEvents?.RaiseCoinsChanged(_saveData.coins);
            return true;
        }

        public void AddCoins(int amount, bool saveImmediately = true)
        {
            if (_saveData == null || amount <= 0) return;

            _saveData.coins += amount;
            if (saveImmediately) SaveNow();
            economyEvents?.RaiseCoinsChanged(_saveData.coins);
        }

        public string GetCheapestUpgradeId()
        {
            if (upgradeCatalog == null || _saveData == null) return null;

            string bestId = null;
            int lowestCost = int.MaxValue;

            for (int i = 0; i < upgradeCatalog.Count; i++)
            {
                UpgradeDefinition def = upgradeCatalog.GetAt(i);
                int lvl = _saveData.GetUpgradeLevel(def.id);
                if (lvl >= def.maxLevel) continue;

                int cost = def.GetCostForLevel(lvl);
                if (cost < lowestCost)
                {
                    lowestCost = cost;
                    bestId = def.id;
                }
            }

            return bestId;
        }

        public void SaveNow()
        {
            _saveService?.Save(_saveData);
        }

        private void RecalculateStats(bool notify)
        {
            if (carConfig == null || chargeConfig == null || _saveData == null) return;

            int fuelLvl = _saveData.GetUpgradeLevel("fuel");
            int speedLvl = _saveData.GetUpgradeLevel("speed");
            int incomeLvl = _saveData.GetUpgradeLevel("income");
            int launchLvl = _saveData.GetUpgradeLevel("launch");
            int wingsLvl = _saveData.GetUpgradeLevel("wings");
            int tiresLvl = _saveData.GetUpgradeLevel("big_tires");
            int nitroLvl = _saveData.GetUpgradeLevel("nitro");

            UpgradeDefinition fuelDef = upgradeCatalog != null ? upgradeCatalog.FindById("fuel") : null;
            UpgradeDefinition speedDef = upgradeCatalog != null ? upgradeCatalog.FindById("speed") : null;
            UpgradeDefinition incomeDef = upgradeCatalog != null ? upgradeCatalog.FindById("income") : null;
            UpgradeDefinition launchDef = upgradeCatalog != null ? upgradeCatalog.FindById("launch") : null;
            UpgradeDefinition wingsDef = upgradeCatalog != null ? upgradeCatalog.FindById("wings") : null;
            UpgradeDefinition tiresDef = upgradeCatalog != null ? upgradeCatalog.FindById("big_tires") : null;
            UpgradeDefinition nitroDef = upgradeCatalog != null ? upgradeCatalog.FindById("nitro") : null;

            float fuelAdd = fuelDef != null ? fuelDef.perLevelValue * fuelLvl : 0.8f * fuelLvl;
            float speedMul = 1f + (speedDef != null ? speedDef.perLevelValue * speedLvl : 0.08f * speedLvl);
            float coinMul = 1f + (incomeDef != null ? incomeDef.perLevelValue * incomeLvl : 0.10f * incomeLvl);
            float greenAdd = launchDef != null ? launchDef.perLevelValue * launchLvl : 0.01f * launchLvl;
            float airGravRed = Mathf.Clamp(wingsDef != null ? wingsDef.perLevelValue * wingsLvl : 0.04f * wingsLvl, 0f, 0.40f);
            float bounceCoeff = tiresDef != null ? tiresDef.perLevelValue * tiresLvl : 0.05f * tiresLvl;
            float landingLossRed = tiresDef != null ? tiresDef.secondaryPerLevelValue * tiresLvl : 0.04f * tiresLvl;

            int nitroCharges = 0;
            float nitroDuration = 0f;
            if (nitroLvl > 0)
            {
                int perExtra = nitroDef != null ? Mathf.Max(1, nitroDef.levelsPerExtraCharge) : 3;
                float durBase = nitroDef != null ? nitroDef.baseValue : 1.5f;
                float durPerLvl = nitroDef != null ? nitroDef.perLevelValue : 0.15f;
                nitroCharges = 1 + (nitroLvl / perExtra);
                nitroDuration = durBase + durPerLvl * nitroLvl;
            }

            _currentStats = new PlayerStats
            {
                MaxSpeed = carConfig.BaseMaxSpeed * speedMul,
                FuelSeconds = carConfig.BaseFuelSeconds + fuelAdd,
                Acceleration = carConfig.Acceleration,
                CoastDecel = carConfig.CoastDecel,
                SteerSensitivity = carConfig.SteerSensitivity,
                AirSteerMultiplier = carConfig.AirSteerMultiplier,
                CoinMultiplier = coinMul,
                LaunchGreenMin = chargeConfig.GreenZoneMin,
                LaunchGreenWidth = Mathf.Min(chargeConfig.GreenZoneBaseWidth + greenAdd, chargeConfig.GreenZoneMaxWidth),
                AirGravityReduction = airGravRed,
                BounceCoefficient = bounceCoeff,
                LandingSpeedLossReduction = landingLossRed,
                NitroMaxCharges = nitroCharges,
                NitroDuration = nitroDuration,
                WingsLevel = wingsLvl,
                BigTiresLevel = tiresLvl,
                NitroLevel = nitroLvl
            };

            if (notify && economyEvents != null)
            {
                economyEvents.RaiseStatsRecalculated(_currentStats);
            }
        }

        private void HandleUpgradeBuyRequested(string upgradeId)
        {
            TryPurchaseUpgrade(upgradeId);
        }

        private void HandleSoundToggleChanged(bool enabled)
        {
            if (_saveData == null) return;
            _saveData.soundEnabled = enabled;
            SaveNow();
        }

        private void HandleHapticsToggleChanged(bool enabled)
        {
            if (_saveData == null) return;
            _saveData.hapticsEnabled = enabled;
            SaveNow();
        }
    }
}
