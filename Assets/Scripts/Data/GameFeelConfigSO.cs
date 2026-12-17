using System;
using UnityEngine;
using LaunchYourCar.Core;

namespace LaunchYourCar.Data
{
    [Serializable]
    public struct GameFeelEventPreset
    {
        [Range(0f, 1f)] public float trauma;
        [Range(0f, 0.075f)] public float hitStopSec;
        [Range(0.05f, 1f)] public float hitStopScale;
        public float fovKick;
        public float fovKickSec;
        public HapticTier haptic;
    }

    [Serializable]
    public struct SkillTreeJuiceSettings
    {
        public float openFocusDurationSec;
        public float nodeStaggerSec;
        public float panInertiaSec;
        public float minZoom;
        public float maxZoom;
        public float selectedNodeScale;
        public float badgeHopIntervalSec;
        public float maxNodeShineIntervalSec;
        public float buyPressScale;
        public float buyPopScale;
        public float buyPopDurationSec;
        public float buyPipPitchStep;
        public float edgeUnlockFillSec;
        public float childWakePopScale;
        public float floatingTextDurationSec;
        public float lockRattleDeg;
        public float lockRattleSec;
        public float deniedShakePx;
        public float deniedShakeSec;
        public float prestigeHoldSec;
        public float prestigeLockBreakSequenceSec;

        public static SkillTreeJuiceSettings Default => new SkillTreeJuiceSettings
        {
            openFocusDurationSec = 0.28f,
            nodeStaggerSec = 0.02f,
            panInertiaSec = 0.22f,
            minZoom = 0.65f,
            maxZoom = 1.45f,
            selectedNodeScale = 1.08f,
            badgeHopIntervalSec = 2.5f,
            maxNodeShineIntervalSec = 4.0f,
            buyPressScale = 0.90f,
            buyPopScale = 1.28f,
            buyPopDurationSec = 0.18f,
            buyPipPitchStep = 0.06f,
            edgeUnlockFillSec = 0.28f,
            childWakePopScale = 1.15f,
            floatingTextDurationSec = 0.65f,
            lockRattleDeg = 8.0f,
            lockRattleSec = 0.22f,
            deniedShakePx = 10.0f,
            deniedShakeSec = 0.18f,
            prestigeHoldSec = 1.00f,
            prestigeLockBreakSequenceSec = 1.20f
        };
    }

    [CreateAssetMenu(fileName = "GameFeelConfig", menuName = "LaunchYourCar/Config/Game Feel Config")]
    public class GameFeelConfigSO : ScriptableObject
    {
        [Header("Accessibility Defaults (WCAG 2.2)")]
        [SerializeField, Range(0f, 1f)] private float defaultScreenShakeStrength = 1.0f;
        [SerializeField] private bool defaultReduceFlashing;
        [SerializeField, Min(1)] private int maxFlashesPerSecond = 3;

        [Header("Trauma² Camera Shake")]
        [SerializeField, Min(0.1f)] private float traumaDecayPerSec = 1.6f;
        [SerializeField, Min(1f)] private float traumaExponent = 2.0f;
        [SerializeField] private Vector2 maxOffsetMeters = new Vector2(0.35f, 0.25f);
        [SerializeField, Min(0f)] private float maxRollDegrees = 3.2f;
        [SerializeField, Min(1f)] private float frequencyHz = 18.0f;

        [Header("Camera Framing & Speed Sense")]
        [SerializeField] private float baseFov = 60.0f;
        [SerializeField] private float maxSpeedFov = 74.0f;
        [SerializeField] private float nitroFovBonus = 10.0f;
        [SerializeField] private float launchStationFovBonus = 14.0f;
        [SerializeField] private float speedLineStartSpeed = 42.0f;
        [SerializeField, Min(0.01f)] private float lateralFollowLagSec = 0.10f;
        [SerializeField, Min(0f)] private float chargeZoomInPerSec = 0.45f;
        [SerializeField, Min(0f)] private float launchKickbackLagSec = 0.12f;
        [SerializeField] private float bigRampSlowMoSec = 0.20f;
        [SerializeField, Range(0.2f, 1f)] private float bigRampSlowMoScale = 0.65f;
        [SerializeField] private float bigRampCamLift = 2.2f;

        [Header("Hit-Stop Guardrails")]
        [SerializeField, Range(0.01f, 0.08f)] private float maxHitStopDurationSec = 0.075f;
        [SerializeField] private bool ignoreIfAlreadyActive = true;

