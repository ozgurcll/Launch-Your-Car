using UnityEngine;
using LaunchYourCar.Core;
using LaunchYourCar.Data;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;
using LaunchYourCar.Input;
using LaunchYourCar.Services;

namespace LaunchYourCar.Vehicle
{
    [RequireComponent(typeof(Rigidbody))]
    public class CarController : MonoBehaviour, ICarInteractableReceiver
    {
        [Header("Configs")]
        [SerializeField] private CarConfigSO carConfig;
        [SerializeField] private EconomyConfigSO economyConfig;

        [Header("Dependencies")]
        [SerializeField] private GameStateMachine stateMachine;
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private GameplayInputReader inputReader;
        [SerializeField] private MonoBehaviour rewardedAdServiceComponent;

        [Header("Events")]
        [SerializeField] private RunEventsSO runEvents;
        [SerializeField] private EconomyEventsSO economyEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        [Header("Physics Tuning")]
        [SerializeField, Min(1f)] private float baseGravity = 26f;
        [SerializeField, Min(0.2f)] private float launchBoostDuration = 2.0f;
        [SerializeField, Min(0.1f)] private float groundY = 0f;
        [SerializeField] private Vector3 startPosition = Vector3.zero;

        private Rigidbody _rb;
        private IRewardedAdService _adService;
        private PlayerStats _stats;
        private GamePhase _phase;

        private float _forwardSpeed;
        private float _verticalVelocity;
        private float _lateralVelocity;
        private float _fuelRemaining;
        private float _maxFuel;
        private float _zoneFrictionMultiplier = 1f;

        private float _launchSpeedMult = 1f;
        private float _launchBoostTimer;

        private int _nitroCharges;
        private float _nitroTimer;
        private int _nitroRefillsUsed;

        private float _padBoostTimer;
        private float _padBoostSpeedMult = 1f;
        private bool _padBoostConsumesFuel = true;

        private int _adRevivesUsed;
        private bool _adOfferVisible;
        private bool _refillOfferVisible;
        private bool _adRequestInFlight;

        private float _lowSpeedTimer;
        private int _lastPublishedDistance = -1;
        private float _lastPublishedFuel01 = -1f;
        private float _steerCached;
        private bool _isGrounded = true;

        public float ForwardSpeed => _forwardSpeed;
        public float VerticalVelocity => _verticalVelocity;
        public float LateralVelocity => _lateralVelocity;
        public float NormalizedSpeed01 => _stats.MaxSpeed > 0.01f ? Mathf.Clamp01(_forwardSpeed / _stats.MaxSpeed) : 0f;
        public float Altitude => Mathf.Max(0f, transform.position.y - groundY);
        public bool IsGrounded => _isGrounded;
        public bool IsNitroActive => _nitroTimer > 0f;
        public bool IsBoosting => _nitroTimer > 0f || _padBoostTimer > 0f;
        public float SteerValue => _steerCached;
        public PlayerStats ActiveStats => _stats;
        public int CurrentDistanceMeters => Mathf.Max(0, _lastPublishedDistance);
        public float NormalizedFuel01 => _maxFuel > 0.01f ? Mathf.Clamp01(_fuelRemaining / _maxFuel) : 0f;
        public float FuelRemainingSeconds => _fuelRemaining;
        public int NitroCharges => _nitroCharges;
        public int NitroMaxCharges => _stats.NitroMaxCharges;
        public bool IsNitroRefillVisible => _refillOfferVisible;
        public int CurrentNitroRefillCost => economyConfig != null ? economyConfig.GetNitroRefillCost(_nitroRefillsUsed) : 0;
        public bool IsExtraFuelOfferVisible => _adOfferVisible;
        public float CurrentExtraFuelSeconds => economyConfig != null ? economyConfig.GetAdReviveFuelSeconds(_adRevivesUsed) : 0f;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            _adService = rewardedAdServiceComponent as IRewardedAdService;
            if (_adService == null)
            {
                _adService = GetComponent<IRewardedAdService>();
            }
        }

