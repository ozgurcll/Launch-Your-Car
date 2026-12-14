using System;
using UnityEngine;
using LaunchYourCar.Core;

namespace LaunchYourCar.Data
{
    [Serializable]
    public struct ChargeTierDefinition
    {
        public LaunchTier tier;
        [Range(0f, 1f)] public float minQuality;
        [Min(0.1f)] public float speedMultiplier;
    }

    [CreateAssetMenu(fileName = "ChargeConfig", menuName = "LaunchYourCar/Config/Charge Config")]
    public class ChargeConfigSO : ScriptableObject
    {
        [Header("Timing & Needle (GDD §2.1)")]
        [SerializeField, Min(0.5f)] private float durationSeconds = 3.75f;
        [SerializeField, Min(0.05f)] private float needleRiseRate = 0.55f;
        [SerializeField, Min(0.05f)] private float needleFallRate = 0.80f;

        [Header("Green Zone")]
        [SerializeField, Range(0f, 0.9f)] private float greenZoneMin = 0.55f;
        [SerializeField, Range(0.05f, 0.5f)] private float greenZoneBaseWidth = 0.20f;
        [SerializeField, Range(0.05f, 0.5f)] private float greenZoneMaxWidth = 0.35f;

        [Header("Tutorial")]
        [SerializeField, Min(0)] private int hintRunCount = 3;

        [Header("Launch Tiers (ordered ascending by minQuality)")]
        [SerializeField] private ChargeTierDefinition[] tiers =
        {
            new ChargeTierDefinition { tier = LaunchTier.Weak, minQuality = 0.00f, speedMultiplier = 0.85f },
            new ChargeTierDefinition { tier = LaunchTier.Good, minQuality = 0.25f, speedMultiplier = 1.00f },
            new ChargeTierDefinition { tier = LaunchTier.Great, minQuality = 0.60f, speedMultiplier = 1.15f },
            new ChargeTierDefinition { tier = LaunchTier.Perfect, minQuality = 0.90f, speedMultiplier = 1.30f }
        };

        public float DurationSeconds => durationSeconds;
        public float NeedleRiseRate => needleRiseRate;
        public float NeedleFallRate => needleFallRate;
        public float GreenZoneMin => greenZoneMin;
        public float GreenZoneBaseWidth => greenZoneBaseWidth;
        public float GreenZoneMaxWidth => greenZoneMaxWidth;
        public int HintRunCount => hintRunCount;

        public LaunchOutcome EvaluateOutcome(float quality01)
        {
            float clamped = Mathf.Clamp01(quality01);
            ChargeTierDefinition selected = tiers.Length > 0
                ? tiers[0]
                : new ChargeTierDefinition { tier = LaunchTier.Good, minQuality = 0f, speedMultiplier = 1f };

            for (int i = 0; i < tiers.Length; i++)
            {
                if (clamped >= tiers[i].minQuality)
                {
                    selected = tiers[i];
                }
            }

            return new LaunchOutcome
            {
                Tier = selected.tier,
                Quality01 = clamped,
                SpeedMultiplier = selected.speedMultiplier
            };
        }
    }
}