        [Header("Event Presets (GameFeel Spec §4)")]
        [SerializeField] private GameFeelEventPreset chargeSeg1 = new GameFeelEventPreset { trauma = 0.08f, hitStopSec = 0f, hitStopScale = 1f, haptic = HapticTier.Light };
        [SerializeField] private GameFeelEventPreset chargeSeg2 = new GameFeelEventPreset { trauma = 0.14f, hitStopSec = 0f, hitStopScale = 1f, haptic = HapticTier.Medium };
        [SerializeField] private GameFeelEventPreset chargeSeg3 = new GameFeelEventPreset { trauma = 0.24f, hitStopSec = 0f, hitStopScale = 1f, haptic = HapticTier.Success };
        [SerializeField] private GameFeelEventPreset launchPerfect = new GameFeelEventPreset { trauma = 0.58f, hitStopSec = 0.050f, hitStopScale = 0.15f, fovKick = 12.0f, fovKickSec = 0.35f, haptic = HapticTier.Success };
        [SerializeField] private GameFeelEventPreset launchGreat = new GameFeelEventPreset { trauma = 0.34f, hitStopSec = 0f, hitStopScale = 1f, fovKick = 8.0f, fovKickSec = 0.30f, haptic = HapticTier.Medium };
        [SerializeField] private GameFeelEventPreset launchGood = new GameFeelEventPreset { trauma = 0.15f, hitStopSec = 0f, hitStopScale = 1f, fovKick = 4.0f, fovKickSec = 0.25f, haptic = HapticTier.Light };
        [SerializeField] private GameFeelEventPreset rampBig = new GameFeelEventPreset { trauma = 0.30f, hitStopSec = 0f, hitStopScale = 1f, haptic = HapticTier.Medium };
        [SerializeField] private GameFeelEventPreset landingHard = new GameFeelEventPreset { trauma = 0.40f, hitStopSec = 0f, hitStopScale = 1f, haptic = HapticTier.Medium };
        [SerializeField] private GameFeelEventPreset hitCone = new GameFeelEventPreset { trauma = 0.12f, hitStopSec = 0f, hitStopScale = 1f, haptic = HapticTier.Light };
        [SerializeField] private GameFeelEventPreset hitCrate = new GameFeelEventPreset { trauma = 0.32f, hitStopSec = 0.035f, hitStopScale = 0.15f, haptic = HapticTier.Medium };
        [SerializeField] private GameFeelEventPreset hitWallLow = new GameFeelEventPreset { trauma = 0.62f, hitStopSec = 0.055f, hitStopScale = 0.08f, haptic = HapticTier.Heavy };
        [SerializeField] private GameFeelEventPreset nearMiss = new GameFeelEventPreset { trauma = 0.06f, hitStopSec = 0f, hitStopScale = 1f, fovKick = 3.0f, fovKickSec = 0.08f, haptic = HapticTier.Light };
        [SerializeField] private GameFeelEventPreset nitroActivate = new GameFeelEventPreset { trauma = 0.35f, hitStopSec = 0f, hitStopScale = 1f, fovKick = 10.0f, fovKickSec = 0.30f, haptic = HapticTier.Medium };
        [SerializeField] private GameFeelEventPreset launchStation = new GameFeelEventPreset { trauma = 0.78f, hitStopSec = 0.060f, hitStopScale = 0.08f, fovKick = 14.0f, fovKickSec = 0.45f, haptic = HapticTier.Success };
        [SerializeField] private GameFeelEventPreset clutchSave = new GameFeelEventPreset { trauma = 0.30f, hitStopSec = 0f, hitStopScale = 1f, fovKick = 5.0f, fovKickSec = 0.25f, haptic = HapticTier.Success };

        [Header("Skill Tree & Prestige Juice (GameFeel Spec §3.7 & §4)")]
        [SerializeField] private SkillTreeJuiceSettings skillTreeJuice = SkillTreeJuiceSettings.Default;

        public float DefaultScreenShakeStrength => defaultScreenShakeStrength;
        public bool DefaultReduceFlashing => defaultReduceFlashing;
        public int MaxFlashesPerSecond => maxFlashesPerSecond;

        public float TraumaDecayPerSec => traumaDecayPerSec;
        public float TraumaExponent => traumaExponent;
        public Vector2 MaxOffsetMeters => maxOffsetMeters;
        public float MaxRollDegrees => maxRollDegrees;
        public float FrequencyHz => frequencyHz;

        public float BaseFov => baseFov;
        public float MaxSpeedFov => maxSpeedFov;
        public float NitroFovBonus => nitroFovBonus;
        public float LaunchStationFovBonus => launchStationFovBonus;
        public float SpeedLineStartSpeed => speedLineStartSpeed;
        public float LateralFollowLagSec => lateralFollowLagSec;
        public float ChargeZoomInPerSec => chargeZoomInPerSec;
        public float LaunchKickbackLagSec => launchKickbackLagSec;
        public float BigRampSlowMoSec => bigRampSlowMoSec;
        public float BigRampSlowMoScale => bigRampSlowMoScale;
        public float BigRampCamLift => bigRampCamLift;

        public float MaxHitStopDurationSec => maxHitStopDurationSec;
        public bool IgnoreIfAlreadyActive => ignoreIfAlreadyActive;

        public GameFeelEventPreset ChargeSeg1 => chargeSeg1;
        public GameFeelEventPreset ChargeSeg2 => chargeSeg2;
        public GameFeelEventPreset ChargeSeg3 => chargeSeg3;
        public GameFeelEventPreset LaunchPerfect => launchPerfect;
        public GameFeelEventPreset LaunchGreat => launchGreat;
        public GameFeelEventPreset LaunchGood => launchGood;
        public GameFeelEventPreset RampBig => rampBig;
        public GameFeelEventPreset LandingHard => landingHard;
        public GameFeelEventPreset HitCone => hitCone;
        public GameFeelEventPreset HitCrate => hitCrate;
        public GameFeelEventPreset HitWallLow => hitWallLow;
        public GameFeelEventPreset NearMiss => nearMiss;
        public GameFeelEventPreset NitroActivate => nitroActivate;
        public GameFeelEventPreset LaunchStation => launchStation;
        public GameFeelEventPreset ClutchSave => clutchSave;
        public SkillTreeJuiceSettings SkillTreeJuice => skillTreeJuice;
    }
}
