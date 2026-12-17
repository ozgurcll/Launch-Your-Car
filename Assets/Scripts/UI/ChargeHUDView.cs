using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LaunchYourCar.Core;
using LaunchYourCar.Data;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;

namespace LaunchYourCar.UI
{
    public class ChargeHUDView : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private ChargeConfigSO chargeConfig;
        [SerializeField] private UIPaletteSO uiPalette;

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

        [Header("Gauge v3.0 — 3-Segment Multiplier & Starburst")]
        [SerializeField] private Image[] segmentFillImages;
        [SerializeField] private RectTransform coinMultBadgeTransform;
        [SerializeField] private TMP_Text coinMultText;
        [SerializeField] private RectTransform starburstTransform;

        private float _glowAlpha;
        private bool _inGreen;
        private int _lastDisplayedSegments = -1;
        private bool _starburstActive;

        // Badge pop-scale animation state (unscaled time, guaranteed rest at Vector3.one).
        private float _badgePopTimer;
        private float _badgePopDuration = 0.22f;
        private float _badgePopPeakScale = 1.22f;

        private static readonly Color Seg1Color = new Color(0.224f, 0.827f, 0.325f, 1f); // #39D353
        private static readonly Color Seg2Color = new Color(1.000f, 0.839f, 0.000f, 1f); // #FFD600
        private static readonly Color Seg3Color = new Color(1.000f, 0.541f, 0.118f, 1f); // #FF8A1E

        private void OnEnable()
        {
            if (pauseButton != null) pauseButton.onClick.AddListener(HandlePauseClicked);

            if (runEvents != null)
            {
                runEvents.ChargeUpdated += HandleChargeUpdated;
                runEvents.ChargeProgressUpdated += HandleChargeProgressUpdated;
                runEvents.ChargeSegmentFilled += HandleChargeSegmentFilled;
            }

            ConfigureZonesFromStats();
            UpdateHintVisibility();
            ResetVisualState();
        }

        private void OnDisable()
        {
            if (pauseButton != null) pauseButton.onClick.RemoveListener(HandlePauseClicked);

            if (runEvents != null)
            {
                runEvents.ChargeUpdated -= HandleChargeUpdated;
                runEvents.ChargeProgressUpdated -= HandleChargeProgressUpdated;
                runEvents.ChargeSegmentFilled -= HandleChargeSegmentFilled;
            }
        }

        private void ResetVisualState()
        {
            _inGreen = false;
            _glowAlpha = 0f;
            _lastDisplayedSegments = -1;
            _starburstActive = false;
            _badgePopTimer = 0f;
            ApplyGlowAlpha(0f);

            if (coinMultBadgeTransform != null) coinMultBadgeTransform.localScale = Vector3.one;
            if (starburstTransform != null)
            {
                starburstTransform.gameObject.SetActive(false);
                starburstTransform.localScale = Vector3.one;
            }

            ApplyMultiplierProgress(0f, 0);
        }

        private void ConfigureZonesFromStats()
        {
            if (upgradeManager == null) return;

            PlayerStats stats = upgradeManager.CurrentStats;
            float greenMin = Mathf.Clamp01(stats.LaunchGreenMin);
            float greenMax = Mathf.Clamp01(greenMin + stats.LaunchGreenWidth);

            // Radial180 bottom arcs with fillClockwise=false fill from right (1.0) toward left (0.0).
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

        private void HandleChargeProgressUpdated(float fill01, int segmentsFilled, float _)
        {
            ApplyMultiplierProgress(fill01, segmentsFilled);
        }

        private void HandleChargeSegmentFilled(int segmentIndex, float _)
        {
            // GDD v3.0 & GameFeel Spec §3.1: escalating badge pop scale per segment (1.22 -> 1.28 -> 1.38).
            _badgePopPeakScale = segmentIndex >= 3 ? 1.38f : (segmentIndex == 2 ? 1.28f : 1.22f);
            _badgePopDuration = segmentIndex >= 3 ? 0.28f : 0.20f;
            _badgePopTimer = _badgePopDuration;

            if (segmentIndex >= 3 && starburstTransform != null)
            {
                bool reduceMotion = upgradeManager != null && upgradeManager.SaveData != null && upgradeManager.SaveData.reduceMotion;
                if (!reduceMotion)
                {
                    _starburstActive = true;
                    starburstTransform.gameObject.SetActive(true);
                }
            }
        }

        private UIPaletteTheme ActiveTheme()
        {
            bool cb = upgradeManager != null && upgradeManager.SaveData != null && upgradeManager.SaveData.colorblindMode;
            return uiPalette != null ? uiPalette.GetTheme(cb) : (cb ? UIPaletteTheme.Colorblind : UIPaletteTheme.Standard);
        }

        private void ApplyMultiplierProgress(float fill01, int segmentsFilled)
        {
            UIPaletteTheme theme = ActiveTheme();

            if (segmentFillImages != null)
            {
                float scaled = Mathf.Clamp01(fill01) * 3f;
                for (int i = 0; i < segmentFillImages.Length; i++)
                {
                    Image segImg = segmentFillImages[i];
                    if (segImg == null) continue;

                    float segFill = Mathf.Clamp01(scaled - i);
                    segImg.fillAmount = segFill;
                    segImg.color = i == 0 ? theme.chargeSeg1Good : (i == 1 ? theme.chargeSeg2Great : theme.chargeSeg3Perfect);
                }
            }

            if (segmentsFilled != _lastDisplayedSegments)
            {
                _lastDisplayedSegments = segmentsFilled;
                if (coinMultText != null)
                {
                    Color tierColor = segmentsFilled >= 3 ? theme.chargeSeg3Perfect
                        : (segmentsFilled == 2 ? theme.chargeSeg2Great
                        : (segmentsFilled == 1 ? theme.chargeSeg1Good : theme.chargeWeak));

                    if (chargeConfig != null)
                    {
                        ChargeTierDefinition def = chargeConfig.GetTierDefinition(segmentsFilled);
                        coinMultText.SetText(string.IsNullOrEmpty(def.badgeText) ? "x1.0" : def.badgeText);
                        coinMultText.color = tierColor;
                    }
                    else
                    {
                        string label = segmentsFilled >= 3 ? "x2.0!" : (segmentsFilled == 2 ? "x1.5" : (segmentsFilled == 1 ? "x1.25" : "x1.0"));
                        coinMultText.SetText(label);
                        coinMultText.color = tierColor;
                    }
                }
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (greenZoneGlow != null)
            {
                float target = _inGreen ? 1f : 0f;
                if (!Mathf.Approximately(_glowAlpha, target))
                {
                    _glowAlpha = Mathf.MoveTowards(_glowAlpha, target, dt * 6f);
                    ApplyGlowAlpha(_glowAlpha);
                }
            }

            if (_badgePopTimer > 0f && coinMultBadgeTransform != null)
            {
                _badgePopTimer = Mathf.Max(0f, _badgePopTimer - dt);
                float t = 1f - (_badgePopTimer / Mathf.Max(0.01f, _badgePopDuration));
                float scale = Mathf.LerpUnclamped(_badgePopPeakScale, 1f, EaseOutBack(t));
                coinMultBadgeTransform.localScale = new Vector3(scale, scale, 1f);
                if (_badgePopTimer <= 0f)
                {
                    coinMultBadgeTransform.localScale = Vector3.one;
                }
            }

            if (_starburstActive && starburstTransform != null)
            {
                starburstTransform.Rotate(0f, 0f, -45f * dt);
            }
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float x = Mathf.Clamp01(t) - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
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
