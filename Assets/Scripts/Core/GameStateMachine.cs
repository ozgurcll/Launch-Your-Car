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

        public GamePhase CurrentPhase => _currentPhase;
        public bool IsPaused => _isUserPaused || _isAdPaused;
        public bool IsUserPaused => _isUserPaused;

        private void Awake()
        {
            Screen.orientation = ScreenOrientation.Portrait;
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
            }

            _isUserPaused = false;
            _isAdPaused = false;
            _isSettingsOpen = false;
            _slowMoTimer = 0f;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            SetPhase(initialPhase);
        }

        private void Update()
        {
            HandleBackKey();

            if (_slowMoTimer > 0f && !IsPaused)
            {
                _slowMoTimer -= Time.unscaledDeltaTime;
                if (_slowMoTimer <= 0f)
                {
                    _slowMoTimer = 0f;
                    _slowMoScale = 1f;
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
            _slowMoScale = Mathf.Clamp(scale, 0.1f, 1f);
            _slowMoTimer = Mathf.Max(_slowMoTimer, durationSeconds);
            ApplyTimeScale();
        }

        // Single authoritative owner of Time.timeScale across pause, ads, and ramp slow-mo (QA O-3).
        private void ApplyTimeScale()
        {
            if (_isUserPaused || _isAdPaused)
            {
                Time.timeScale = 0f;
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
            }
            else if (_currentPhase == GamePhase.Charging ||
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
