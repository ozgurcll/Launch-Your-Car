using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LaunchYourCar.Core;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;

namespace LaunchYourCar.UI
{
    public class ChargeHUDView : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private UpgradeManager upgradeManager;

        [Header("Events")]
        [SerializeField] private RunEventsSO runEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        [Header("Gauge")]
        [SerializeField] private RectTransform needleTransform;
        [SerializeField] private Image greenZoneArc;
        [SerializeField] private Image redZoneArc;
        [SerializeField] private Image greenZoneGlow;
        [SerializeField] private TMP_Text countdownText;
        [SerializeField] private GameObject chargeHintObject;
        [SerializeField] private Button pauseButton;

        private float _glowAlpha;
        private bool _inGreen;

        private void OnEnable()
        {
            if (pauseButton != null) pauseButton.onClick.AddListener(HandlePauseClicked);

            if (runEvents != null)
            {
                runEvents.ChargeUpdated += HandleChargeUpdated;
            }

            ConfigureZonesFromStats();
            UpdateHintVisibility();
            _inGreen = false;
            _glowAlpha = 0f;
            ApplyGlowAlpha(0f);
        }

        private void OnDisable()
        {
            if (pauseButton != null) pauseButton.onClick.RemoveListener(HandlePauseClicked);

            if (runEvents != null)
            {
                runEvents.ChargeUpdated -= HandleChargeUpdated;
            }
        }

        private void ConfigureZonesFromStats()
        {
            if (upgradeManager == null) return;

            PlayerStats stats = upgradeManager.CurrentStats;
            float greenMin = Mathf.Clamp01(stats.LaunchGreenMin);
            float greenMax = Mathf.Clamp01(greenMin + stats.LaunchGreenWidth);

            // Radial180 bottom arcs with fillClockwise=false fill from right (1.0) toward left (0.0).
            // Layer green arc from greenMin..1.0 and red arc on top from greenMax..1.0 without rotating the pivot (QA K-3).
            if (greenZoneArc != null)
            {
                greenZoneArc.rectTransform.localRotation = Quaternion.identity;
                greenZoneArc.fillClockwise = false;
                greenZoneArc.fillAmount = Mathf.Clamp01(1f - greenMin);
            }

            if (redZoneArc != null)
            {
                redZoneArc.rectTransform.localRotation = Quaternion.identity;
                redZoneArc.fillClockwise = false;
                redZoneArc.fillAmount = Mathf.Clamp01(1f - greenMax);
            }
        }

        private void UpdateHintVisibility()
        {
            if (chargeHintObject == null) return;
            bool showHint = upgradeManager == null || upgradeManager.SaveData == null || !upgradeManager.SaveData.tutorialDone;
            chargeHintObject.SetActive(showHint);
        }

        private void HandleChargeUpdated(float needle01, float timeRemaining, bool inGreen, bool inRed, bool holding)
        {
            _inGreen = inGreen;

            if (needleTransform != null)
            {
                float angle = Mathf.Lerp(90f, -90f, Mathf.Clamp01(needle01));
                needleTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (countdownText != null)
            {
                countdownText.SetText("{0:2}s", timeRemaining);
            }
        }

        private void Update()
        {
            if (greenZoneGlow == null) return;

            float target = _inGreen ? 1f : 0f;
            if (Mathf.Approximately(_glowAlpha, target)) return;

            _glowAlpha = Mathf.MoveTowards(_glowAlpha, target, Time.unscaledDeltaTime * 6f);
            ApplyGlowAlpha(_glowAlpha);
        }

        private void ApplyGlowAlpha(float alpha)
        {
            if (greenZoneGlow == null) return;
            Color c = greenZoneGlow.color;
            c.a = alpha;
            greenZoneGlow.color = c;
        }

        private void HandlePauseClicked()
        {
            uiRequests?.RaisePause();
        }
    }
}
