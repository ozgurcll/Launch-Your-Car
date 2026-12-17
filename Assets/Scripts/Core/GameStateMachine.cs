using UnityEngine;
using UnityEngine.InputSystem;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;

namespace LaunchYourCar.Core
{
    public class GameStateMachine : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private RunEconomyTracker economyTracker;
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private LaunchYourCar.Data.GameFeelConfigSO gameFeelConfig;

        [Header("Events")]
        [SerializeField] private RunEventsSO runEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        [Header("Startup")]
        [SerializeField] private GamePhase initialPhase = GamePhase.Garage;

        private GamePhase _currentPhase;
        private bool _isUserPaused;
        private bool _isAdPaused;
        private bool _isSettingsOpen;
        private float _slowMoTimer;
        private float _slowMoScale = 1f;
        private float _hitStopTimer;
        private float _hitStopScale = 1f;
        private int _hitStopToken;

        public GamePhase CurrentPhase => _currentPhase;
        public bool IsPaused => _isUserPaused || _isAdPaused;
        public bool IsUserPaused => _isUserPaused;

        private void Awake()
        {
            Screen.orientation = ScreenOrientation.Portrait;
            // Ensure smooth 60 fps on mobile (Unity defaults to 30 fps when vSyncCount == 0).
            if (Application.targetFrameRate <= 0)
            {
                Application.targetFrameRate = 60;
            }
        }

        private void OnEnable()
        {
            if (uiRequests != null)
            {
                uiRequests.LaunchFromGarageRequested += HandleStartRunRequested;
                uiRequests.LaunchAgainRequested += HandleStartRunRequested;
                uiRequests.RestartRunRequested += HandleRestartRunRequested;
                uiRequests.ReturnToGarageRequested += HandleReturnToGarageRequested;
                uiRequests.PauseRequested += HandlePauseRequested;
                uiRequests.SettingsRequested += HandleSettingsRequested;
                uiRequests.ResumeRequested += HandleResumeRequested;
                uiRequests.EndRunRequested += HandleEndRunRequested;
            }

            if (runEvents != null)
            {
                runEvents.LaunchExecuted += HandleLaunchExecuted;
                runEvents.SlowMoRequested += HandleSlowMoRequested;
                runEvents.HitStopRequested += HandleHitStopRequested;
            }
        }

        private void OnDisable()
        {
            if (uiRequests != null)
            {
                uiRequests.LaunchFromGarageRequested -= HandleStartRunRequested;
                uiRequests.LaunchAgainRequested -= HandleStartRunRequested;
                uiRequests.RestartRunRequested -= HandleRestartRunRequested;
                uiRequests.ReturnToGarageRequested -= HandleReturnToGarageRequested;
                uiRequests.PauseRequested -= HandlePauseRequested;
                uiRequests.SettingsRequested -= HandleSettingsRequested;
                uiRequests.ResumeRequested -= HandleResumeRequested;
                uiRequests.EndRunRequested -= HandleEndRunRequested;
            }

            if (runEvents != null)
            {
                runEvents.LaunchExecuted -= HandleLaunchExecuted;
                runEvents.SlowMoRequested -= HandleSlowMoRequested;
                runEvents.HitStopRequested -= HandleHitStopRequested;
            }

            _isUserPaused = false;
            _isAdPaused = false;
            _isSettingsOpen = false;
            _slowMoTimer = 0f;
            _hitStopTimer = 0f;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            SetPhase(initialPhase);
        }

        private void Update()
        {
            HandleBackKey();

            if (!IsPaused)
            {
                bool timeScaleDirty = false;
                float unscaledDt = Time.unscaledDeltaTime;

                if (_hitStopTimer > 0f)
                {
                    _hitStopTimer -= unscaledDt;
                    if (_hitStopTimer <= 0f)
                    {
                        _hitStopTimer = 0f;
                        _hitStopScale = 1f;
                        timeScaleDirty = true;
                    }
                }

                if (_slowMoTimer > 0f)
                {
                    _slowMoTimer -= unscaledDt;
                    if (_slowMoTimer <= 0f)
                    {
                        _slowMoTimer = 0f;
                        _slowMoScale = 1f;
                        timeScaleDirty = true;
                    }
                }

                if (timeScaleDirty)
                {
                    ApplyTimeScale();
                }
            }
        }

        public void SetPhase(GamePhase nextPhase)
        {
            _isUserPaused = false;
            _isAdPaused = false;
            _isSettingsOpen = false;
            _slowMoTimer = 0f;
            _slowMoScale = 1f;
            _hitStopTimer = 0f;
            _hitStopScale = 1f;
            ApplyTimeScale();

            _currentPhase = nextPhase;
            runEvents?.RaisePauseStateChanged(false);
            runEvents?.RaiseSettingsModalStateChanged(false);
            runEvents?.RaisePhaseChanged(_currentPhase);
        }

        public void EnterRollOut()
        {
            if (_currentPhase != GamePhase.Driving) return;
            _currentPhase = GamePhase.RollOut;
            runEvents?.RaisePhaseChanged(_currentPhase);
        }

