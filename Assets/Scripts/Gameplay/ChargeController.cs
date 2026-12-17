using UnityEngine;
using LaunchYourCar.Core;
using LaunchYourCar.Data;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;
using LaunchYourCar.Input;

namespace LaunchYourCar.Gameplay
{
    public class ChargeController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private ChargeConfigSO chargeConfig;
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private GameplayInputReader inputReader;

        [Header("Events")]
        [SerializeField] private RunEventsSO runEvents;

        [Header("Feel Tuning")]
        [SerializeField, Min(0.05f)] private float greenHapticInterval = 0.22f;

        private bool _isChargingPhase;
        private bool _hasStartedCountdown;
        private float _timeRemaining;
        private float _needle01;
        private float _greenTimeAccumulated;
        private float _greenMin;
        private float _greenMax;
        private int _lastSegmentsFilled;
        private float _greenHapticTimer;

        public bool IsHolding => _isChargingPhase && inputReader != null && inputReader.IsHolding;
        public float Needle01 => _needle01;
        public float Fill01 => chargeConfig != null ? Mathf.Clamp01(_greenTimeAccumulated / chargeConfig.TargetGreenSeconds) : 0f;
        public bool IsInGreenZone => _needle01 >= _greenMin && _needle01 <= _greenMax;
        public bool IsInRedZone => _needle01 > _greenMax;

        private void OnEnable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged += HandlePhaseChanged;
            }
        }

        private void OnDisable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged -= HandlePhaseChanged;
            }
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.Charging)
            {
                BeginChargeState();
            }
            else
            {
                _isChargingPhase = false;
                _hasStartedCountdown = false;
            }
        }

        private void BeginChargeState()
        {
            _isChargingPhase = true;
            _hasStartedCountdown = false;
            _needle01 = 0f;
            _greenTimeAccumulated = 0f;
            _lastSegmentsFilled = 0;
            _greenHapticTimer = 0f;

            float duration = chargeConfig != null ? chargeConfig.DurationSeconds : 3.75f;
            _timeRemaining = duration;

            if (upgradeManager != null)
            {
                PlayerStats stats = upgradeManager.CurrentStats;
                _greenMin = stats.LaunchGreenMin;
                _greenMax = Mathf.Clamp01(stats.LaunchGreenMin + stats.LaunchGreenWidth);
            }
            else if (chargeConfig != null)
            {
                _greenMin = chargeConfig.GreenZoneMin;
                _greenMax = Mathf.Clamp01(chargeConfig.GreenZoneMin + chargeConfig.GreenZoneBaseWidth);
            }
            else
            {
                _greenMin = 0.55f;
                _greenMax = 0.75f;
            }

            runEvents?.RaiseChargeUpdated(_needle01, _timeRemaining, false, false, false);
            runEvents?.RaiseChargeProgressUpdated(0f, 0, 1f);
        }

        private void Update()
        {
            if (!_isChargingPhase || Time.timeScale <= 0f) return;

            if (chargeConfig == null)
            {
                Debug.LogError("[ChargeController] ChargeConfigSO is missing!");
                _isChargingPhase = false;
                return;
            }

            bool holding = inputReader != null && inputReader.IsHolding;

            // GDD §3.1: Countdown waits for the player's first hold and never pauses once started.
            if (!_hasStartedCountdown)
            {
                if (!holding) return;
                _hasStartedCountdown = true;
            }

            // Clamp dt to remaining time so frame spikes never inflate greenTime above duration (QA O-7).
            float dt = Mathf.Min(Time.deltaTime, _timeRemaining);
            float rate = holding ? chargeConfig.NeedleRiseRate : -chargeConfig.NeedleFallRate;
            _needle01 = Mathf.Clamp01(_needle01 + rate * dt);

            bool inGreen = _needle01 >= _greenMin && _needle01 <= _greenMax;
            bool inRed = _needle01 > _greenMax;

            // GDD v3.0: Cumulative non-decaying fill; advances only while needle is inside green zone.
            if (inGreen)
            {
                _greenTimeAccumulated += dt;
                _greenHapticTimer += dt;
                if (_greenHapticTimer >= greenHapticInterval)
                {
                    _greenHapticTimer -= greenHapticInterval;
                    runEvents?.RaiseHapticRequested(HapticTier.Light);
                }
            }
            else
            {
                _greenHapticTimer = 0f;
                if (chargeConfig.DecayWhenOutsideGreen)
                {
                    _greenTimeAccumulated = Mathf.Max(0f, _greenTimeAccumulated - dt * 0.5f);
                }
            }

            float fill01 = Mathf.Clamp01(_greenTimeAccumulated / chargeConfig.TargetGreenSeconds);
            LaunchOutcome liveOutcome = chargeConfig.EvaluateOutcome(fill01);

            if (liveOutcome.SegmentsFilled > _lastSegmentsFilled)
            {
                for (int seg = _lastSegmentsFilled + 1; seg <= liveOutcome.SegmentsFilled; seg++)
                {
                    ChargeTierDefinition segDef = chargeConfig.GetTierDefinition(seg);
                    runEvents?.RaiseChargeSegmentFilled(seg, segDef.coinMultiplier);
                }
                _lastSegmentsFilled = liveOutcome.SegmentsFilled;
            }

            _timeRemaining = Mathf.Max(0f, _timeRemaining - dt);
            runEvents?.RaiseChargeUpdated(_needle01, _timeRemaining, inGreen, inRed, holding);
            runEvents?.RaiseChargeProgressUpdated(fill01, liveOutcome.SegmentsFilled, liveOutcome.CoinMultiplier);

            if (_timeRemaining <= 0f)
            {
                CompleteCharge();
            }
        }

        private void CompleteCharge()
        {
            _isChargingPhase = false;
            _hasStartedCountdown = false;

            LaunchOutcome outcome = chargeConfig.EvaluateByGreenTime(_greenTimeAccumulated);
            runEvents?.RaiseLaunchExecuted(outcome);
        }
    }
}
