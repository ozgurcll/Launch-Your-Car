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
        [SerializeField] private VehicleCatalogSO vehicleCatalog;
        [SerializeField] private PrestigeConfigSO prestigeConfig;
        [SerializeField] private LocalizationTableSO localizationTable;

        [Header("Events")]
        [SerializeField] private EconomyEventsSO economyEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        private ISaveService _saveService;
        private SaveData _saveData;
        private PlayerStats _currentStats;

        public SaveData SaveData => _saveData;
        public PlayerStats CurrentStats => _currentStats;
        public UpgradeCatalogSO Catalog => upgradeCatalog;
        public VehicleCatalogSO VehicleCatalog => vehicleCatalog;
        public int Coins => _saveData != null ? _saveData.coins : 0;
        public int BestDistanceMeters => _saveData != null ? Mathf.Max(_saveData.allTimeBestDistanceMeters, _saveData.bestDistanceMeters) : 0;
        public string SelectedCarId => _saveData != null ? _saveData.selectedCarId : "starter_truck";

        public VehicleDefinition SelectedVehicle => vehicleCatalog != null
            ? vehicleCatalog.FindById(SelectedCarId)
            : null;

        private void Awake()
        {
            Initialize(new JsonSaveService());
        }

        public void Initialize(ISaveService saveService)
        {
            _saveService = saveService;
            _saveData = _saveService.Load();
            _saveData.EnsureInitialized();
            Localization.Initialize(localizationTable, Localization.ResolveLanguage(_saveData.languageCode, Application.systemLanguage));
            ApplyTargetFrameRate(_saveData.targetFrameRate);
            RecalculateStats(notify: false);
        }

        private void OnEnable()
        {
            if (uiRequests != null)
            {
                uiRequests.UpgradeBuyRequested += HandleUpgradeBuyRequested;
                uiRequests.VehicleBuyRequested += HandleVehicleBuyRequested;
                uiRequests.VehicleEquipRequested += HandleVehicleEquipRequested;
                uiRequests.VehicleTuneRequested += HandleVehicleTuneRequested;
                uiRequests.SoundToggleChanged += HandleSoundToggleChanged;
                uiRequests.HapticsToggleChanged += HandleHapticsToggleChanged;
                uiRequests.ScreenShakeStrengthChanged += HandleScreenShakeStrengthChanged;
                uiRequests.ReduceFlashingChanged += HandleReduceFlashingChanged;
                uiRequests.ReduceMotionChanged += HandleReduceMotionChanged;
                uiRequests.ColorblindModeChanged += HandleColorblindModeChanged;
                uiRequests.TargetFpsChanged += HandleTargetFpsChanged;
                uiRequests.LanguageChanged += HandleLanguageChanged;
            }
        }

        private void OnDisable()
        {
            if (uiRequests != null)
            {
                uiRequests.UpgradeBuyRequested -= HandleUpgradeBuyRequested;
                uiRequests.VehicleBuyRequested -= HandleVehicleBuyRequested;
                uiRequests.VehicleEquipRequested -= HandleVehicleEquipRequested;
                uiRequests.VehicleTuneRequested -= HandleVehicleTuneRequested;
                uiRequests.SoundToggleChanged -= HandleSoundToggleChanged;
                uiRequests.HapticsToggleChanged -= HandleHapticsToggleChanged;
                uiRequests.ScreenShakeStrengthChanged -= HandleScreenShakeStrengthChanged;
                uiRequests.ReduceFlashingChanged -= HandleReduceFlashingChanged;
                uiRequests.ReduceMotionChanged -= HandleReduceMotionChanged;
                uiRequests.ColorblindModeChanged -= HandleColorblindModeChanged;
                uiRequests.TargetFpsChanged -= HandleTargetFpsChanged;
                uiRequests.LanguageChanged -= HandleLanguageChanged;
            }
        }

        private void Start()
        {
            if (economyEvents != null)
            {
                economyEvents.RaiseCoinsChanged(_saveData.coins);
                economyEvents.RaiseBestDistanceChanged(_saveData.bestDistanceMeters);
                economyEvents.RaiseStatsRecalculated(_currentStats);
                economyEvents.RaiseVehicleEquipped(_saveData.selectedCarId);
            }
        }

        public int GetLevel(string upgradeId)
        {
            return _saveData != null ? _saveData.GetUpgradeLevel(upgradeId) : 0;
        }

        public VehicleUnlockState GetVehicleState(string carId)
        {
            if (_saveData == null || vehicleCatalog == null) return VehicleUnlockState.Locked;
            VehicleDefinition def = vehicleCatalog.FindById(carId);
            if (def == null) return VehicleUnlockState.Locked;

            if (_saveData.selectedCarId == carId && _saveData.IsCarOwned(carId)) return VehicleUnlockState.Equipped;
            if (_saveData.IsCarOwned(carId)) return VehicleUnlockState.Owned;
            int best = Mathf.Max(_saveData.allTimeBestDistanceMeters, _saveData.bestDistanceMeters);
            if (_saveData.IsCarUnlockedNotified(carId) || best >= def.unlockDistanceMeters) return VehicleUnlockState.Unlocked;
            return VehicleUnlockState.Locked;
        }

        public bool HasAnyAffordableUnlockedVehicle()
        {
            if (_saveData == null || vehicleCatalog == null) return false;
            for (int i = 0; i < vehicleCatalog.Count; i++)
            {
                VehicleDefinition def = vehicleCatalog.GetAt(i);
                if (def == null) continue;
                if (GetVehicleState(def.id) == VehicleUnlockState.Unlocked && _saveData.coins >= def.unlockCost)
                {
                    return true;
                }
            }
            return false;
        }

        public VehicleDefinition CheckNewlyUnlockedVehicle(int bestDistanceMeters)
        {
            if (_saveData == null || vehicleCatalog == null) return null;

            VehicleDefinition newlyUnlocked = null;
            for (int i = 0; i < vehicleCatalog.Count; i++)
            {
                VehicleDefinition def = vehicleCatalog.GetAt(i);
                if (def == null || def.unlockDistanceMeters <= 0) continue;
                if (bestDistanceMeters >= def.unlockDistanceMeters && !_saveData.IsCarOwned(def.id))
                {
                    if (_saveData.TryMarkCarUnlocked(def.id))
                    {
                        newlyUnlocked = def;
                    }
                }
            }
            return newlyUnlocked;
        }

        public VehicleDefinition FindNextLockedVehicle(int bestDistanceMeters)
        {
            if (_saveData == null || vehicleCatalog == null) return null;

            VehicleDefinition next = null;
            for (int i = 0; i < vehicleCatalog.Count; i++)
            {
                VehicleDefinition def = vehicleCatalog.GetAt(i);
                if (def == null || def.unlockDistanceMeters <= bestDistanceMeters) continue;
                // Prestige tiers can unlock a car before its distance is reached.
                if (_saveData.IsCarOwned(def.id) || _saveData.IsCarUnlockedNotified(def.id)) continue;
                if (next == null || def.unlockDistanceMeters < next.unlockDistanceMeters)
                {
                    next = def;
                }
            }
            return next;
        }

        public bool TryPurchaseVehicle(string carId)
        {
            if (_saveData == null || vehicleCatalog == null) return false;
            VehicleDefinition def = vehicleCatalog.FindById(carId);
            if (def == null) return false;

            if (GetVehicleState(carId) != VehicleUnlockState.Unlocked) return false;
            if (_saveData.coins < def.unlockCost) return false;

            _saveData.coins -= def.unlockCost;
            _saveData.TryOwnCar(carId);
            _saveData.selectedCarId = carId;

            RecalculateStats(notify: true);
            SaveNow();

            economyEvents?.RaiseCoinsChanged(_saveData.coins);
            economyEvents?.RaiseVehiclePurchased(carId);
            economyEvents?.RaiseVehicleEquipped(carId);
            return true;
        }

        public bool TryEquipVehicle(string carId)
        {
            if (_saveData == null || !_saveData.IsCarOwned(carId)) return false;
            if (_saveData.selectedCarId == carId) return true;

            _saveData.selectedCarId = carId;
            RecalculateStats(notify: true);
            SaveNow();

            economyEvents?.RaiseVehicleEquipped(carId);
            return true;
        }

        public bool TryTuneVehicle(string carId)
        {
            if (_saveData == null || vehicleCatalog == null || !vehicleCatalog.CarTuneEnabled) return false;
            if (!_saveData.IsCarOwned(carId)) return false;

            VehicleDefinition def = vehicleCatalog.FindById(carId);
            if (def == null) return false;

            int currentTune = _saveData.GetCarTuneLevel(carId);
            int cost = vehicleCatalog.GetTuneCost(def, currentTune);
            if (cost < 0 || _saveData.coins < cost) return false;

            _saveData.coins -= cost;
            int nextTune = currentTune + 1;
            _saveData.SetCarTuneLevel(carId, nextTune);

            RecalculateStats(notify: true);
            SaveNow();

            economyEvents?.RaiseCoinsChanged(_saveData.coins);
            economyEvents?.RaiseVehicleTuned(carId, nextTune);
            return true;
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

        public void RecalculateAndNotify()
        {
            RecalculateStats(notify: true);
        }

        private void RecalculateStats(bool notify)
        {
            if (carConfig == null || chargeConfig == null || _saveData == null) return;

            // Legacy flat upgrades (kept compatible while transitioning to Hex Skill Tree)
            int fuelLvl = _saveData.GetUpgradeLevel("fuel");
            int speedLvl = _saveData.GetUpgradeLevel("speed");
            int incomeLvl = _saveData.GetUpgradeLevel("income");
            int launchLvl = _saveData.GetUpgradeLevel("launch");
            int wingsLvl = _saveData.GetUpgradeLevel("wings");
            int tiresLvl = _saveData.GetUpgradeLevel("big_tires");
            int nitroLvl = _saveData.GetUpgradeLevel("nitro");

            // Hex Skill Tree node levels (25 normal nodes)
            int nEcoCoins      = _saveData.GetSkillNodeLevel("eco_coins");
            int nEcoSuper      = _saveData.GetSkillNodeLevel("eco_super_coins");
            int nEcoAir        = _saveData.GetSkillNodeLevel("eco_air_coins");
            int nEcoMagnet     = _saveData.GetSkillNodeLevel("eco_magnet");
            int nEcoMega       = _saveData.GetSkillNodeLevel("eco_mega_coins");
            int nEcoJackpot    = _saveData.GetSkillNodeLevel("eco_jackpot");

            int nSpdTop        = _saveData.GetSkillNodeLevel("spd_top");
            int nSpdFuel       = _saveData.GetSkillNodeLevel("spd_fuel");
            int nSpdNitro      = _saveData.GetSkillNodeLevel("spd_nitro");
            int nSpdMegaLaunch = _saveData.GetSkillNodeLevel("spd_mega_launch");
            int nSpdRoll       = _saveData.GetSkillNodeLevel("spd_roll");
            int nSpdMegaRoll   = _saveData.GetSkillNodeLevel("spd_mega_roll");
            int nSpdUltraLnch  = _saveData.GetSkillNodeLevel("spd_ultra_launch");
            int nSpdMegaRamps  = _saveData.GetSkillNodeLevel("spd_mega_ramps");

            int nAirWings      = _saveData.GetSkillNodeLevel("air_wings");
            int nAirTires      = _saveData.GetSkillNodeLevel("air_tires");
            int nAirSuperGlide = _saveData.GetSkillNodeLevel("air_super_glide");
            int nAirTrampoline = _saveData.GetSkillNodeLevel("air_trampoline");
            int nAirMegaGlide  = _saveData.GetSkillNodeLevel("air_mega_glide");
            int nAirSpace      = _saveData.GetSkillNodeLevel("air_space_grav");
            int nAirSuperSpace = _saveData.GetSkillNodeLevel("air_super_space");

            int nSmPower       = _saveData.GetSkillNodeLevel("sm_power");
            int nSmCoinBreak   = _saveData.GetSkillNodeLevel("sm_coin_break");
            int nSmSuperSmash  = _saveData.GetSkillNodeLevel("sm_super_smash");
            int nSmJuggernaut  = _saveData.GetSkillNodeLevel("sm_juggernaut");

            // Permanent Prestige Core Perks (PP)
            int ppSpeedLvl     = _saveData.GetPermanentPerkLevel("pp_perm_speed");
            int ppFuelLvl      = _saveData.GetPermanentPerkLevel("pp_perm_fuel");
            float prestigeCoinMul = prestigeConfig != null ? prestigeConfig.GetCoinMultiplier(_saveData.prestigeLevel) : 1f;

            UpgradeDefinition fuelDef = upgradeCatalog != null ? upgradeCatalog.FindById("fuel") : null;
            UpgradeDefinition speedDef = upgradeCatalog != null ? upgradeCatalog.FindById("speed") : null;
            UpgradeDefinition incomeDef = upgradeCatalog != null ? upgradeCatalog.FindById("income") : null;
            UpgradeDefinition launchDef = upgradeCatalog != null ? upgradeCatalog.FindById("launch") : null;
            UpgradeDefinition wingsDef = upgradeCatalog != null ? upgradeCatalog.FindById("wings") : null;
            UpgradeDefinition tiresDef = upgradeCatalog != null ? upgradeCatalog.FindById("big_tires") : null;
            UpgradeDefinition nitroDef = upgradeCatalog != null ? upgradeCatalog.FindById("nitro") : null;

            VehicleDefinition car = SelectedVehicle;
            int tuneLvl = car != null ? _saveData.GetCarTuneLevel(car.id) : 1;
            float tuneStatMul = vehicleCatalog != null ? vehicleCatalog.GetTuneStatMultiplier(tuneLvl) : 1f;
            float tunePerkMul = vehicleCatalog != null ? vehicleCatalog.GetTunePerkMultiplier(tuneLvl) : 1f;

            float carSpeedMul = (car != null ? car.speedMult : 1f) * tuneStatMul;
            float carFuelBonus = (car != null ? car.fuelBonusSeconds : 0f) * tuneStatMul;
            float carSteerMul = car != null ? car.steerMult : 1f;
            float carAirGravBonus = car != null ? car.airGravityBonus : 0f;
            float carBounceBonus = car != null ? car.bounceBonus : 0f;
            float carLandingLossMul = car != null ? car.landingLossMult : 1f;
            float carObstacleLossMul = car != null ? car.obstacleLossMult : 1f;
            float carCoinBonus = car != null ? car.coinBonus : 0f;
            int carExtraNitro = car != null ? car.extraNitroCharges : 0;

            float fuelAdd = (fuelDef != null ? fuelDef.perLevelValue : 0.65f) * fuelLvl + (1.0f * nSpdFuel) + (0.60f * ppFuelLvl);
            float speedMul = (1f + (speedDef != null ? speedDef.perLevelValue : 0.07f) * speedLvl + 0.09f * nSpdTop + 0.05f * ppSpeedLvl) * carSpeedMul;

            float megaCoinFactor = Mathf.Pow(1.15f, nEcoMega);
            float coinMul = (1f + (incomeDef != null ? incomeDef.perLevelValue : 0.10f) * incomeLvl + 0.12f * nEcoCoins)
                            * (1f + carCoinBonus) * megaCoinFactor * prestigeCoinMul;

            float greenAdd = (launchDef != null ? launchDef.perLevelValue : 0.01f) * launchLvl + 0.02f * nSpdMegaLaunch;
            float baseGreenWidth = Mathf.Min(chargeConfig.GreenZoneBaseWidth + greenAdd, chargeConfig.GreenZoneMaxWidth);
            if (car != null && car.perkType == VehiclePerkType.FluxCapacitor)
            {
                baseGreenWidth = Mathf.Min(0.45f, baseGreenWidth * (1f + car.perkParamA * tunePerkMul));
            }

            // Safe physics cap: min 0.30x air gravity => max 0.70 reduction (Skill Tree Spec §6).
            float totalAirGravRed = (wingsDef != null ? wingsDef.perLevelValue : 0.04f) * wingsLvl
                                  + 0.05f * nAirWings
                                  + 0.04f * nAirSuperGlide
                                  + 0.10f * nAirSpace
                                  + 0.10f * nAirSuperSpace
                                  + carAirGravBonus;
            float airGravRed = Mathf.Clamp(totalAirGravRed, 0f, 0.70f);

            int effectiveWingsLvl = wingsLvl + nAirWings;
            int effectiveTiresLvl = tiresLvl + nAirTires;
            int effectiveNitroLvl = nitroLvl + nSpdNitro;

            float bounceCoeff = Mathf.Clamp(
                (tiresDef != null ? tiresDef.perLevelValue : 0.05f) * tiresLvl + 0.08f * nAirTires + 0.05f * nAirTrampoline + carBounceBonus,
                0f, 0.85f);
            float landingLossRed = Mathf.Clamp(
                (tiresDef != null ? tiresDef.secondaryPerLevelValue : 0.04f) * tiresLvl + 0.06f * nAirTires + 0.10f * nAirTrampoline,
                0f, 0.85f);

            int nitroCharges = carExtraNitro + (nSpdMegaRoll >= 3 ? 1 : 0);
            float nitroDuration = 0f;
            if (effectiveNitroLvl > 0 || nitroCharges > 0)
            {
                int perExtra = nitroDef != null ? Mathf.Max(1, nitroDef.levelsPerExtraCharge) : 3;
                float durBase = nitroDef != null ? nitroDef.baseValue : 1.5f;
                float durPerLvl = nitroDef != null ? nitroDef.perLevelValue : 0.15f;
                if (nitroLvl > 0) nitroCharges += 1 + ((nitroLvl - 1) / perExtra);
                else if (nSpdNitro > 0) nitroCharges += 1;

                nitroDuration = durBase + durPerLvl * nitroLvl + 0.35f * nSpdNitro;
            }

            float rollRed = Mathf.Clamp(0.07f * nSpdRoll + 0.08f * nSpdMegaRoll, 0f, 0.68f);
            float smashRed = Mathf.Clamp(0.08f * nSmPower, 0f, 0.90f);
            float heavyRed = Mathf.Clamp(0.12f * nSmSuperSmash, 0f, 0.90f);

            float carMagnet = (car != null && car.perkType == VehiclePerkType.SweetMagnet) ? car.perkParamA * tunePerkMul : 0f;
            float totalMagnetRadius = carMagnet + 1.0f * nEcoMagnet;

            _currentStats = new PlayerStats
            {
                CarId = car != null ? car.id : "starter_truck",
                CarTuneLevel = tuneLvl,
                MaxSpeed = carConfig.BaseMaxSpeed * speedMul,
                FuelSeconds = carConfig.BaseFuelSeconds + carFuelBonus + fuelAdd,
                Acceleration = carConfig.Acceleration,
                CoastDecel = Mathf.Max(1.40f, carConfig.CoastDecel * (1f - rollRed)),
                SteerSensitivity = carConfig.SteerSensitivity * carSteerMul,
                AirSteerMultiplier = carConfig.AirSteerMultiplier,
                CoinMultiplier = coinMul,
                LaunchGreenMin = chargeConfig.GreenZoneMin,
                LaunchGreenWidth = baseGreenWidth,
                AirGravityReduction = airGravRed,
                BounceCoefficient = bounceCoeff,
                LandingSpeedLossReduction = landingLossRed,
                LandingLossMultiplier = carLandingLossMul,
                ObstacleLossMultiplier = carObstacleLossMul,
                NitroMaxCharges = nitroCharges,
                NitroDuration = nitroDuration,
                WingsLevel = effectiveWingsLvl,
                BigTiresLevel = effectiveTiresLvl,
                NitroLevel = effectiveNitroLvl,
                WingsVisualTier = wingsDef != null ? wingsDef.GetVisualTier(effectiveWingsLvl) : (effectiveWingsLvl > 0 ? 1 : 0),
                BigTiresVisualTier = tiresDef != null ? tiresDef.GetVisualTier(effectiveTiresLvl) : (effectiveTiresLvl > 0 ? 1 : 0),
                NitroVisualTier = nitroDef != null ? nitroDef.GetVisualTier(effectiveNitroLvl) : (effectiveNitroLvl > 0 ? 1 : 0),
                RollAngleDeg = car != null ? car.rollAngleDeg : 9f,
                LandingSquash = car != null ? car.landingSquash : 0.9f,
                PerkType = car != null ? car.perkType : VehiclePerkType.None,
                PerkParamA = (car != null ? car.perkParamA : 0f) * tunePerkMul,
                PerkParamB = (car != null ? car.perkParamB : 0f) * tunePerkMul,

                PrestigeLevel = _saveData.prestigeLevel,
                PrestigeCoinMultiplier = prestigeCoinMul,
                PickupCoinMultiplier = 1f + 0.20f * nEcoSuper,
                StuntCoinMultiplier = 1f + 0.25f * nEcoAir,
                MagnetRadius = totalMagnetRadius,
                LaunchPowerBonus = 0.08f * nSpdMegaLaunch,
                RollFrictionReduction = rollRed,
                ExtraLaunchBoostSeconds = 0.60f * nSpdUltraLnch,
                RampBoostMultiplier = 1f + 0.20f * nSpdMegaRamps + 0.15f * nAirMegaGlide,
                AirFuelSaveFactor = Mathf.Clamp(0.35f * nAirSuperSpace, 0f, 0.70f),
                SmashReduction = smashRed,
                HeavyObstacleReduction = heavyRed,
                BreakCoinReward = 6 * nSmCoinBreak,
                SuperSmashKeepsCombo = nSmSuperSmash > 0,
                NitroCrushCoins = 25 * nSmJuggernaut,
                DistanceJackpotBonus = 0.40f * nEcoJackpot
            };

            if (notify && economyEvents != null)
            {
                economyEvents.RaiseStatsRecalculated(_currentStats);
            }
        }

        private void HandleUpgradeBuyRequested(string upgradeId) => TryPurchaseUpgrade(upgradeId);
        private void HandleVehicleBuyRequested(string carId) => TryPurchaseVehicle(carId);
        private void HandleVehicleEquipRequested(string carId) => TryEquipVehicle(carId);
        private void HandleVehicleTuneRequested(string carId) => TryTuneVehicle(carId);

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

        private void HandleScreenShakeStrengthChanged(float strength01)
        {
            if (_saveData == null) return;
            _saveData.screenShakeStrength = Mathf.Clamp01(strength01);
            SaveNow();
        }

        private void HandleReduceFlashingChanged(bool enabled)
        {
            if (_saveData == null) return;
            _saveData.reduceFlashing = enabled;
            SaveNow();
        }

        private void HandleReduceMotionChanged(bool enabled)
        {
            if (_saveData == null) return;
            _saveData.reduceMotion = enabled;
            SaveNow();
        }

        private void HandleColorblindModeChanged(bool enabled)
        {
            if (_saveData == null) return;
            _saveData.colorblindMode = enabled;
            SaveNow();
        }

        private void HandleTargetFpsChanged(int fps)
        {
            if (_saveData == null) return;
            int validFps = (fps == 30 || fps == 60 || fps == 120) ? fps : 60;
            _saveData.targetFrameRate = validFps;
            ApplyTargetFrameRate(validFps);
            SaveNow();
        }

        private void HandleLanguageChanged(GameLanguage language)
        {
            if (_saveData == null) return;
            _saveData.languageCode = Localization.GetCode(language);
            Localization.SetLanguage(language);
            SaveNow();
        }

        private static void ApplyTargetFrameRate(int fps)
        {
            int valid = (fps == 30 || fps == 60 || fps == 120) ? fps : 60;
            Application.targetFrameRate = valid;
        }
    }
}
