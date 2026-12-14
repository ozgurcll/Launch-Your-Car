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

        [Header("Gauge")]
        [SerializeField] private RectTransform needleRoot;
        [SerializeField] private Image greenZoneArc;
        [SerializeField] private Image redZoneArc;
        [SerializeField] private Image greenZoneGlow;
        [SerializeField] private TMP_Text countdownText;
        [SerializeField] private GameObject chargeHintObject;

        [Header("Tier Popup")]
        [SerializeField] private GameObject tierPopupRoot;
        [SerializeField] private Image tierBannerImage;
        [SerializeField] private TMP_Text tierLabelText;
        [SerializeField] private Transform starburstTransform;
        [SerializeField] private Sprite weakBannerSprite;
        [SerializeField] private Sprite goodBannerSprite;
        [SerializeField] private Sprite greatBannerSprite;
        [SerializeField] private Sprite perfectBannerSprite;

        private float _tierPopupTimer;
        private float _glowAlpha;
        private bool _inGreen;
        private bool _inRed;

        private void OnEnable()
        {
            if (runEvents != null)
            {
                runEvents.ChargeUpdated += HandleChargeUpdated;
                runEvents.LaunchExecuted += HandleLaunchExecuted;
            }

            ConfigureZonesFromStats();
            UpdateHintVisibility();
            if (tierPopupRoot != null) tierPopupRoot.SetActive(false);
            _tierPopupTimer = 0f;
        }

        private void OnDisable()
        {
            if (runEvents != null)
            {
                runEvents.ChargeUpdated -= HandleChargeUpdated;
                runEvents.LaunchExecuted -= HandleLaunchExecuted;
            }
        }

        private void ConfigureZonesFromStats()
        {
            if (upgradeManager == null) return;

            PlayerStats stats = upgradeManager.CurrentStats;
            float greenMin = Mathf.Clamp01(stats.LaunchGreenMin);
            float greenMax = Mathf.Clamp01(greenMin + stats.LaunchGreenWidth);

            // Radial180 bottom fill goes left-to-right from 0..1.
            if (greenZoneArc != null)
            {
                greenZoneArc.fillAmount = stats.LaunchGreenWidth;
                greenZoneArc.rectTransform.localEulerAngles = new Vector3(0f, 0f, -greenMin * 180f);
            }

            if (redZoneArc != null)
            {
                float redWidth = Mathf.Max(0f, 1f - greenMax);
                redZoneArc.fillAmount = redWidth;
                redZoneArc.rectTransform.localEulerAngles = new Vector3(0f, 0f, -greenMax * 180f);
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
            _inRed = inRed;

            if (needleRoot != null)
            {
                float angle = Mathf.Lerp(90f, -90f, Mathf.Clamp01(needle01));
                needleRoot.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (countdownText != null)
            {
                int secs = Mathf.FloorToInt(timeRemaining);
                int millis = Mathf.FloorToInt((timeRemaining - secs) * 1000f);
                countdownText.SetText("{0:00}.{1:000}", secs, millis);
            }
        }

        private void HandleLaunchExecuted(LaunchOutcome outcome)
        {
            if (tierPopupRoot == null) return;

            tierPopupRoot.SetActive(true);
            _tierPopupTimer = 0.85f;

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

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (greenZoneGlow != null)
            {
                float target = _inGreen ? 1f : 0f;
                _glowAlpha = Mathf.MoveTowards(_glowAlpha, target, dt * 6f);
                Color c = greenZoneGlow.color;
                c.a = _glowAlpha;
                greenZoneGlow.color = c;
            }

            if (_tierPopupTimer > 0f && tierPopupRoot != null)
            {
                _tierPopupTimer -= dt;
                if (starburstTransform != null)
                {
                    starburstTransform.Rotate(0f, 0f, 90f * dt);
                }

                if (_tierPopupTimer <= 0f)
                {
                    tierPopupRoot.SetActive(false);
                }
            }
        }
    }
}
