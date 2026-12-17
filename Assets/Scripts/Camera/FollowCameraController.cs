using UnityEngine;
using LaunchYourCar.Core;
using LaunchYourCar.Data;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;
using LaunchYourCar.Vehicle;

namespace LaunchYourCar.Camera
{
    public class FollowCameraController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private CarController carController;
        [SerializeField] private UnityEngine.Camera targetCamera;
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private GameFeelConfigSO feelConfig;

        [Header("Events")]
        [SerializeField] private RunEventsSO runEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        [Header("Phase Offsets")]
        [SerializeField] private Vector3 garageOffset = new Vector3(4.8f, 4.2f, -9.2f);
        [SerializeField] private Vector3 garageLookOffset = new Vector3(0f, -0.35f, 1.5f);
        [SerializeField] private Vector3 garageShopOffset = new Vector3(5.6f, 3.6f, -10.8f);
        [SerializeField] private Vector3 garageShopLookOffset = new Vector3(0f, -2.65f, 0.2f);
        [SerializeField] private float garageShopFov = 54f;
        [SerializeField] private Vector3 chargeOffset = new Vector3(0f, 3.6f, -7.2f);
        [SerializeField] private Vector3 driveOffset = new Vector3(0f, 5.2f, -9.8f);
        [SerializeField] private Vector3 driveLookOffset = new Vector3(0f, 1.4f, 8f);

        [Header("Dynamic Speed & FOV")]
        [SerializeField] private float maxSpeedPullback = 3.2f;
        [SerializeField] private float followSmoothSpeed = 8f;
        [SerializeField] private float fovSmoothSpeed = 8f;
        [SerializeField] private float bigRampMinAngle = 24f;
        [SerializeField] private ParticleSystem speedLinesVfx;

        private GamePhase _phase = GamePhase.Garage;
        private bool _isPaused;
        private float _trauma;
        private float _shakeClock;
        private float _fovKickBonus;
        private float _fovKickTimer;
        private float _fovKickDuration = 0.25f;
        private float _chargeZoomDepth;
        private bool _isChargingHold;
        private float _launchKickbackTimer;
        private float _bigRampLiftTimer;
        private float _smoothedCarX;
        private float _garageOrbitAngle;
        private bool _isCarShopOpen;
        private Vector3 _smoothedLookTarget;
        private bool _hasLookTarget;
        private bool _snapNextFrame = true;

        private static readonly Color WallImpactFlashColor = new Color(0.95f, 0.12f, 0.12f, 0.32f);

        private void Awake()
        {
            if (targetCamera == null) targetCamera = GetComponent<UnityEngine.Camera>();
        }

