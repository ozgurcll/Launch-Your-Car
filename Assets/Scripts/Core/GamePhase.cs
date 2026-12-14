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
        Pickup = 4
    }

    public enum ChunkDifficulty
    {
        Easy = 0,
        Mid = 1,
        Hard = 2
    }

    [Serializable]
    public struct LaunchOutcome
    {
        public LaunchTier Tier;
        public float Quality01;
        public float SpeedMultiplier;
    }

    [Serializable]
    public struct PlayerStats
    {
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
        public int NitroMaxCharges;
        public float NitroDuration;
        public int WingsLevel;
        public int BigTiresLevel;
        public int NitroLevel;
    }

    [Serializable]
    public struct RunResult
    {
        public int DistanceMeters;
        public int PreviousBestMeters;
        public int BestDistanceMeters;
        public bool IsNewBest;
        public LaunchTier LaunchTier;
        public int DistanceCoins;
        public int PickupCoins;
        public int BonusCoins;
        public int TotalCoins;
        public string SuggestedUpgradeId;
    }
}
