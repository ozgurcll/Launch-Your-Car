using System;

namespace LaunchYourCar.Core
{
    public enum GamePhase
    {
        Garage = 0,
        Charging = 1,
        Driving = 2,
        RollOut = 3,
        Results = 4
    }

    public enum LaunchTier
    {
        Weak = 0,
        Good = 1,
        Great = 2,
        Perfect = 3
    }

    public enum UpgradeCategory
    {
        Passive = 0,
        Equipment = 1
    }

    public enum UpgradeStatType
    {
        FuelSeconds = 0,
        MaxSpeed = 1,
        CoinMultiplier = 2,
        LaunchGreenWidth = 3,
        AirGravityReduction = 4,
        BounceAndLanding = 5,
        Nitro = 6
    }

    public enum WorldObjectCategory
    {
        Obstacle = 0,
        Ramp = 1,
        Booster = 2,
        Launcher = 3,
        Pickup = 4,
        StuntRing = 5
    }

    public enum ChunkDifficulty
    {
        Easy = 0,
        Mid = 1,
        Hard = 2
    }

    public enum ChunkType
    {
        ObstacleOnly = 0,
        StuntRamp = 1,
        BoostOrLaunch = 2
    }

    public enum VehiclePerkType
    {
        None = 0,
        Featherframe = 1,
        Supercharger = 2,
        HeavyBumper = 3,
        SweetMagnet = 4,
        TurboGrip = 5,
        MegaTank = 6,
        ArmoredChassis = 7,
        MegaBounce = 8,
        FluxCapacitor = 9,
        AfterburnerWings = 10
    }

    public enum VehicleUnlockState
    {
        Locked = 0,
        Unlocked = 1,
        Owned = 2,
        Equipped = 3
    }

    public enum StuntActionType
    {
        AirTime = 0,
        BigJump = 1,
        NearMiss = 2,
        BoostChain = 3,
        PerfectLanding = 4,
        StuntRing = 5
    }

    public enum MissionType
    {
        UseRampsSingleRun = 0,
        CollectCoinsTotal = 1,
        PerfectLaunchCount = 2,
        NearMissSingleRun = 3,
        AirTimeTotal = 4,
        CollectFuelTotal = 5,
        DriveUniqueCars = 6
    }

    public enum StuntRingContact
    {
        Miss = 0,
        Pass = 1,
        Hit = 2
    }

    public enum GameLanguage
    {
        English = 0,
        Turkish = 1
    }

    public enum LuckyRunBonusType
    {
        PickupCoins = 0,
        DistanceCoins = 1,
        StuntCoins = 2
    }

    public enum HapticTier
    {
        Selection = 0,
        Light = 1,
        Medium = 2,
        Heavy = 3,
        Success = 4
    }

    [Serializable]
    public struct LaunchOutcome
    {
        public LaunchTier Tier;
        public float Quality01;
        public float SpeedMultiplier;
        public float CoinMultiplier;
        public int SegmentsFilled;
    }

    [Serializable]
    public struct PlayerStats
    {
        public string CarId;
        public int CarTuneLevel;
        public float MaxSpeed;
        public float FuelSeconds;
        public float Acceleration;
        public float CoastDecel;
        public float SteerSensitivity;
        public float AirSteerMultiplier;
        public float CoinMultiplier;
        public float LaunchGreenMin;
        public float LaunchGreenWidth;
        public float AirGravityReduction;
        public float BounceCoefficient;
        public float LandingSpeedLossReduction;
        public float LandingLossMultiplier;
        public float ObstacleLossMultiplier;
        public int NitroMaxCharges;
        public float NitroDuration;
        public int WingsLevel;
        public int BigTiresLevel;
        public int NitroLevel;
        public int WingsVisualTier;
        public int BigTiresVisualTier;
        public int NitroVisualTier;
        public float RollAngleDeg;
        public float LandingSquash;
        public VehiclePerkType PerkType;
        public float PerkParamA;
        public float PerkParamB;

        // Skill Tree & Prestige (v1.0 Spec)
        public int PrestigeLevel;
        public float PrestigeCoinMultiplier;
        public float PickupCoinMultiplier;
        public float StuntCoinMultiplier;
        public float MagnetRadius;
        public float LaunchPowerBonus;
        public float RollFrictionReduction;
        public float ExtraLaunchBoostSeconds;
        public float RampBoostMultiplier;
        public float AirFuelSaveFactor;
        public float SmashReduction;
        public float HeavyObstacleReduction;
        public int BreakCoinReward;
        public bool SuperSmashKeepsCombo;
        public int NitroCrushCoins;
        public float DistanceJackpotBonus;
    }

    [Serializable]
    public struct RunResult
    {
        public int DistanceMeters;
        public int PreviousBestMeters;
        public int BestDistanceMeters;
        public bool IsNewBest;
        public LaunchTier LaunchTier;
        public float LaunchCoinMultiplier;
        public int DistanceCoins;
        public int PickupCoins;
        public int StuntCoins;
        public int MilestoneCoins;
        public int BonusCoins;
        public int TotalCoins;
        public int DoubleAdEligibleCoins;
        public string SuggestedUpgradeId;
        public string NewlyUnlockedCarId;
        public string NewlyUnlockedCarName;
        public int WelcomeBonusCoins;
        public int NextGoalMeters;
        public int NextGoalRemainingMeters;
        public int NextGoalRewardCoins;
        public string NextGoalCarName;
    }
}
