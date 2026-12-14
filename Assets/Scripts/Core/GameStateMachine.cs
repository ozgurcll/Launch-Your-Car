using UnityEngine;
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
        private bool _isPaused;
        private float _prePauseTimeScale = 1f;

        public GamePhase CurrentPhase => _currentPhase;
        public bool IsPaused => _isPaused;

        private void Awake()
        {
            // Lock portrait orientation on mobile devices per GDD §2.2 / Art Bible §7.1.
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
                uiRequests.ResumeRequested += HandleResumeRequested;
                uiRequests.EndRunRequested += HandleEndRunRequested;
            }

            if (runEvents != null)
            {
                runEvents.LaunchExecuted += HandleLaunchExecuted;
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
                uiRequests.ResumeRequested -= HandleResumeRequested;
                uiRequests.EndRunRequested -= HandleEndRunRequested;
            }

            if (runEvents != null)
            {
                runEvents.LaunchExecuted -= HandleLaunchExecuted;
            }

            if (_isPaused)
            {
                Time.timeScale = 1f;
                _isPaused = false;
            }
        }

        private void Start()
        {
            SetPhase(initialPhase);
        }

        public void SetPhase(GamePhase nextPhase)
        {
            if (_isPaused)
            {
                SetPaused(false);
            }

            _currentPhase = nextPhase;
            runEvents?.RaisePhaseChanged(_currentPhase);
        }

        public void EnterRollOut()
        {
            if (_currentPhase != GamePhase.Driving) return;
            SetPhase(GamePhase.RollOut);
        }

        public void ResumeDrivingFromRollOut()
        {
            if (_currentPhase != GamePhase.RollOut) return;
            SetPhase(GamePhase.Driving);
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
            if (_isPaused == paused) return;

            if (paused)
            {
                if (_currentPhase != GamePhase.Charging &&
                    _currentPhase != GamePhase.Driving &&
                    _currentPhase != GamePhase.RollOut)
                {
                    return;
                }

                _prePauseTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
                Time.timeScale = 0f;
                _isPaused = true;
            }
            else
            {
                Time.timeScale = _prePauseTimeScale;
                _isPaused = false;
            }

            runEvents?.RaisePauseStateChanged(_isPaused);
        }

        private void HandleStartRunRequested()
        {
            SetPhase(GamePhase.Charging);
        }

        private void HandleRestartRunRequested()
        {
            SetPaused(false);
            SetPhase(GamePhase.Charging);
        }

        private void HandleReturnToGarageRequested()
        {
            SetPaused(false);
            SetPhase(GamePhase.Garage);
        }

        private void HandlePauseRequested()
        {
            SetPaused(true);
        }

        private void HandleResumeRequested()
        {
            SetPaused(false);
        }

        private void HandleEndRunRequested()
        {
            CompleteRun();
        }

        private void HandleLaunchExecuted(LaunchOutcome _)
        {
            if (_currentPhase == GamePhase.Charging)
            {
                SetPhase(GamePhase.Driving);
            }
        }
    }
}