        public void ResumeDrivingFromRollOut()
        {
            if (_currentPhase != GamePhase.RollOut) return;
            _currentPhase = GamePhase.Driving;
            runEvents?.RaisePhaseChanged(_currentPhase);
        }

        public void CompleteRun()
        {
            if (_currentPhase != GamePhase.Driving && _currentPhase != GamePhase.RollOut) return;

            RunResult result = economyTracker != null ? economyTracker.FinalizeRun() : default;
            SetPhase(GamePhase.Results);
            runEvents?.RaiseRunEnded(result);
        }

        public void SetPaused(bool paused)
        {
            if (paused)
            {
                if (_currentPhase != GamePhase.Charging &&
                    _currentPhase != GamePhase.Driving &&
                    _currentPhase != GamePhase.RollOut)
                {
                    return;
                }

                if (_isUserPaused) return;
                _isUserPaused = true;
                ApplyTimeScale();
                runEvents?.RaisePauseStateChanged(true);
            }
            else
            {
                bool changed = _isUserPaused || _isSettingsOpen;
                _isUserPaused = false;
                _isSettingsOpen = false;
                ApplyTimeScale();
                if (changed)
                {
                    runEvents?.RaisePauseStateChanged(false);
                    runEvents?.RaiseSettingsModalStateChanged(false);
                }
            }
        }

        // Pauses simulation for rewarded ads without opening the user Pause modal (QA Y-3).
        public void SetAdPaused(bool paused)
        {
            if (_isAdPaused == paused) return;
            _isAdPaused = paused;
            ApplyTimeScale();
        }

        private void HandleSlowMoRequested(float scale, float durationSeconds)
        {
            if (_currentPhase != GamePhase.Driving && _currentPhase != GamePhase.RollOut) return;
            if (upgradeManager != null && upgradeManager.SaveData != null && upgradeManager.SaveData.reduceMotion) return;
            _slowMoScale = Mathf.Clamp(scale, 0.1f, 1f);
            _slowMoTimer = Mathf.Max(_slowMoTimer, durationSeconds);
            ApplyTimeScale();
        }

        private void HandleHitStopRequested(float scale, float durationSeconds)
        {
            if (_currentPhase != GamePhase.Driving && _currentPhase != GamePhase.RollOut) return;
            if (upgradeManager != null && upgradeManager.SaveData != null && upgradeManager.SaveData.reduceMotion) return;
            if (durationSeconds <= 0.001f) return;

            bool ignoreOverlap = gameFeelConfig == null || gameFeelConfig.IgnoreIfAlreadyActive;
            if (ignoreOverlap && _hitStopTimer > 0f) return;

            float maxDur = gameFeelConfig != null ? gameFeelConfig.MaxHitStopDurationSec : 0.075f;
            _hitStopToken++;
            _hitStopScale = Mathf.Clamp(scale, 0.05f, 1f);
            _hitStopTimer = Mathf.Min(durationSeconds, maxDur);
            ApplyTimeScale();
        }

        // Single authoritative owner of Time.timeScale across pause, ads, hit-stop, and ramp slow-mo (QA O-3).
        private void ApplyTimeScale()
        {
            if (_isUserPaused || _isAdPaused)
            {
                Time.timeScale = 0f;
            }
            else if (_hitStopTimer > 0f)
            {
                Time.timeScale = _hitStopScale;
            }
            else if (_slowMoTimer > 0f)
            {
                Time.timeScale = _slowMoScale;
            }
            else
            {
                Time.timeScale = 1f;
            }
        }

        private void HandleBackKey()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

            if (_isUserPaused || _isSettingsOpen)
            {
                SetPaused(false);
                return;
            }

            // Let open UI modals/screens (Prestige -> SkillTree -> Cars/Missions) consume Back first.
            if (uiRequests != null && uiRequests.TryInterceptBackKey())
            {
                return;
            }

            if (_currentPhase == GamePhase.Charging ||
                _currentPhase == GamePhase.Driving ||
                _currentPhase == GamePhase.RollOut)
            {
                SetPaused(true);
            }
        }

        private void HandleStartRunRequested() => SetPhase(GamePhase.Charging);

        private void HandleRestartRunRequested() => SetPhase(GamePhase.Charging);

        private void HandleReturnToGarageRequested() => SetPhase(GamePhase.Garage);

        private void HandlePauseRequested() => SetPaused(true);

        private void HandleSettingsRequested()
        {
            if (_currentPhase == GamePhase.Garage)
            {
                _isSettingsOpen = !_isSettingsOpen;
                runEvents?.RaiseSettingsModalStateChanged(_isSettingsOpen);
            }
            else
            {
                SetPaused(true);
            }
        }

        private void HandleResumeRequested() => SetPaused(false);

        private void HandleEndRunRequested() => CompleteRun();

        private void HandleLaunchExecuted(LaunchOutcome _)
        {
            if (_currentPhase == GamePhase.Charging)
            {
                _currentPhase = GamePhase.Driving;
                runEvents?.RaisePhaseChanged(_currentPhase);
            }
        }
    }
}