        private void OnEnable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged += HandlePhaseChanged;
                runEvents.PauseStateChanged += HandlePauseChanged;
                runEvents.ChargeUpdated += HandleChargeUpdated;
                runEvents.ChargeSegmentFilled += HandleChargeSegmentFilled;
                runEvents.LaunchExecuted += HandleLaunchExecuted;
                runEvents.CameraShakeRequested += AddTrauma;
                runEvents.RampLaunched += HandleRampLaunched;
                runEvents.CarLanded += HandleCarLanded;
                runEvents.ObstacleHit += HandleObstacleHit;
                runEvents.BoostActivated += HandleBoostActivated;
                runEvents.NitroStateChanged += HandleNitroStateChanged;
                runEvents.NearMissOccurred += HandleNearMiss;
                runEvents.ClutchSaveTriggered += HandleClutchSave;
            }

            if (uiRequests != null)
            {
                uiRequests.CarShopOpenStateChanged += HandleCarShopOpenStateChanged;
            }
        }

        private void OnDisable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged -= HandlePhaseChanged;
                runEvents.PauseStateChanged -= HandlePauseChanged;
                runEvents.ChargeUpdated -= HandleChargeUpdated;
                runEvents.ChargeSegmentFilled -= HandleChargeSegmentFilled;
                runEvents.LaunchExecuted -= HandleLaunchExecuted;
                runEvents.CameraShakeRequested -= AddTrauma;
                runEvents.RampLaunched -= HandleRampLaunched;
                runEvents.CarLanded -= HandleCarLanded;
                runEvents.ObstacleHit -= HandleObstacleHit;
                runEvents.BoostActivated -= HandleBoostActivated;
                runEvents.NitroStateChanged -= HandleNitroStateChanged;
                runEvents.NearMissOccurred -= HandleNearMiss;
                runEvents.ClutchSaveTriggered -= HandleClutchSave;
            }

            if (uiRequests != null)
            {
                uiRequests.CarShopOpenStateChanged -= HandleCarShopOpenStateChanged;
            }
        }

        private void LateUpdate()
        {
            if (_isPaused || carController == null) return;

            float dt = Time.unscaledDeltaTime;
            Transform target = carController.transform;
            Vector3 targetPos = target.position;

            float baseFov = feelConfig != null ? feelConfig.BaseFov : 60f;
            float maxSpeedFov = feelConfig != null ? feelConfig.MaxSpeedFov : 74f;
            float nitroBonus = feelConfig != null ? feelConfig.NitroFovBonus : 10f;
            float latLag = feelConfig != null ? feelConfig.LateralFollowLagSec : 0.10f;

            Vector3 desiredPos;
            Vector3 lookTarget;
            float desiredFov = baseFov;

            if (_phase == GamePhase.Garage)
            {
                _garageOrbitAngle = Mathf.Sin(Time.unscaledTime * 0.45f) * 22f;
                Quaternion orbit = Quaternion.Euler(0f, _garageOrbitAngle, 0f);
                // When Car Shop panel is open, pitch down below the car so the vehicle sits cleanly in the upper showcase window.
                Vector3 activeOffset = _isCarShopOpen ? garageShopOffset : garageOffset;
                Vector3 activeLookOffset = _isCarShopOpen ? garageShopLookOffset : garageLookOffset;
                desiredPos = targetPos + orbit * activeOffset;
                lookTarget = targetPos + activeLookOffset;
                if (_isCarShopOpen) desiredFov = garageShopFov;
                SetSpeedLines(false);
            }
            else if (_phase == GamePhase.Charging)
            {
                float zoomRate = feelConfig != null ? feelConfig.ChargeZoomInPerSec : 0.45f;
                if (_isChargingHold)
                {
                    _chargeZoomDepth = Mathf.Min(1.8f, _chargeZoomDepth + zoomRate * dt);
                }
                else
                {
                    _chargeZoomDepth = Mathf.MoveTowards(_chargeZoomDepth, 0f, zoomRate * 1.4f * dt);
                }

                desiredPos = targetPos + chargeOffset + new Vector3(0f, -_chargeZoomDepth * 0.12f, _chargeZoomDepth);
                lookTarget = targetPos + new Vector3(0f, 1.3f, 4f);
                SetSpeedLines(false);
            }
            else
            {
                float speed = carController.ForwardSpeed;
                float speedFovT = Mathf.Clamp01((speed - 30f) / 60f);
                float speed01 = carController.NormalizedSpeed01;

                // Subtle 0.10s lateral lag makes lane changes read clearly on mobile portrait.
                float latAlpha = 1f - Mathf.Exp(-dt / Mathf.Max(0.01f, latLag));
                _smoothedCarX = _snapNextFrame ? targetPos.x : Mathf.Lerp(_smoothedCarX, targetPos.x, latAlpha);

                float airLift = Mathf.Min(carController.Altitude * 0.45f, 4f);
                if (_bigRampLiftTimer > 0f)
                {
                    _bigRampLiftTimer = Mathf.Max(0f, _bigRampLiftTimer - dt);
                    float rampLift = feelConfig != null ? feelConfig.BigRampCamLift : 2.2f;
                    airLift += rampLift * (_bigRampLiftTimer / 0.65f);
                }

                float pullback = speed01 * maxSpeedPullback + (carController.IsNitroActive ? 0.8f : 0f);
                float heightDip = speedFovT * 0.45f; // slightly lower camera height amplifies speed sensation

                desiredPos = new Vector3(
                    _smoothedCarX * 0.65f + driveOffset.x,
                    targetPos.y + driveOffset.y - heightDip + airLift,
                    targetPos.z + driveOffset.z - pullback);

                lookTarget = new Vector3(
                    _smoothedCarX * 0.8f + driveLookOffset.x,
                    targetPos.y + driveLookOffset.y,
                    targetPos.z + driveLookOffset.z);

                desiredFov = Mathf.Lerp(baseFov, maxSpeedFov, speedFovT);
                if (carController.IsNitroActive)
                {
                    desiredFov += nitroBonus;
                    _trauma = Mathf.Max(_trauma, 0.10f);
                }

                if (_fovKickTimer > 0f)
                {
                    _fovKickTimer = Mathf.Max(0f, _fovKickTimer - dt);
                    float ratio = _fovKickTimer / Mathf.Max(0.01f, _fovKickDuration);
                    desiredFov += _fovKickBonus * ratio;
                }

                desiredFov = Mathf.Min(desiredFov, 82f);

                float speedLineThreshold = feelConfig != null ? feelConfig.SpeedLineStartSpeed : 42f;
                SetSpeedLines(speed >= speedLineThreshold || carController.IsNitroActive);
            }

            // Compute Trauma^2 shake purely as visual offset + roll (never alters physics).
            ComputeShake(dt, out Vector3 shakeOffset, out float shakeRollDeg);

            if (_snapNextFrame)
            {
                _snapNextFrame = false;
                _smoothedCarX = targetPos.x;
                _smoothedLookTarget = lookTarget;
                _hasLookTarget = true;
                transform.position = desiredPos + shakeOffset;
                if (targetCamera != null) targetCamera.fieldOfView = desiredFov;
            }
            else if (_launchKickbackTimer > 0f)
            {
                // Elastic kickback: hold Z lag briefly right as car launches, then snap-catch up.
                _launchKickbackTimer = Mathf.Max(0f, _launchKickbackTimer - dt);
                Vector3 pos = transform.position;
                float xyLerp = 1f - Mathf.Exp(-followSmoothSpeed * dt);
                pos.x = Mathf.Lerp(pos.x, desiredPos.x, xyLerp);
                pos.y = Mathf.Lerp(pos.y, desiredPos.y, xyLerp);
                transform.position = pos + shakeOffset;
                _smoothedLookTarget = lookTarget;
                if (targetCamera != null)
                {
                    float fovLerp = 1f - Mathf.Exp(-fovSmoothSpeed * dt);
                    targetCamera.fieldOfView = Mathf.Lerp(targetCamera.fieldOfView, desiredFov, fovLerp);
                }
            }
            else
            {
                float lerpFactor = 1f - Mathf.Exp(-followSmoothSpeed * dt);
                transform.position = Vector3.Lerp(transform.position, desiredPos + shakeOffset, lerpFactor);
                if (_phase == GamePhase.Garage && _hasLookTarget)
                {
                    _smoothedLookTarget = Vector3.Lerp(_smoothedLookTarget, lookTarget, lerpFactor);
                }
                else
                {
                    _smoothedLookTarget = lookTarget;
                    _hasLookTarget = true;
                }
                if (targetCamera != null)
                {
                    float fovLerp = 1f - Mathf.Exp(-fovSmoothSpeed * dt);
                    targetCamera.fieldOfView = Mathf.Lerp(targetCamera.fieldOfView, desiredFov, fovLerp);
                }
            }

            transform.LookAt(_smoothedLookTarget);
            if (Mathf.Abs(shakeRollDeg) > 0.001f)
            {
                transform.Rotate(0f, 0f, shakeRollDeg, Space.Self);
            }
        }

        private void ComputeShake(float dt, out Vector3 offset, out float rollDeg)
        {
            if (_trauma <= 0.001f)
            {
                offset = Vector3.zero;
                rollDeg = 0f;
                return;
            }

            float userStrength = 1f;
            if (upgradeManager != null && upgradeManager.SaveData != null)
            {
                if (upgradeManager.SaveData.reduceMotion)
                {
                    _trauma = 0f;
                    offset = Vector3.zero;
                    rollDeg = 0f;
                    return;
                }
                userStrength = Mathf.Clamp01(upgradeManager.SaveData.screenShakeStrength);
            }

            float decay = feelConfig != null ? feelConfig.TraumaDecayPerSec : 1.6f;
            float exp = feelConfig != null ? feelConfig.TraumaExponent : 2.0f;
            Vector2 maxOff = feelConfig != null ? feelConfig.MaxOffsetMeters : new Vector2(0.35f, 0.25f);
            float maxRoll = feelConfig != null ? feelConfig.MaxRollDegrees : 3.2f;
            float freq = feelConfig != null ? feelConfig.FrequencyHz : 18f;

            float shake = Mathf.Pow(_trauma, exp) * userStrength;
            _shakeClock += dt * freq * Mathf.PI * 2f;

            // Summed sines at unrelated rates: smooth organic shake without random static buzz.
            offset = new Vector3(
                maxOff.x * shake * Mathf.Sin(_shakeClock * 0.31f),
                maxOff.y * shake * Mathf.Sin(_shakeClock * 0.47f),
                0f);
            rollDeg = maxRoll * shake * Mathf.Sin(_shakeClock * 0.23f);

            _trauma = Mathf.Max(0f, _trauma - decay * dt);
        }

        private void TriggerFovKick(float bonusDeg, float durationSec)
        {
            if (upgradeManager != null && upgradeManager.SaveData != null && upgradeManager.SaveData.reduceMotion) return;
            if (bonusDeg <= 0.01f || durationSec <= 0.01f) return;
            _fovKickBonus = Mathf.Max(_fovKickBonus, bonusDeg);
            _fovKickDuration = Mathf.Max(0.05f, durationSec);
            _fovKickTimer = _fovKickDuration;
        }

        private void SetSpeedLines(bool active)
        {
            if (speedLinesVfx == null) return;
            if (active)
            {
                if (!speedLinesVfx.isPlaying) speedLinesVfx.Play();
            }
            else if (speedLinesVfx.isPlaying)
            {
                speedLinesVfx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            bool wasInRun = _phase == GamePhase.Driving || _phase == GamePhase.RollOut || _phase == GamePhase.Results;
            _phase = phase;
            if (phase != GamePhase.Garage)
            {
                _isCarShopOpen = false;
            }
            if (phase == GamePhase.Garage || phase == GamePhase.Charging)
            {
                _fovKickTimer = 0f;
                _fovKickBonus = 0f;
                _trauma = 0f;
                _chargeZoomDepth = 0f;
                _isChargingHold = false;
                _launchKickbackTimer = 0f;
                _bigRampLiftTimer = 0f;
                if (wasInRun)
                {
                    _snapNextFrame = true;
                }
            }
        }

        private void HandlePauseChanged(bool paused) => _isPaused = paused;
        private void HandleCarShopOpenStateChanged(bool isOpen) => _isCarShopOpen = isOpen;

        private void HandleChargeUpdated(float _, float __, bool ___, bool inRed, bool holding)
        {
            _isChargingHold = holding;
            if (inRed && holding)
            {
                _trauma = Mathf.Max(_trauma, 0.08f);
            }
        }

        private void HandleChargeSegmentFilled(int segmentIndex, float _)
        {
            GameFeelEventPreset p = segmentIndex >= 3
                ? (feelConfig != null ? feelConfig.ChargeSeg3 : new GameFeelEventPreset { trauma = 0.24f, haptic = HapticTier.Success })
                : (segmentIndex == 2
                    ? (feelConfig != null ? feelConfig.ChargeSeg2 : new GameFeelEventPreset { trauma = 0.14f, haptic = HapticTier.Medium })
                    : (feelConfig != null ? feelConfig.ChargeSeg1 : new GameFeelEventPreset { trauma = 0.08f, haptic = HapticTier.Light }));

            AddTrauma(p.trauma);
            runEvents?.RaiseHapticRequested(p.haptic);
        }

        private void HandleLaunchExecuted(LaunchOutcome outcome)
        {
            _launchKickbackTimer = feelConfig != null ? feelConfig.LaunchKickbackLagSec : 0.12f;

            GameFeelEventPreset p = outcome.Tier == LaunchTier.Perfect
                ? (feelConfig != null ? feelConfig.LaunchPerfect : new GameFeelEventPreset { trauma = 0.58f, hitStopSec = 0.05f, hitStopScale = 0.15f, fovKick = 12f, fovKickSec = 0.35f, haptic = HapticTier.Success })
                : (outcome.Tier == LaunchTier.Great
                    ? (feelConfig != null ? feelConfig.LaunchGreat : new GameFeelEventPreset { trauma = 0.34f, fovKick = 8f, fovKickSec = 0.30f, haptic = HapticTier.Medium })
                    : (feelConfig != null ? feelConfig.LaunchGood : new GameFeelEventPreset { trauma = 0.15f, fovKick = 4f, fovKickSec = 0.25f, haptic = HapticTier.Light }));

            AddTrauma(p.trauma);
            TriggerFovKick(p.fovKick, p.fovKickSec);
            if (p.hitStopSec > 0.001f)
            {
                runEvents?.RaiseHitStopRequested(p.hitStopScale, p.hitStopSec);
            }
            runEvents?.RaiseHapticRequested(p.haptic);
        }

        private void HandleRampLaunched(float angleDegrees, float _)
        {
            if (angleDegrees >= bigRampMinAngle && !_isPaused)
            {
                float smScale = feelConfig != null ? feelConfig.BigRampSlowMoScale : 0.65f;
                float smDur = feelConfig != null ? feelConfig.BigRampSlowMoSec : 0.20f;
                runEvents?.RaiseSlowMoRequested(smScale, smDur);
                _bigRampLiftTimer = 0.65f;

                GameFeelEventPreset p = feelConfig != null ? feelConfig.RampBig : new GameFeelEventPreset { trauma = 0.30f, haptic = HapticTier.Medium };
                AddTrauma(p.trauma);
                runEvents?.RaiseHapticRequested(p.haptic);
            }
            else
            {
                AddTrauma(0.14f);
                runEvents?.RaiseHapticRequested(HapticTier.Light);
            }
        }

        private void HandleCarLanded(float impactSpeed)
        {
            // GameFeel Spec §2 & §3.3: NEVER use hit-stop on landing; scale trauma proportionally to impact.
            if (impactSpeed < 2.5f) return;
            float t = Mathf.Clamp01((impactSpeed - 2.5f) / 14f);
            AddTrauma(Mathf.Lerp(0.18f, 0.44f, t));
            runEvents?.RaiseHapticRequested(t > 0.55f ? HapticTier.Medium : HapticTier.Light);
        }

        private void HandleObstacleHit(string objectId)
        {
            if (string.IsNullOrEmpty(objectId)) return;

            GameFeelEventPreset p;
            bool isHeavyWall = objectId == "wall_low" || objectId.Contains("barrier") || objectId.Contains("wall");
            bool isLightCone = objectId == "cone" || objectId.Contains("sign") || objectId.Contains("cactus") || objectId.Contains("slalom");

            if (isHeavyWall)
            {
                p = feelConfig != null ? feelConfig.HitWallLow : new GameFeelEventPreset { trauma = 0.62f, hitStopSec = 0.055f, hitStopScale = 0.08f, haptic = HapticTier.Heavy };
                runEvents?.RaiseScreenFlashRequested(WallImpactFlashColor, 0.20f);
            }
            else if (isLightCone)
            {
                p = feelConfig != null ? feelConfig.HitCone : new GameFeelEventPreset { trauma = 0.12f, haptic = HapticTier.Light };
            }
            else
            {
                p = feelConfig != null ? feelConfig.HitCrate : new GameFeelEventPreset { trauma = 0.32f, hitStopSec = 0.035f, hitStopScale = 0.15f, haptic = HapticTier.Medium };
            }

            AddTrauma(p.trauma);
            if (p.hitStopSec > 0.001f)
            {
                runEvents?.RaiseHitStopRequested(p.hitStopScale, p.hitStopSec);
            }
            runEvents?.RaiseHapticRequested(p.haptic);
        }

        private void HandleBoostActivated(bool isLaunchStation)
        {
            if (isLaunchStation)
            {
                GameFeelEventPreset p = feelConfig != null ? feelConfig.LaunchStation : new GameFeelEventPreset { trauma = 0.78f, hitStopSec = 0.060f, hitStopScale = 0.08f, fovKick = 14f, fovKickSec = 0.45f, haptic = HapticTier.Success };
                AddTrauma(p.trauma);
                TriggerFovKick(p.fovKick, p.fovKickSec);
                if (p.hitStopSec > 0.001f) runEvents?.RaiseHitStopRequested(p.hitStopScale, p.hitStopSec);
                runEvents?.RaiseHapticRequested(p.haptic);
            }
            else
            {
                AddTrauma(0.20f);
                TriggerFovKick(6f, 0.25f);
                runEvents?.RaiseHapticRequested(HapticTier.Light);
            }
        }

        private void HandleNitroStateChanged(int _, int __, bool isActive)
        {
            if (!isActive) return;
            GameFeelEventPreset p = feelConfig != null ? feelConfig.NitroActivate : new GameFeelEventPreset { trauma = 0.35f, fovKick = 10f, fovKickSec = 0.30f, haptic = HapticTier.Medium };
            AddTrauma(p.trauma);
            TriggerFovKick(p.fovKick, p.fovKickSec);
            runEvents?.RaiseHapticRequested(p.haptic);
        }

        private void HandleNearMiss()
        {
            GameFeelEventPreset p = feelConfig != null ? feelConfig.NearMiss : new GameFeelEventPreset { trauma = 0.06f, fovKick = 3f, fovKickSec = 0.08f, haptic = HapticTier.Light };
            AddTrauma(p.trauma);
            TriggerFovKick(p.fovKick, p.fovKickSec);
            runEvents?.RaiseHapticRequested(p.haptic);
        }

        private void HandleClutchSave()
        {
            GameFeelEventPreset p = feelConfig != null ? feelConfig.ClutchSave : new GameFeelEventPreset { trauma = 0.30f, fovKick = 5f, fovKickSec = 0.25f, haptic = HapticTier.Success };
            AddTrauma(p.trauma);
            TriggerFovKick(p.fovKick, p.fovKickSec);
            runEvents?.RaiseHapticRequested(p.haptic);
        }

        private void AddTrauma(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }
    }
}
