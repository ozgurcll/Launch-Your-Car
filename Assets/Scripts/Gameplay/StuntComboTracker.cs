using System.Collections.Generic;
using UnityEngine;
using LaunchYourCar.Core;
using LaunchYourCar.Data;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;
using LaunchYourCar.Vehicle;
using LaunchYourCar.World;

namespace LaunchYourCar.Gameplay
{
    public class StuntComboTracker : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private StuntConfigSO stuntConfig;
        [SerializeField] private CarController carController;
        [SerializeField] private UpgradeManager upgradeManager;

        [Header("Events")]
        [SerializeField] private RunEventsSO runEvents;

        private readonly Collider[] _nearMissBuffer = new Collider[12];
        private readonly HashSet<WorldInteractable> _nearMissedObstacles = new HashSet<WorldInteractable>();

        private GamePhase _phase = GamePhase.Garage;
        private int _chainCount;
        private int _activeRawPoints;
        private float _activeMultiplier = 1f;
        private float _decayTimer;
        private int _bankedStuntCoins;

        private float _currentAirDuration;
        private float _airTickAccumulator;
        private bool _bigJumpAwardedThisAir;
        private float _totalAirSecondsThisRun;
        private int _nearMissCountThisRun;

        public float TotalAirSecondsThisRun => _totalAirSecondsThisRun;
        public int NearMissCountThisRun => _nearMissCountThisRun;

        private void OnEnable()
        {
            if (runEvents == null) return;
            runEvents.PhaseChanged += HandlePhaseChanged;
            runEvents.BoostActivated += HandleBoostActivated;
            runEvents.CarLanded += HandleCarLanded;
            runEvents.ObstacleHit += HandleObstacleHit;
            runEvents.StuntRingPassed += HandleStuntRingPassed;
        }

        private void OnDisable()
        {
            if (runEvents == null) return;
            runEvents.PhaseChanged -= HandlePhaseChanged;
            runEvents.BoostActivated -= HandleBoostActivated;
            runEvents.CarLanded -= HandleCarLanded;
            runEvents.ObstacleHit -= HandleObstacleHit;
            runEvents.StuntRingPassed -= HandleStuntRingPassed;
        }

        private void Update()
        {
            if (_phase != GamePhase.Driving && _phase != GamePhase.RollOut) return;
            if (stuntConfig == null || carController == null || Time.timeScale <= 0f) return;

            float dt = Time.deltaTime;
            UpdateAirTimeStunts(dt);
            UpdateNearMissDetection();
            UpdateComboDecay(dt);
        }

        public int CollectFinalStuntCoins()
        {
            BankActiveChain();
            return _bankedStuntCoins;
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            _phase = phase;
            if (phase == GamePhase.Charging || phase == GamePhase.Garage)
            {
                _chainCount = 0;
                _activeRawPoints = 0;
                _activeMultiplier = 1f;
                _decayTimer = 0f;
                _bankedStuntCoins = 0;
                _currentAirDuration = 0f;
                _airTickAccumulator = 0f;
                _bigJumpAwardedThisAir = false;
                _totalAirSecondsThisRun = 0f;
                _nearMissCountThisRun = 0;
                _nearMissedObstacles.Clear();
                runEvents?.RaiseStuntComboUpdated(false, 1f, 0f, 0);
            }
        }

        private void UpdateAirTimeStunts(float dt)
        {
            if (!carController.IsGrounded && carController.Altitude > 0.35f)
            {
                _currentAirDuration += dt;
                _totalAirSecondsThisRun += dt;
                _airTickAccumulator += dt;

                if (_airTickAccumulator >= stuntConfig.AirTimeTickInterval)
                {
                    _airTickAccumulator -= stuntConfig.AirTimeTickInterval;
                    AwardStunt(StuntActionType.AirTime, showPop: false);
                }

                if (!_bigJumpAwardedThisAir && _currentAirDuration >= stuntConfig.BigJumpAirSeconds)
                {
                    _bigJumpAwardedThisAir = true;
                    AwardStunt(StuntActionType.BigJump, showPop: true);
                }
            }
            else
            {
                _currentAirDuration = 0f;
                _airTickAccumulator = 0f;
                _bigJumpAwardedThisAir = false;
            }
        }

        private void UpdateNearMissDetection()
        {
            if (carController.ForwardSpeed < 10f) return;

            Vector3 carPos = carController.transform.position;
            float radius = 2.2f + stuntConfig.NearMissLateralThreshold;
            int hits = Physics.OverlapSphereNonAlloc(carPos, radius, _nearMissBuffer, ~0, QueryTriggerInteraction.Collide);

            for (int i = 0; i < hits; i++)
            {
                Collider col = _nearMissBuffer[i];
                if (col == null) continue;

                WorldInteractable wi = col.GetComponentInParent<WorldInteractable>();
                if (wi == null) continue;
                if (!IsNearMissEligible(wi.ObjectId)) continue;

                if (_nearMissedObstacles.Contains(wi)) continue;

                // Award Near Miss once the car safely passes the obstacle's Z plane within lateral threshold.
                Vector3 obsPos = wi.transform.position;
                if (carPos.z > obsPos.z + 0.5f && carPos.z < obsPos.z + 4.5f)
                {
                    float lateralDist = Mathf.Abs(carPos.x - obsPos.x);
                    float edgeDist = lateralDist - 1.5f;
                    if (edgeDist > 0f && edgeDist <= stuntConfig.NearMissLateralThreshold)
                    {
                        _nearMissedObstacles.Add(wi);
                        _nearMissCountThisRun++;
                        AwardStunt(StuntActionType.NearMiss, showPop: true);
                    }
                }
            }
        }

