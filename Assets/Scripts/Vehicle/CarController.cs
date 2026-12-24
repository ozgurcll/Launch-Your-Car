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
        private const float SteerResponse = 12f;
        private const float SlipSteerResponse = 2.5f;
        private const float SidePushDamping = 4f;

        private float _lateralVelocity;
        private float _sidePushVelocity;
        private float _slipTimer;
        private float _fuelRemaining;
        private float _maxFuel;
        private float _zoneFrictionMultiplier = 1f;

        private float _launchSpeedMult = 1f;
        private float _launchBoostTimer;

        private int _nitroCharges;
        private float _nitroTimer;
        private float _nitroActiveDuration;
        private int _nitroRefillsUsed;
        private float _nitroRefillGraceTimer;

        private readonly Collider[] _magnetHitBuffer = new Collider[16];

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
            UpdateSweetMagnet(dt);
            PublishDrivingTelemetry();
            CheckRunCompletion(dt);
        }

        private void UpdateTimers(float dt)
        {
            if (_launchBoostTimer > 0f)
            {
                _launchBoostTimer = Mathf.Max(0f, _launchBoostTimer - dt);
            }

            if (_nitroRefillGraceTimer > 0f)
            {
                _nitroRefillGraceTimer = Mathf.Max(0f, _nitroRefillGraceTimer - dt);
                if (_nitroRefillGraceTimer <= 0f)
                {
                    UpdateNitroRefillVisibility();
                }
            }

            if (_nitroTimer > 0f)
            {
                _nitroTimer = Mathf.Max(0f, _nitroTimer - dt);
                float denom = _nitroActiveDuration > 0.01f ? _nitroActiveDuration : _stats.NitroDuration;
                float norm = denom > 0.01f ? _nitroTimer / denom : 0f;
                runEvents?.RaiseNitroCooldownUpdated(norm);

                if (_nitroTimer <= 0f)
                {
                    runEvents?.RaiseNitroStateChanged(_nitroCharges, _stats.NitroMaxCharges, false);
                    if (_nitroCharges <= 0 && economyConfig != null)
                    {
                        _nitroRefillGraceTimer = economyConfig.NitroRefillGracePeriodSeconds;
                    }
                    UpdateNitroRefillVisibility();
                }
            }

            if (_slipTimer > 0f)
            {
                _slipTimer = Mathf.Max(0f, _slipTimer - dt);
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
            // FluxCapacitor perk: zero fuel drain during Nitro (GDD v1.0 §4.2).
            bool hasFreeBoost = (_padBoostTimer > 0f && !_padBoostConsumesFuel) ||
                                (_nitroTimer > 0f && _stats.PerkType == VehiclePerkType.FluxCapacitor);

            if (_phase == GamePhase.Driving && _fuelRemaining > 0f && !hasFreeBoost)
            {
                // air_super_space reduces fuel drain while airborne (Skill Tree Spec §4.4).
                float fuelDrainMult = !_isGrounded ? (1f - _stats.AirFuelSaveFactor) : 1f;
                _fuelRemaining = Mathf.Max(0f, _fuelRemaining - dt * fuelDrainMult);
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
                // TurboGrip perk ignores desert/sand drag penalty (>1.0 friction) (GDD v1.0 §4.2).
                float effectiveFriction = _stats.PerkType == VehiclePerkType.TurboGrip
                    ? Mathf.Min(1f, _zoneFrictionMultiplier)
                    : _zoneFrictionMultiplier;
                float decel = _stats.CoastDecel * (_isGrounded ? effectiveFriction : 0.25f);
                _forwardSpeed = Mathf.Max(0f, _forwardSpeed - decel * dt);
            }
        }

        private void UpdatePositionAndVertical(float dt)
        {
            Vector3 pos = _rb.position;

            float steerMult = _isGrounded ? 1f : _stats.AirSteerMultiplier;
            float lateralSpeed = (carConfig != null ? carConfig.LateralSpeed : 14f) * _stats.SteerSensitivity;
            float targetLatVel = _steerCached * lateralSpeed * steerMult;
            // Oil slick: steering answers slowly while the slip lasts. A side push fades out on its own.
            float steerResponse = _slipTimer > 0f ? SlipSteerResponse : SteerResponse;
            _lateralVelocity = Mathf.Lerp(_lateralVelocity, targetLatVel, Mathf.Clamp01(dt * steerResponse));
            _sidePushVelocity = Mathf.Lerp(_sidePushVelocity, 0f, Mathf.Clamp01(dt * SidePushDamping));

            float halfWidth = carConfig != null ? carConfig.RoadHalfWidth : 5.5f;
            pos.x = Mathf.Clamp(pos.x + (_lateralVelocity + _sidePushVelocity) * dt, -halfWidth, halfWidth);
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
                float carLossMul = _stats.LandingLossMultiplier > 0.01f ? _stats.LandingLossMultiplier : 1f;
                float effectiveLoss = Mathf.Clamp(baseLoss * Mathf.Clamp01(1f - _stats.LandingSpeedLossReduction) * carLossMul, 0.05f, 0.9f);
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
            _sidePushVelocity = 0f;
            _slipTimer = 0f;
            _isGrounded = true;
            _steerCached = 0f;
            _zoneFrictionMultiplier = 1f;

            _maxFuel = Mathf.Max(0.5f, _stats.FuelSeconds);
            _fuelRemaining = _maxFuel;

            _launchSpeedMult = 1f;
            _launchBoostTimer = 0f;

            _nitroCharges = _stats.NitroMaxCharges;
            _nitroTimer = 0f;
            _nitroActiveDuration = 0f;
            _nitroRefillsUsed = 0;
            _nitroRefillGraceTimer = 0f;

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
            float launchMult = outcome.SpeedMultiplier;
            // Supercharger perk & spd_mega_launch: bonus launch speed on Great/Perfect.
            if (outcome.Tier == LaunchTier.Great || outcome.Tier == LaunchTier.Perfect)
            {
                float bonus = _stats.LaunchPowerBonus + (_stats.PerkType == VehiclePerkType.Supercharger ? _stats.PerkParamA : 0f);
                if (bonus > 0f) launchMult *= (1f + bonus);
            }

            if (upgradeManager != null && upgradeManager.SaveData != null)
            {
                upgradeManager.SaveData.TryRecordDrivenCar(_stats.CarId);
            }

            _launchSpeedMult = launchMult;
            _launchBoostTimer = launchBoostDuration + _stats.ExtraLaunchBoostSeconds;
            _forwardSpeed = _stats.MaxSpeed * launchMult * 0.65f;
            runEvents?.RaiseCameraShakeRequested(0.3f);
            UpdateNitroRefillVisibility();
        }

        private void TryActivateNitro()
        {
            if (_phase != GamePhase.Driving && _phase != GamePhase.RollOut) return;
            if (_nitroTimer > 0f || _nitroCharges <= 0 || _stats.NitroDuration <= 0f) return;

            _nitroCharges--;
            float dur = _stats.NitroDuration;
            // TurboGrip perk: +25% Nitro & Boost Pad duration (GDD v1.0 §4.2).
            if (_stats.PerkType == VehiclePerkType.TurboGrip)
            {
                dur *= (1f + _stats.PerkParamA);
            }

            _nitroActiveDuration = dur;
            _nitroTimer = dur;
            runEvents?.RaiseNitroStateChanged(_nitroCharges, _stats.NitroMaxCharges, true);
            runEvents?.RaiseNitroCooldownUpdated(1f);
            runEvents?.RaiseCameraShakeRequested(0.35f);
            UpdateNitroRefillVisibility();
        }

        private void TryRefillNitro()
        {
            if (_phase != GamePhase.Driving && _phase != GamePhase.RollOut) return;
            if (_stats.NitroMaxCharges <= 0 || _nitroCharges > 0 || _nitroTimer > 0f || _nitroRefillGraceTimer > 0f) return;
            if (upgradeManager == null || economyConfig == null) return;

            int cost = economyConfig.GetNitroRefillCost(_nitroRefillsUsed);
            if (!upgradeManager.TrySpendCoins(cost))
            {
                economyEvents?.RaiseToastRequested(Localization.Format("Need {0} coins", cost));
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
                economyEvents?.RaiseToastRequested(Localization.Get("No ad available"));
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
                    economyEvents?.RaiseToastRequested(Localization.Format("+{0:0.0}s FUEL!", extraSec));
                    UpdateExtraFuelOfferVisibility(_maxFuel > 0.01f ? Mathf.Clamp01(_fuelRemaining / _maxFuel) : 0f);
                },
                onFailed: () =>
                {
                    if (this == null || !isActiveAndEnabled) return;
                    _adRequestInFlight = false;
                    stateMachine?.SetAdPaused(false);
                    economyEvents?.RaiseToastRequested(Localization.Get("No ad available"));
                });
        }

        private void UpdateNitroRefillVisibility()
        {
            bool shouldShow = (_phase == GamePhase.Driving || _phase == GamePhase.RollOut) &&
                              _stats.NitroMaxCharges > 0 &&
                              _nitroCharges <= 0 &&
                              _nitroTimer <= 0f &&
                              _nitroRefillGraceTimer <= 0f &&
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

        // Coin Magnet (SweetMagnet perk + eco_magnet Skill Tree node): attracts ONLY coins — fuel_can strictly excluded.
        private void UpdateSweetMagnet(float dt)
        {
            float radius = _stats.MagnetRadius;
            if (radius <= 0.1f) return;

            int count = Physics.OverlapSphereNonAlloc(_rb.position, radius, _magnetHitBuffer, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                Collider col = _magnetHitBuffer[i];
                if (col == null) continue;
                World.WorldInteractable wi = col.GetComponentInParent<World.WorldInteractable>();
                if (wi != null && wi.ObjectId == "coin")
                {
                    Transform t = wi.transform;
                    t.position = Vector3.MoveTowards(t.position, _rb.position + Vector3.up * 0.8f, 28f * dt);
                }
            }
        }

        // --- ICarInteractableReceiver ---

        public void ApplyObstacleSlowdown(float speedLossPercent, string objectId = null)
        {
            // sm_juggernaut: while Nitro is active, crush all obstacles with 0% slowdown & bonus coins.
            // The stunt ring frame is not breakable: clipping it never pays smash coins.
            bool isBreakable = objectId != "stunt_ring";
            if (IsNitroActive && _stats.NitroCrushCoins > 0 && isBreakable)
            {
                runEvents?.RaiseCoinPickedUp(_stats.NitroCrushCoins);
                runEvents?.RaiseObstacleHit(objectId);
                return;
            }

            // sm_coin_break: bonus coins from smashing light/medium breakable obstacles.
            if (_stats.BreakCoinReward > 0 && isBreakable && objectId != "wall_low" && objectId != "jersey_barrier")
            {
                runEvents?.RaiseCoinPickedUp(_stats.BreakCoinReward);
            }

            // HeavyBumper (School Bus): light obstacles (cones & road signs) deal 0% slowdown.
            if (_stats.PerkType == VehiclePerkType.HeavyBumper &&
                (objectId == "cone" || objectId == "road_sign_warning" || objectId == "road_sign_arrow"))
            {
                runEvents?.RaiseObstacleHit(objectId);
                return;
            }

            float carLossMul = _stats.ObstacleLossMultiplier > 0.01f ? _stats.ObstacleLossMultiplier : 1f;
            bool isHeavy = objectId == "wall_low" || objectId == "jersey_barrier";
            float smashRed = Mathf.Clamp01(_stats.SmashReduction + (isHeavy ? _stats.HeavyObstacleReduction : 0f));
            float loss = Mathf.Clamp01(speedLossPercent * 0.01f * carLossMul * (1f - smashRed));
            _forwardSpeed *= (1f - loss);
            runEvents?.RaiseCameraShakeRequested(Mathf.Clamp01(loss * 1.4f));
            runEvents?.RaiseObstacleHit(objectId);
        }

        public void ApplySlip(float seconds)
        {
            // sm_juggernaut: obstacles crushed during Nitro have no effect on the car.
            if (seconds <= 0f || (IsNitroActive && _stats.NitroCrushCoins > 0)) return;

            _slipTimer = Mathf.Max(_slipTimer, seconds);
            runEvents?.RaiseStuntPopRequested("SLIPPERY!", 0);
        }

        public void ApplySidePush(float lateralSpeed)
        {
            if (IsNitroActive && _stats.NitroCrushCoins > 0) return;

            _sidePushVelocity = lateralSpeed;
        }

        public void ApplyRampLaunch(float angleDegrees, float speedMultiplier)
        {
            float rampSkillMul = _stats.RampBoostMultiplier > 0.01f ? _stats.RampBoostMultiplier : 1f;
            float effectiveMult = speedMultiplier * (1f + (rampSkillMul - 1f) * 0.35f);
            // MegaBounce (Monster Van): +15% ramp exit speed.
            if (_stats.PerkType == VehiclePerkType.MegaBounce)
            {
                effectiveMult *= (1f + _stats.PerkParamB);
            }

            if (effectiveMult > 1f)
            {
                _forwardSpeed *= effectiveMult;
            }

            // AfterburnerWings (Jet Racer): brief free boost burst on ramp exit.
            if (_stats.PerkType == VehiclePerkType.AfterburnerWings)
            {
                ApplyBoost(Mathf.Max(1.25f, _stats.PerkParamA), Mathf.Max(0.8f, _stats.PerkParamB), consumesFuel: false);
            }

            float rad = angleDegrees * Mathf.Deg2Rad;
            float launchVy = Mathf.Max(_forwardSpeed * Mathf.Sin(rad) * rampSkillMul, 6f);
            _verticalVelocity = Mathf.Max(_verticalVelocity, launchVy);
            _isGrounded = false;

            runEvents?.RaiseRampLaunched(angleDegrees, effectiveMult);
        }

        public void ApplyBoost(float speedMultiplier, float durationSeconds, bool consumesFuel)
        {
            float dur = durationSeconds;
            if (_stats.PerkType == VehiclePerkType.TurboGrip)
            {
                dur *= (1f + _stats.PerkParamA);
            }

            _padBoostSpeedMult = Mathf.Max(_padBoostSpeedMult, speedMultiplier);
            _padBoostTimer = Mathf.Max(_padBoostTimer, dur);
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
            // MegaTank (Fire Truck): +40% fuel from fuel_can pickups (GDD v1.0 §4.2).
            float amount = _stats.PerkType == VehiclePerkType.MegaTank
                ? seconds * (1f + _stats.PerkParamA)
                : seconds;
            AddFuelInternal(amount, allowOverfill: false);
        }

        private void AddFuelInternal(float seconds, bool allowOverfill)
        {
            if (seconds <= 0f) return;

            bool wasRollOut = _phase == GamePhase.RollOut;

            _fuelRemaining = allowOverfill
                ? _fuelRemaining + seconds
                : Mathf.Min(_maxFuel, _fuelRemaining + seconds);

            if (allowOverfill && _fuelRemaining > _maxFuel)
            {
                _maxFuel = _fuelRemaining;
            }

            // Prevent Roll-Out soft-lock when picking up fuel_can or ad fuel during coasting (QA K-2).
            if (wasRollOut && _fuelRemaining > 0f)
            {
                stateMachine?.ResumeDrivingFromRollOut();
                runEvents?.RaiseClutchSaveTriggered();

                // MegaTank perk: Clutch Save from Roll-Out grants free 2s boost (GDD v1.0 §4.2).
                if (_stats.PerkType == VehiclePerkType.MegaTank)
                {
                    ApplyBoost(1.25f, Mathf.Max(1.5f, _stats.PerkParamB), consumesFuel: false);
                }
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

        public void TriggerStuntRing()
        {
            runEvents?.RaiseStuntRingPassed();
            runEvents?.RaiseCameraShakeRequested(0.2f);
        }
    }
}
