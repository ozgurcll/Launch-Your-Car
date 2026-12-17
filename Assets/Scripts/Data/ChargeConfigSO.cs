using System;
using UnityEngine;
using LaunchYourCar.Core;

namespace LaunchYourCar.Data
{
    [Serializable]
    public struct ChargeTierDefinition
    {
        public LaunchTier tier;
        [Range(0, 3)] public int segmentsFilled;
        [Range(0f, 1f)] public float minQuality;
        [Min(0.1f)] public float speedMultiplier;
        [Min(1f)] public float coinMultiplier;
        public string badgeText;
        public Color color;
    }

    [CreateAssetMenu(fileName = "ChargeConfig", menuName = "LaunchYourCar/Config/Charge Config")]
    public class ChargeConfigSO : ScriptableObject
    {
        [Header("Timing & Needle (GDD v1.0 §3.1 — Charge Gauge v3.0)")]
        [SerializeField, Min(0.5f)] private float durationSeconds = 3.75f;
        [SerializeField, Min(0.5f)] private float targetGreenSeconds = 2.40f;
        [SerializeField] private bool decayWhenOutsideGreen;
        [SerializeField, Min(0.05f)] private float needleRiseRate = 0.55f;
        [SerializeField, Min(0.05f)] private float needleFallRate = 0.80f;

        [Header("Gauge v3.0 Layout")]
        [SerializeField] private Vector2 needlePivot = new Vector2(0.5f, 0.16f);
        [SerializeField] private float[] segmentAnglesDeg = { 22f, 0f, -22f };

        [Header("Green Zone")]
        [SerializeField, Range(0f, 0.9f)] private float greenZoneMin = 0.55f;
        [SerializeField, Range(0.05f, 0.5f)] private float greenZoneBaseWidth = 0.20f;
        [SerializeField, Range(0.05f, 0.5f)] private float greenZoneMaxWidth = 0.35f;

        [Header("Economy & Tutorial")]
        [SerializeField] private bool appliesCoinMultToMilestones;
        [SerializeField, Min(0)] private int hintRunCount = 3;

        [Header("Launch Tiers (ordered ascending by minQuality)")]
        [SerializeField] private ChargeTierDefinition[] tiers =
        {
            new ChargeTierDefinition
            {
                tier = LaunchTier.Weak,
                segmentsFilled = 0,
                minQuality = 0.000f,
                speedMultiplier = 0.85f,
                coinMultiplier = 1.00f,
                badgeText = "x1.0",
                color = Color.white
            },
            new ChargeTierDefinition
            {
                tier = LaunchTier.Good,
                segmentsFilled = 1,
                minQuality = 0.333f,
                speedMultiplier = 1.00f,
                coinMultiplier = 1.25f,
                badgeText = "x1.25",
                color = new Color(0.224f, 0.827f, 0.325f, 1f) // #39D353
            },
            new ChargeTierDefinition
            {
                tier = LaunchTier.Great,
                segmentsFilled = 2,
                minQuality = 0.666f,
                speedMultiplier = 1.15f,
                coinMultiplier = 1.50f,
                badgeText = "x1.5",
                color = new Color(1.000f, 0.839f, 0.000f, 1f) // #FFD600
            },
            new ChargeTierDefinition
            {
                tier = LaunchTier.Perfect,
                segmentsFilled = 3,
                minQuality = 1.000f,
                speedMultiplier = 1.30f,
                coinMultiplier = 2.00f,
                badgeText = "x2.0!",
                color = new Color(1.000f, 0.541f, 0.118f, 1f) // #FF8A1E
            }
        };

        public float DurationSeconds => durationSeconds;
        public float TargetGreenSeconds => targetGreenSeconds > 0.01f ? targetGreenSeconds : 2.40f;
        public bool DecayWhenOutsideGreen => decayWhenOutsideGreen;
        public float NeedleRiseRate => needleRiseRate;
        public float NeedleFallRate => needleFallRate;
        public Vector2 NeedlePivot => needlePivot;
        public float[] SegmentAnglesDeg => segmentAnglesDeg;
        public float GreenZoneMin => greenZoneMin;
        public float GreenZoneBaseWidth => greenZoneBaseWidth;
        public float GreenZoneMaxWidth => greenZoneMaxWidth;
        public bool AppliesCoinMultToMilestones => appliesCoinMultToMilestones;
        public int HintRunCount => hintRunCount;

