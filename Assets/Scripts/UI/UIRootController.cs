using System.Collections.Generic;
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
        [SerializeField] private UIRequestEventsSO uiRequests;

        [Header("Screens")]
        [SerializeField] private GameObject garageScreen;
        [SerializeField] private GameObject skillTreeScreen;
        [SerializeField] private GameObject prestigeModal;
        [SerializeField] private GameObject chargeHud;
        [SerializeField] private GameObject drivingHud;
        [SerializeField] private PauseModalView pauseModal;
        [SerializeField] private ResultsModalView resultsModal;

        [Header("Overlay — Fade & Toast")]
        [SerializeField] private Image screenFadeImage;
        [SerializeField] private GameObject toastRoot;
        [SerializeField] private TMP_Text toastText;
        [SerializeField] private float toastDuration = 1.6f;

        [Header("Overlay — Launch Tier Popup (QA K-5)")]
        [SerializeField] private GameObject tierPopupRoot;
        [SerializeField] private Image tierBannerImage;
        [SerializeField] private TMP_Text tierLabelText;
        [SerializeField] private Transform tierStarburstTransform;
        [SerializeField] private Sprite weakBannerSprite;
        [SerializeField] private Sprite goodBannerSprite;
        [SerializeField] private Sprite greatBannerSprite;
        [SerializeField] private Sprite perfectBannerSprite;
        [SerializeField] private float tierPopupDuration = 0.85f;

        [Header("Overlay — Stunt Pop Pool (GDD v1.0 §3.3)")]
        [SerializeField] private GameObject[] stuntPopSlots;
        [SerializeField] private TMP_Text[] stuntPopTexts;
        [SerializeField] private float stuntPopDuration = 0.85f;

        private readonly Queue<string> _toastQueue = new Queue<string>(8);
        private float[] _stuntPopTimers;
        private int _stuntPopCursor;
        private float _toastTimer;
        private float _tierPopupTimer;
        private float _fadeAlpha;
        private bool _fading;

        private void OnEnable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged += HandlePhaseChanged;
                runEvents.PauseStateChanged += HandlePauseChanged;
                runEvents.SettingsModalStateChanged += HandleSettingsModalChanged;
                runEvents.LaunchExecuted += HandleLaunchExecuted;
                runEvents.StuntPopRequested += HandleStuntPopRequested;
                runEvents.RunEnded += HandleRunEnded;
            }

            if (economyEvents != null)
            {
                economyEvents.ToastRequested += EnqueueToast;
            }

            if (uiRequests != null)
            {
                uiRequests.OpenSkillTreeRequested += HandleOpenSkillTree;
                uiRequests.CloseSkillTreeRequested += HandleCloseSkillTree;
                uiRequests.OpenPrestigeModalRequested += HandleOpenPrestigeModal;
                uiRequests.ClosePrestigeModalRequested += HandleClosePrestigeModal;
            }
        }

        private void OnDisable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged -= HandlePhaseChanged;
                runEvents.PauseStateChanged -= HandlePauseChanged;
                runEvents.SettingsModalStateChanged -= HandleSettingsModalChanged;
                runEvents.LaunchExecuted -= HandleLaunchExecuted;
                runEvents.StuntPopRequested -= HandleStuntPopRequested;
                runEvents.RunEnded -= HandleRunEnded;
            }

            if (economyEvents != null)
            {
                economyEvents.ToastRequested -= EnqueueToast;
            }

            if (uiRequests != null)
            {
                uiRequests.OpenSkillTreeRequested -= HandleOpenSkillTree;
                uiRequests.CloseSkillTreeRequested -= HandleCloseSkillTree;
                uiRequests.OpenPrestigeModalRequested -= HandleOpenPrestigeModal;
                uiRequests.ClosePrestigeModalRequested -= HandleClosePrestigeModal;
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
                screenFadeImage.gameObject.SetActive(false);
            }

            if (toastRoot != null) toastRoot.SetActive(false);
            if (tierPopupRoot != null) tierPopupRoot.SetActive(false);

            if (stuntPopSlots != null && stuntPopSlots.Length > 0)
            {
                _stuntPopTimers = new float[stuntPopSlots.Length];
                for (int i = 0; i < stuntPopSlots.Length; i++)
                {
                    if (stuntPopSlots[i] != null) stuntPopSlots[i].SetActive(false);
                }
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_toastTimer > 0f)
            {
                _toastTimer -= dt;
                if (_toastTimer <= 0f)
                {
                    if (_toastQueue.Count > 0)
                    {
                        ShowToastImmediate(_toastQueue.Dequeue());
                    }
                    else if (toastRoot != null)
                    {
                        toastRoot.SetActive(false);
                    }
                }
            }

            if (_tierPopupTimer > 0f && tierPopupRoot != null)
            {
                _tierPopupTimer -= dt;
                if (tierStarburstTransform != null)
                {
                    tierStarburstTransform.Rotate(0f, 0f, 90f * dt);
                }

                if (_tierPopupTimer <= 0f)
                {
                    tierPopupRoot.SetActive(false);
                }
            }

            if (_stuntPopTimers != null)
            {
                for (int i = 0; i < _stuntPopTimers.Length; i++)
                {
                    if (_stuntPopTimers[i] <= 0f) continue;
                    _stuntPopTimers[i] -= dt;
                    if (_stuntPopTimers[i] <= 0f && stuntPopSlots[i] != null)
                    {
                        stuntPopSlots[i].SetActive(false);
                    }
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
                    screenFadeImage.gameObject.SetActive(false);
                }
            }
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            SetActiveSafe(garageScreen, phase == GamePhase.Garage);
            SetActiveSafe(skillTreeScreen, false);
            SetActiveSafe(prestigeModal, false);
            SetActiveSafe(chargeHud, phase == GamePhase.Charging);
            SetActiveSafe(drivingHud, phase == GamePhase.Driving || phase == GamePhase.RollOut);

            if (resultsModal != null)
            {
                SetActiveSafe(resultsModal.gameObject, phase == GamePhase.Results);
            }

            if (pauseModal != null)
            {
                SetActiveSafe(pauseModal.gameObject, false);
            }

            if (phase == GamePhase.Garage || phase == GamePhase.Charging)
            {
                if (tierPopupRoot != null) tierPopupRoot.SetActive(false);
                _tierPopupTimer = 0f;
                TriggerQuickFadeIn();
            }
        }

        private void HandlePauseChanged(bool isPaused)
        {
            if (pauseModal == null) return;
            if (isPaused)
            {
                pauseModal.ConfigureMode(settingsOnly: false);
                SetActiveSafe(pauseModal.gameObject, true);
            }
            else
            {
                SetActiveSafe(pauseModal.gameObject, false);
            }
        }

        private void HandleSettingsModalChanged(bool isOpen)
        {
            if (pauseModal == null) return;
            if (isOpen)
            {
                pauseModal.ConfigureMode(settingsOnly: true);
                SetActiveSafe(pauseModal.gameObject, true);
            }
            else
            {
                SetActiveSafe(pauseModal.gameObject, false);
            }
        }

        private void HandleLaunchExecuted(LaunchOutcome outcome)
        {
            if (tierPopupRoot == null) return;

            tierPopupRoot.SetActive(true);
            _tierPopupTimer = tierPopupDuration;

            if (tierBannerImage != null)
            {
                tierBannerImage.sprite = outcome.Tier switch
                {
                    LaunchTier.Weak => weakBannerSprite,
                    LaunchTier.Good => goodBannerSprite,
                    LaunchTier.Great => greatBannerSprite,
                    LaunchTier.Perfect => perfectBannerSprite,
                    _ => goodBannerSprite
                };
            }

            if (tierLabelText != null)
            {
                string label = outcome.Tier switch
                {
                    LaunchTier.Weak => "WEAK",
                    LaunchTier.Good => "GOOD!",
                    LaunchTier.Great => "GREAT!",
                    LaunchTier.Perfect => "PERFECT!",
                    _ => "GO!"
                };
                tierLabelText.SetText(label);
            }
        }

        private void HandleStuntPopRequested(string label, int bonusCoins)
        {
            if (stuntPopSlots == null || stuntPopSlots.Length == 0) return;
            if (_stuntPopTimers == null || _stuntPopTimers.Length != stuntPopSlots.Length)
            {
                _stuntPopTimers = new float[stuntPopSlots.Length];
            }

            int idx = _stuntPopCursor;
            _stuntPopCursor = (_stuntPopCursor + 1) % stuntPopSlots.Length;

            if (stuntPopSlots[idx] != null) stuntPopSlots[idx].SetActive(true);
            if (stuntPopTexts != null && idx < stuntPopTexts.Length && stuntPopTexts[idx] != null)
            {
                stuntPopTexts[idx].text = bonusCoins > 0 ? $"{label} +{bonusCoins}" : label;
            }
            _stuntPopTimers[idx] = stuntPopDuration;
        }

        private void HandleOpenSkillTree()
        {
            SetActiveSafe(skillTreeScreen, true);
            SetActiveSafe(garageScreen, false);
        }

        private void HandleCloseSkillTree()
        {
            SetActiveSafe(prestigeModal, false);
            SetActiveSafe(skillTreeScreen, false);
            SetActiveSafe(garageScreen, true);
        }

        private void HandleOpenPrestigeModal() => SetActiveSafe(prestigeModal, true);
        private void HandleClosePrestigeModal() => SetActiveSafe(prestigeModal, false);

        private void HandleRunEnded(RunResult result)
        {
            if (resultsModal != null)
            {
                SetActiveSafe(resultsModal.gameObject, true);
                resultsModal.PresentResult(result);
            }
        }

        private void EnqueueToast(string message)
        {
            if (toastRoot == null || toastText == null || string.IsNullOrEmpty(message)) return;

            if (_toastTimer > 0f)
            {
                _toastQueue.Enqueue(message);
            }
            else
            {
                ShowToastImmediate(message);
            }
        }

        private void ShowToastImmediate(string message)
        {
            toastRoot.SetActive(true);
            toastText.text = message;
            _toastTimer = toastDuration;
        }

        private void TriggerQuickFadeIn()
        {
            if (screenFadeImage == null) return;
            screenFadeImage.gameObject.SetActive(true);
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
