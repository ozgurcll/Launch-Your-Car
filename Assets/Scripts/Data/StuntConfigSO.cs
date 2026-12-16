using System;
using UnityEngine;
using LaunchYourCar.Core;

namespace LaunchYourCar.Data
{
    [Serializable]
    public struct StuntActionReward
    {
        public StuntActionType actionType;
        public string popLabel;
        [Min(1)] public int baseCoins;
        [Min(0f)] public float multiplierGain;
    }

    [CreateAssetMenu(fileName = "StuntConfig", menuName = "LaunchYourCar/Config/Stunt Config")]
    public class StuntConfigSO : ScriptableObject
    {
        [Header("Combo Rules (GDD §3.3)")]
        [SerializeField, Min(0.5f)] private float decaySeconds = 3.5f;
        [SerializeField, Min(1f)] private float maxMultiplier = 2.5f;
        [SerializeField, Min(0.2f)] private float nearMissLateralThreshold = 1.1f;
        [SerializeField, Min(0.5f)] private float bigJumpAirSeconds = 2.0f;
        [SerializeField, Min(0.1f)] private float airTimeTickInterval = 0.5f;
        [SerializeField, Min(0.5f)] private float perfectLandingMaxVerticalSpeed = 7.5f;

        [Header("Actions")]
        [SerializeField] private StuntActionReward[] actions =
        {
            new StuntActionReward { actionType = StuntActionType.AirTime,        popLabel = "AIR TIME!",      baseCoins = 2,  multiplierGain = 0.10f },
            new StuntActionReward { actionType = StuntActionType.BigJump,        popLabel = "BIG AIR!",       baseCoins = 10, multiplierGain = 0.25f },
            new StuntActionReward { actionType = StuntActionType.NearMiss,       popLabel = "CLOSE!",         baseCoins = 6,  multiplierGain = 0.20f },
            new StuntActionReward { actionType = StuntActionType.BoostChain,     popLabel = "BOOST CHAIN!",   baseCoins = 8,  multiplierGain = 0.20f },
            new StuntActionReward { actionType = StuntActionType.PerfectLanding, popLabel = "CLEAN LANDING!", baseCoins = 5,  multiplierGain = 0.15f },
            new StuntActionReward { actionType = StuntActionType.StuntRing,      popLabel = "RING BONUS!",    baseCoins = 12, multiplierGain = 0.25f }
        };

        public float DecaySeconds => decaySeconds;
        public float MaxMultiplier => maxMultiplier;
        public float NearMissLateralThreshold => nearMissLateralThreshold;
        public float BigJumpAirSeconds => bigJumpAirSeconds;
        public float AirTimeTickInterval => airTimeTickInterval;
        public float PerfectLandingMaxVerticalSpeed => perfectLandingMaxVerticalSpeed;

        public bool TryGetReward(StuntActionType type, out StuntActionReward reward)
        {
            if (actions != null)
            {
                for (int i = 0; i < actions.Length; i++)
                {
                    if (actions[i].actionType == type)
                    {
                        reward = actions[i];
                        return true;
                    }
                }
            }
            reward = default;
            return false;
        }
    }
}