        public LaunchOutcome EvaluateByGreenTime(float greenSeconds)
        {
            float fill01 = Mathf.Clamp01(greenSeconds / TargetGreenSeconds);
            return EvaluateOutcome(fill01);
        }

        public LaunchOutcome EvaluateOutcome(float quality01)
        {
            float clamped = Mathf.Clamp01(quality01);
            ChargeTierDefinition selected = tiers != null && tiers.Length > 0
                ? tiers[0]
                : new ChargeTierDefinition
                {
                    tier = LaunchTier.Weak,
                    segmentsFilled = 0,
                    minQuality = 0f,
                    speedMultiplier = 0.85f,
                    coinMultiplier = 1.00f,
                    badgeText = "x1.0",
                    color = Color.white
                };

            if (tiers != null)
            {
                for (int i = 0; i < tiers.Length; i++)
                {
                    if (clamped >= tiers[i].minQuality - 0.0001f)
                    {
                        selected = tiers[i];
                    }
                }
            }

            float coinMult = selected.coinMultiplier >= 1f ? selected.coinMultiplier : 1f;
            return new LaunchOutcome
            {
                Tier = selected.tier,
                Quality01 = clamped,
                SpeedMultiplier = selected.speedMultiplier,
                CoinMultiplier = coinMult,
                SegmentsFilled = selected.segmentsFilled
            };
        }

        public ChargeTierDefinition GetTierDefinition(int segmentsFilled)
        {
            if (tiers != null && tiers.Length > 0)
            {
                for (int i = 0; i < tiers.Length; i++)
                {
                    if (tiers[i].segmentsFilled == segmentsFilled)
                    {
                        return tiers[i];
                    }
                }
                return tiers[Mathf.Clamp(segmentsFilled, 0, tiers.Length - 1)];
            }

            return new ChargeTierDefinition
            {
                tier = LaunchTier.Weak,
                segmentsFilled = 0,
                minQuality = 0f,
                speedMultiplier = 0.85f,
                coinMultiplier = 1f,
                badgeText = "x1.0",
                color = Color.white
            };
        }

        public void ApplyV3Defaults()
        {
            durationSeconds = 3.75f;
            targetGreenSeconds = 2.40f;
            decayWhenOutsideGreen = false;
            needleRiseRate = 0.55f;
            needleFallRate = 0.80f;
            needlePivot = new Vector2(0.5f, 0.16f);
            segmentAnglesDeg = new[] { 22f, 0f, -22f };
            greenZoneMin = 0.55f;
            greenZoneBaseWidth = 0.20f;
            greenZoneMaxWidth = 0.35f;
            appliesCoinMultToMilestones = false;
            hintRunCount = 3;
            tiers = new[]
            {
                new ChargeTierDefinition
                {
                    tier = LaunchTier.Weak,
                    segmentsFilled = 0,
                    minQuality = 0.000f,
                    speedMultiplier = 0.85f,
                    coinMultiplier = 1.00f,
                    badgeText = "x1.0",
                    color = Color.white
                },
                new ChargeTierDefinition
                {
                    tier = LaunchTier.Good,
                    segmentsFilled = 1,
                    minQuality = 0.333f,
                    speedMultiplier = 1.00f,
                    coinMultiplier = 1.25f,
                    badgeText = "x1.25",
                    color = new Color(0.224f, 0.827f, 0.325f, 1f)
                },
                new ChargeTierDefinition
                {
                    tier = LaunchTier.Great,
                    segmentsFilled = 2,
                    minQuality = 0.666f,
                    speedMultiplier = 1.15f,
                    coinMultiplier = 1.50f,
                    badgeText = "x1.5",
                    color = new Color(1.000f, 0.839f, 0.000f, 1f)
                },
                new ChargeTierDefinition
                {
                    tier = LaunchTier.Perfect,
                    segmentsFilled = 3,
                    minQuality = 1.000f,
                    speedMultiplier = 1.30f,
                    coinMultiplier = 2.00f,
                    badgeText = "x2.0!",
                    color = new Color(1.000f, 0.541f, 0.118f, 1f)
                }
            };
        }
    }
}