        private void OnEnable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged += HandlePhaseChanged;
                runEvents.LaunchExecuted += HandleLaunchExecuted;
            }

            if (economyEvents != null)
            {
                economyEvents.StatsRecalculated += HandleStatsRecalculated;
            }

            if (uiRequests != null)
            {
                uiRequests.NitroActivateRequested += TryActivateNitro;
                uiRequests.NitroRefillRequested += TryRefillNitro;
                uiRequests.ExtraFuelAdRequested += TryRequestExtraFuelAd;
            }

            if (inputReader != null)
            {
                inputReader.NitroGestureTriggered += TryActivateNitro;
            }
        }

        private void OnDisable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged -= HandlePhaseChanged;
                runEvents.LaunchExecuted -= HandleLaunchExecuted;
            }

            if (economyEvents != null)
            {
                economyEvents.StatsRecalculated -= HandleStatsRecalculated;
            }

            if (uiRequests != null)
            {
                uiRequests.NitroActivateRequested -= TryActivateNitro;
                uiRequests.NitroRefillRequested -= TryRefillNitro;
                uiRequests.ExtraFuelAdRequested -= TryRequestExtraFuelAd;
            }

            if (inputReader != null)
            {
                inputReader.NitroGestureTriggered -= TryActivateNitro;
            }
        }

        private void Start()
        {
            if (upgradeManager != null)
            {
                _stats = upgradeManager.CurrentStats;
            }
        }

        public void SetZoneFrictionMultiplier(float frictionMultiplier)
        {
            _zoneFrictionMultiplier = Mathf.Max(0.1f, frictionMultiplier);
        }

        private void Update()
        {
            if (_phase != GamePhase.Driving && _phase != GamePhase.RollOut)
            {
                _steerCached = 0f;
                return;
            }

            _steerCached = inputReader != null ? inputReader.SteerInput : 0f;
        }

        private void FixedUpdate()
        {
            if (_phase != GamePhase.Driving && _phase != GamePhase.RollOut) return;

            float dt = Time.fixedDeltaTime;
            UpdateTimers(dt);
            UpdateForwardAndFuel(dt);
            UpdatePositionAndVertical(dt);
            PublishDrivingTelemetry();
            CheckRunCompletion(dt);
        }

        private void UpdateTimers(float dt)
        {
            if (_launchBoostTimer > 0f)
            {
                _launchBoostTimer = Mathf.Max(0f, _launchBoostTimer - dt);
            }

            if (_nitroTimer > 0f)
            {
                _nitroTimer = Mathf.Max(0f, _nitroTimer - dt);
                float norm = _stats.NitroDuration > 0.01f ? _nitroTimer / _stats.NitroDuration : 0f;
                runEvents?.RaiseNitroCooldownUpdated(norm);

                if (_nitroTimer <= 0f)
                {
                    runEvents?.RaiseNitroStateChanged(_nitroCharges, _stats.NitroMaxCharges, false);
                    UpdateNitroRefillVisibility();
                }
            }

            if (_padBoostTimer > 0f)
            {
                _padBoostTimer = Mathf.Max(0f, _padBoostTimer - dt);
                if (_padBoostTimer <= 0f)
                {
                    _padBoostSpeedMult = 1f;
                    _padBoostConsumesFuel = true;
                }
            }
        }

        private void UpdateForwardAndFuel(float dt)
        {
            bool hasFreeBoost = _padBoostTimer > 0f && !_padBoostConsumesFuel;

            if (_phase == GamePhase.Driving && _fuelRemaining > 0f && !hasFreeBoost)
            {
                _fuelRemaining = Mathf.Max(0f, _fuelRemaining - dt);
                if (_fuelRemaining <= 0f)
                {
                    stateMachine?.EnterRollOut();
                }
            }

            float targetSpeed = _stats.MaxSpeed;
            float accel = _stats.Acceleration;

            if (_launchBoostTimer > 0f)
            {
                targetSpeed *= _launchSpeedMult;
            }

            if (_nitroTimer > 0f)
            {
                float nitroSpeedMul = carConfig != null ? carConfig.NitroSpeedMultiplier : 1.5f;
                float nitroAccelMul = carConfig != null ? carConfig.NitroAccelMultiplier : 2f;
                targetSpeed *= nitroSpeedMul;
                accel *= nitroAccelMul;
            }

            if (_padBoostTimer > 0f)
            {
                targetSpeed = Mathf.Max(targetSpeed, _stats.MaxSpeed * _padBoostSpeedMult);
                accel *= 1.8f;
            }

            bool powered = (_phase == GamePhase.Driving && _fuelRemaining > 0f) || _nitroTimer > 0f || _padBoostTimer > 0f;
            if (powered)
            {
                if (_forwardSpeed < targetSpeed)
                {
                    _forwardSpeed = Mathf.MoveTowards(_forwardSpeed, targetSpeed, accel * dt);
                }
                else
                {
                    // Bleed excess speed smoothly after boosts/ramps end.
                    _forwardSpeed = Mathf.MoveTowards(_forwardSpeed, targetSpeed, _stats.CoastDecel * 0.75f * dt);
                }
            }
            else
            {
                float decel = _stats.CoastDecel * (_isGrounded ? _zoneFrictionMultiplier : 0.25f);
                _forwardSpeed = Mathf.Max(0f, _forwardSpeed - decel * dt);
            }
        }

        private void UpdatePositionAndVertical(float dt)
        {
            Vector3 pos = _rb.position;

            float steerMult = _isGrounded ? 1f : _stats.AirSteerMultiplier;
            float lateralSpeed = (carConfig != null ? carConfig.LateralSpeed : 14f) * _stats.SteerSensitivity;
            float targetLatVel = _steerCached * lateralSpeed * steerMult;
            _lateralVelocity = Mathf.Lerp(_lateralVelocity, targetLatVel, Mathf.Clamp01(dt * 12f));

            float halfWidth = carConfig != null ? carConfig.RoadHalfWidth : 5.5f;
            pos.x = Mathf.Clamp(pos.x + _lateralVelocity * dt, -halfWidth, halfWidth);
            pos.z += _forwardSpeed * dt;

            if (!_isGrounded || _verticalVelocity > 0f)
            {
                // Wings reduce effective gravity while descending or gliding at speed.
                float gravMult = _verticalVelocity <= 0f ? (1f - _stats.AirGravityReduction) : 1f;
                _verticalVelocity -= baseGravity * gravMult * dt;
                pos.y += _verticalVelocity * dt;

                if (pos.y <= groundY)
                {
                    pos.y = groundY;
                    HandleLanding();
                }
                else
                {
                    _isGrounded = false;
                }
            }
            else
            {
                pos.y = groundY;
            }

            _rb.MovePosition(pos);
        }

        private void HandleLanding()
        {
            float impactSpeed = Mathf.Abs(_verticalVelocity);
            if (impactSpeed > 1.5f)
            {
                runEvents?.RaiseCarLanded(impactSpeed);
            }

            float hardThreshold = carConfig != null ? carConfig.HardLandingVelocityThreshold : 8f;

            if (impactSpeed >= hardThreshold)
            {
                float baseLoss = carConfig != null ? carConfig.BaseLandingSpeedLoss : 0.25f;
                float effectiveLoss = baseLoss * Mathf.Clamp01(1f - _stats.LandingSpeedLossReduction);
                _forwardSpeed *= (1f - effectiveLoss);
                runEvents?.RaiseCameraShakeRequested(Mathf.Clamp01(impactSpeed / 25f) * 0.45f);
            }

            if (_stats.BounceCoefficient > 0.01f && impactSpeed > 4.5f)
            {
                _verticalVelocity = impactSpeed * _stats.BounceCoefficient;
                _isGrounded = _verticalVelocity < 2.2f;
                if (_isGrounded) _verticalVelocity = 0f;
            }
            else
            {
                _verticalVelocity = 0f;
                _isGrounded = true;
            }
        }

        private void PublishDrivingTelemetry()
        {
            int distMeters = Mathf.Max(0, Mathf.FloorToInt(_rb.position.z - startPosition.z));
            if (distMeters != _lastPublishedDistance)
            {
                _lastPublishedDistance = distMeters;
                runEvents?.RaiseDistanceChanged(distMeters);
            }

            float fuel01 = _maxFuel > 0.01f ? Mathf.Clamp01(_fuelRemaining / _maxFuel) : 0f;
            if (Mathf.Abs(fuel01 - _lastPublishedFuel01) >= 0.005f || (fuel01 == 0f && _lastPublishedFuel01 > 0f))
            {
                _lastPublishedFuel01 = fuel01;
                runEvents?.RaiseFuelChanged(fuel01, _fuelRemaining);
            }

            UpdateExtraFuelOfferVisibility(fuel01);
        }

        private void CheckRunCompletion(float dt)
        {
            if (_adRequestInFlight) return;

            float stopSpeed = carConfig != null ? carConfig.StopSpeedThreshold : 2f;
            float stopDuration = carConfig != null ? carConfig.StopDurationSeconds : 1f;

            if (_fuelRemaining <= 0f && !IsBoosting && _forwardSpeed < stopSpeed && _isGrounded)
            {
                _lowSpeedTimer += dt;
                if (_lowSpeedTimer >= stopDuration)
                {
                    _lowSpeedTimer = 0f;
                    stateMachine?.CompleteRun();
                }
            }
            else
            {
                _lowSpeedTimer = 0f;
            }
        }

        private void ResetForRun()
        {
            if (upgradeManager != null)
            {
                _stats = upgradeManager.CurrentStats;
            }

            _forwardSpeed = 0f;
            _verticalVelocity = 0f;
            _lateralVelocity = 0f;
            _isGrounded = true;
            _steerCached = 0f;
            _zoneFrictionMultiplier = 1f;

            _maxFuel = Mathf.Max(0.5f, _stats.FuelSeconds);
            _fuelRemaining = _maxFuel;

            _launchSpeedMult = 1f;
            _launchBoostTimer = 0f;

            _nitroCharges = _stats.NitroMaxCharges;
            _nitroTimer = 0f;
            _nitroRefillsUsed = 0;

            _padBoostTimer = 0f;
            _padBoostSpeedMult = 1f;
            _padBoostConsumesFuel = true;

            _adRevivesUsed = 0;
            _adOfferVisible = false;
            _refillOfferVisible = false;
            _adRequestInFlight = false;
            _lowSpeedTimer = 0f;

            _lastPublishedDistance = 0;
            _lastPublishedFuel01 = 1f;

            _rb.position = startPosition;
            transform.position = startPosition;
            transform.rotation = Quaternion.identity;
            Physics.SyncTransforms();

            runEvents?.RaiseDistanceChanged(0);
            runEvents?.RaiseFuelChanged(1f, _fuelRemaining);
            runEvents?.RaiseNitroStateChanged(_nitroCharges, _stats.NitroMaxCharges, false);
            runEvents?.RaiseNitroCooldownUpdated(0f);
            runEvents?.RaiseNitroRefillAvailabilityChanged(false, 0);
            runEvents?.RaiseExtraFuelOfferChanged(false, 0f);
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            _phase = phase;
            if (phase == GamePhase.Garage || phase == GamePhase.Charging)
            {
                ResetForRun();
            }
        }

        private void HandleStatsRecalculated(PlayerStats stats)
        {
            _stats = stats;
        }

        private void HandleLaunchExecuted(LaunchOutcome outcome)
        {
            _launchSpeedMult = outcome.SpeedMultiplier;
            _launchBoostTimer = launchBoostDuration;
            _forwardSpeed = _stats.MaxSpeed * outcome.SpeedMultiplier * 0.65f;
            runEvents?.RaiseCameraShakeRequested(0.3f);
            UpdateNitroRefillVisibility();
        }

        private void TryActivateNitro()
        {
            if (_phase != GamePhase.Driving && _phase != GamePhase.RollOut) return;
            if (_nitroTimer > 0f || _nitroCharges <= 0 || _stats.NitroDuration <= 0f) return;

            _nitroCharges--;
            _nitroTimer = _stats.NitroDuration;
            runEvents?.RaiseNitroStateChanged(_nitroCharges, _stats.NitroMaxCharges, true);
            runEvents?.RaiseNitroCooldownUpdated(1f);
            runEvents?.RaiseCameraShakeRequested(0.35f);
            UpdateNitroRefillVisibility();
        }

        private void TryRefillNitro()
        {
            if (_phase != GamePhase.Driving && _phase != GamePhase.RollOut) return;
            if (_stats.NitroMaxCharges <= 0 || _nitroCharges > 0 || _nitroTimer > 0f) return;
            if (upgradeManager == null || economyConfig == null) return;

            int cost = economyConfig.GetNitroRefillCost(_nitroRefillsUsed);
            if (!upgradeManager.TrySpendCoins(cost))
            {
                economyEvents?.RaiseToastRequested($"Need {cost} coins");
                return;
            }

            _nitroRefillsUsed++;
            _nitroCharges = _stats.NitroMaxCharges;
            runEvents?.RaiseNitroStateChanged(_nitroCharges, _stats.NitroMaxCharges, false);
            UpdateNitroRefillVisibility();
        }

        private void TryRequestExtraFuelAd()
        {
            if (_adRequestInFlight || !_adOfferVisible || economyConfig == null) return;
            if (_phase != GamePhase.Driving && _phase != GamePhase.RollOut) return;

            if (_adService == null || !_adService.IsAdReady)
            {
                economyEvents?.RaiseToastRequested("No ad available");
                return;
            }

            _adRequestInFlight = true;
            stateMachine?.SetAdPaused(true);

            _adService.ShowRewardedAd(
                onCompleted: () =>
                {
                    if (this == null || !isActiveAndEnabled) return;
                    _adRequestInFlight = false;
                    stateMachine?.SetAdPaused(false);
                    if (_phase != GamePhase.Driving && _phase != GamePhase.RollOut) return;

                    float extraSec = economyConfig.GetAdReviveFuelSeconds(_adRevivesUsed);
                    _adRevivesUsed++;
                    AddFuelInternal(extraSec, allowOverfill: true);
                    economyEvents?.RaiseToastRequested($"+{extraSec:0.0}s FUEL!");
                    UpdateExtraFuelOfferVisibility(_maxFuel > 0.01f ? Mathf.Clamp01(_fuelRemaining / _maxFuel) : 0f);
                },
                onFailed: () =>
                {
                    if (this == null || !isActiveAndEnabled) return;
                    _adRequestInFlight = false;
                    stateMachine?.SetAdPaused(false);
                    economyEvents?.RaiseToastRequested("No ad available");
                });
        }

        private void UpdateNitroRefillVisibility()
        {
            bool shouldShow = (_phase == GamePhase.Driving || _phase == GamePhase.RollOut) &&
                              _stats.NitroMaxCharges > 0 &&
                              _nitroCharges <= 0 &&
                              _nitroTimer <= 0f &&
                              economyConfig != null;

            int cost = shouldShow ? economyConfig.GetNitroRefillCost(_nitroRefillsUsed) : 0;
            if (shouldShow != _refillOfferVisible || shouldShow)
            {
                _refillOfferVisible = shouldShow;
                runEvents?.RaiseNitroRefillAvailabilityChanged(shouldShow, cost);
            }
        }

        private void UpdateExtraFuelOfferVisibility(float fuel01)
        {
            if (economyConfig == null) return;

            AdReviveSettings cfg = economyConfig.AdRevive;
            bool underLimit = _adRevivesUsed < cfg.maxPerRun;
            bool lowFuel = fuel01 * 100f < cfg.showWhenFuelBelowPct && _fuelRemaining > 0f;
            bool rollingFast = _fuelRemaining <= 0f && _forwardSpeed > cfg.minSpeedToShow;
            bool shouldShow = underLimit && (lowFuel || rollingFast) &&
                              (_phase == GamePhase.Driving || _phase == GamePhase.RollOut);

            if (shouldShow != _adOfferVisible)
            {
                _adOfferVisible = shouldShow;
                float nextSeconds = shouldShow ? economyConfig.GetAdReviveFuelSeconds(_adRevivesUsed) : 0f;
                runEvents?.RaiseExtraFuelOfferChanged(shouldShow, nextSeconds);
            }
        }

        // --- ICarInteractableReceiver ---

        public void ApplyObstacleSlowdown(float speedLossPercent, string objectId = null)
        {
            float loss = Mathf.Clamp01(speedLossPercent * 0.01f);
            _forwardSpeed *= (1f - loss);
            runEvents?.RaiseCameraShakeRequested(Mathf.Clamp01(loss * 1.4f));
            runEvents?.RaiseObstacleHit(objectId);
        }

        public void ApplyRampLaunch(float angleDegrees, float speedMultiplier)
        {
            if (speedMultiplier > 1f)
            {
                _forwardSpeed *= speedMultiplier;
            }

            float rad = angleDegrees * Mathf.Deg2Rad;
            float launchVy = Mathf.Max(_forwardSpeed * Mathf.Sin(rad), 6f);
            _verticalVelocity = Mathf.Max(_verticalVelocity, launchVy);
            _isGrounded = false;

            runEvents?.RaiseRampLaunched(angleDegrees, speedMultiplier);
        }

        public void ApplyBoost(float speedMultiplier, float durationSeconds, bool consumesFuel)
        {
            _padBoostSpeedMult = Mathf.Max(_padBoostSpeedMult, speedMultiplier);
            _padBoostTimer = Mathf.Max(_padBoostTimer, durationSeconds);
            _padBoostConsumesFuel = _padBoostConsumesFuel && consumesFuel;
            _forwardSpeed = Mathf.Max(_forwardSpeed, _stats.MaxSpeed * speedMultiplier * 0.9f);
            runEvents?.RaiseCameraShakeRequested(0.25f);
            runEvents?.RaiseBoostActivated(false);
        }

        public void ApplyLaunchStation(float speedMultiplier, float durationSeconds, float launchAngleDegrees)
        {
            _padBoostSpeedMult = Mathf.Max(_padBoostSpeedMult, speedMultiplier);
            _padBoostTimer = Mathf.Max(_padBoostTimer, durationSeconds);
            _padBoostConsumesFuel = false;
            _forwardSpeed = Mathf.Max(_forwardSpeed, _stats.MaxSpeed * speedMultiplier * 0.9f);
            ApplyRampLaunch(launchAngleDegrees, 1f);
            runEvents?.RaiseCameraShakeRequested(0.55f);
            runEvents?.RaiseBoostActivated(true);
        }

        public void AddFuel(float seconds)
        {
            AddFuelInternal(seconds, allowOverfill: false);
        }

        private void AddFuelInternal(float seconds, bool allowOverfill)
        {
            if (seconds <= 0f) return;

            _fuelRemaining = allowOverfill
                ? _fuelRemaining + seconds
                : Mathf.Min(_maxFuel, _fuelRemaining + seconds);

            if (allowOverfill && _fuelRemaining > _maxFuel)
            {
                _maxFuel = _fuelRemaining;
            }

            // Prevent Roll-Out soft-lock when picking up fuel_can or ad fuel during coasting (QA K-2).
            if (_phase == GamePhase.RollOut && _fuelRemaining > 0f)
            {
                stateMachine?.ResumeDrivingFromRollOut();
            }

            _lastPublishedFuel01 = _maxFuel > 0.01f ? Mathf.Clamp01(_fuelRemaining / _maxFuel) : 0f;
            runEvents?.RaiseFuelChanged(_lastPublishedFuel01, _fuelRemaining);
            runEvents?.RaiseFuelPickedUp(seconds);
        }

        public void CollectCoin(int baseAmount)
        {
            if (baseAmount <= 0) return;
            runEvents?.RaiseCoinPickedUp(baseAmount);
        }
    }
}