        private void UpdateComboDecay(float dt)
        {
            if (_decayTimer <= 0f) return;

            _decayTimer = Mathf.Max(0f, _decayTimer - dt);
            float norm = stuntConfig.DecaySeconds > 0.01f ? _decayTimer / stuntConfig.DecaySeconds : 0f;

            if (_decayTimer <= 0f)
            {
                BankActiveChain();
                runEvents?.RaiseStuntComboUpdated(false, 1f, 0f, 0);
            }
            else if (_chainCount >= 2)
            {
                runEvents?.RaiseStuntComboUpdated(true, _activeMultiplier, norm, _chainCount);
            }
        }

        private void HandleBoostActivated(bool _)
        {
            if (_phase != GamePhase.Driving && _phase != GamePhase.RollOut) return;
            AwardStunt(StuntActionType.BoostChain, showPop: true);
        }

        private void HandleCarLanded(float impactSpeed)
        {
            if (_phase != GamePhase.Driving && _phase != GamePhase.RollOut) return;
            if (stuntConfig == null) return;

            if (_currentAirDuration >= 0.45f && impactSpeed <= stuntConfig.PerfectLandingMaxVerticalSpeed)
            {
                AwardStunt(StuntActionType.PerfectLanding, showPop: true);
            }
        }

        private void HandleStuntRingPassed()
        {
            if (_phase != GamePhase.Driving && _phase != GamePhase.RollOut) return;
            AwardStunt(StuntActionType.StuntRing, showPop: true);
        }

        private void HandleObstacleHit(string objectId)
        {
            if (_phase != GamePhase.Driving && _phase != GamePhase.RollOut) return;

            // Light obstacles never break combo; sm_super_smash protects combo on crates; HeavyBumper & ArmoredChassis protect all.
            if (objectId == "cone" || objectId == "road_sign_warning" || objectId == "road_sign_arrow") return;
            if (carController != null)
            {
                PlayerStats stats = carController.ActiveStats;
                if (stats.SuperSmashKeepsCombo && objectId == "crate") return;
                if (stats.PerkType == VehiclePerkType.HeavyBumper || stats.PerkType == VehiclePerkType.ArmoredChassis) return;
            }

            // Reset active multiplier chain while keeping already-banked bonus coins safe.
            _chainCount = 0;
            _activeRawPoints = 0;
            _activeMultiplier = 1f;
            _decayTimer = 0f;
            runEvents?.RaiseStuntComboUpdated(false, 1f, 0f, 0);
        }

        private static bool IsNearMissEligible(string id)
        {
            return id == "crate" || id == "wall_low" || id == "tire_stack" ||
                   id == "oil_barrel" || id == "hay_bale" || id == "construction_gate" ||
                   id == "jersey_barrier";
        }

        private void AwardStunt(StuntActionType type, bool showPop)
        {
            if (stuntConfig == null || !stuntConfig.TryGetReward(type, out StuntActionReward reward)) return;

            _chainCount++;
            _activeRawPoints += reward.baseCoins;
            _activeMultiplier = Mathf.Min(stuntConfig.MaxMultiplier, _activeMultiplier + reward.multiplierGain);
            _decayTimer = stuntConfig.DecaySeconds;

            if (_chainCount >= 2)
            {
                runEvents?.RaiseStuntComboUpdated(true, _activeMultiplier, 1f, _chainCount);
            }

            if (type == StuntActionType.NearMiss)
            {
                runEvents?.RaiseNearMissOccurred();
            }

            if (showPop && !string.IsNullOrEmpty(reward.popLabel))
            {
                runEvents?.RaiseStuntPopRequested(reward.popLabel, reward.baseCoins);
            }
        }

        private void BankActiveChain()
        {
            if (_activeRawPoints > 0)
            {
                float incomeMult = upgradeManager != null ? upgradeManager.CurrentStats.CoinMultiplier : 1f;
                float stuntMult = upgradeManager != null && upgradeManager.CurrentStats.StuntCoinMultiplier > 0.01f
                    ? upgradeManager.CurrentStats.StuntCoinMultiplier : 1f;
                int earned = Mathf.FloorToInt(_activeRawPoints * _activeMultiplier * incomeMult * stuntMult);
                _bankedStuntCoins += Mathf.Max(0, earned);
            }

            _chainCount = 0;
            _activeRawPoints = 0;
            _activeMultiplier = 1f;
            _decayTimer = 0f;
        }
    }
}
