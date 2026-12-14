using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LaunchYourCar.Core;
using LaunchYourCar.Events;

namespace LaunchYourCar.UI
{
    public class UIRootController : MonoBehaviour
    {
        [Header("Events")]
        [SerializeField] private RunEventsSO runEvents;
        [SerializeField] private EconomyEventsSO economyEvents;

        [Header("Screens")]
        [SerializeField] private GameObject garageScreen;
        [SerializeField] private GameObject chargeHud;
        [SerializeField] private GameObject drivingHud;
        [SerializeField] private GameObject pauseModal;
        [SerializeField] private ResultsModalView resultsModal;

        [Header("Overlay")]
        [SerializeField] private Image screenFadeImage;
        [SerializeField] private GameObject toastRoot;
        [SerializeField] private TMP_Text toastText;
        [SerializeField] private float toastDuration = 1.6f;

        private float _toastTimer;
        private float _fadeAlpha;
        private bool _fading;

        private void OnEnable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged += HandlePhaseChanged;
                runEvents.PauseStateChanged += HandlePauseChanged;
                runEvents.RunEnded += HandleRunEnded;
            }

            if (economyEvents != null)
            {
                economyEvents.ToastRequested += ShowToast;
            }
        }

        private void OnDisable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged -= HandlePhaseChanged;
                runEvents.PauseStateChanged -= HandlePauseChanged;
                runEvents.RunEnded -= HandleRunEnded;
            }

            if (economyEvents != null)
            {
                economyEvents.ToastRequested -= ShowToast;
            }
        }

        private void Start()
        {
            if (screenFadeImage != null)
            {
                Color c = screenFadeImage.color;
                c.a = 0f;
                screenFadeImage.color = c;
                screenFadeImage.raycastTarget = false;
            }

            if (toastRoot != null) toastRoot.SetActive(false);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_toastTimer > 0f && toastRoot != null)
            {
                _toastTimer -= dt;
                if (_toastTimer <= 0f)
                {
                    toastRoot.SetActive(false);
                }
            }

            if (_fading && screenFadeImage != null)
            {
                _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, 0f, dt * 4f);
                Color c = screenFadeImage.color;
                c.a = _fadeAlpha;
                screenFadeImage.color = c;
                if (_fadeAlpha <= 0.001f)
                {
                    _fading = false;
                    screenFadeImage.raycastTarget = false;
                }
            }
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            SetActiveSafe(garageScreen, phase == GamePhase.Garage);
            SetActiveSafe(chargeHud, phase == GamePhase.Charging);
            SetActiveSafe(drivingHud, phase == GamePhase.Driving || phase == GamePhase.RollOut);

            if (resultsModal != null)
            {
                resultsModal.gameObject.SetActive(phase == GamePhase.Results);
            }

            if (pauseModal != null)
            {
                pauseModal.SetActive(false);
            }

            if (phase == GamePhase.Charging || phase == GamePhase.Garage)
            {
                TriggerQuickFadeIn();
            }
        }

        private void HandlePauseChanged(bool isPaused)
        {
            SetActiveSafe(pauseModal, isPaused);
        }

        private void HandleRunEnded(RunResult result)
        {
            if (resultsModal != null)
            {
                resultsModal.gameObject.SetActive(true);
                resultsModal.PresentResult(result);
            }
        }

        private void ShowToast(string message)
        {
            if (toastRoot == null || toastText == null || string.IsNullOrEmpty(message)) return;
            toastRoot.SetActive(true);
            toastText.SetText(message);
            _toastTimer = toastDuration;
        }

        private void TriggerQuickFadeIn()
        {
            if (screenFadeImage == null) return;
            _fadeAlpha = 0.65f;
            _fading = true;
            Color c = screenFadeImage.color;
            c.a = _fadeAlpha;
            screenFadeImage.color = c;
        }

        private static void SetActiveSafe(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active)
            {
                go.SetActive(active);
            }
        }
    }
}
