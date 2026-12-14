using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;

namespace LaunchYourCar.UI
{
    public class DrivingHUDView : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private UpgradeManager upgradeManager;

        [Header("Events")]
        [SerializeField] private RunEventsSO runEvents;
        [SerializeField] private EconomyEventsSO economyEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        [Header("Distance & Coins")]
        [SerializeField] private TMP_Text distanceText;
        [SerializeField] private TMP_Text coinsText;

        [Header("Fuel")]
        [SerializeField] private Image fuelFillImage;
        [SerializeField] private Image fuelIconImage;
        [SerializeField] private Color fuelHighColor = new Color(0.224f, 0.827f, 0.325f, 1f);
        [SerializeField] private Color fuelMidColor = new Color(1f, 0.839f, 0f, 1f);
        [SerializeField] private Color fuelLowColor = new Color(0.898f, 0.224f, 0.208f, 1f);

        [Header("Nitro")]
        [SerializeField] private Button nitroButton;
        [SerializeField] private TMP_Text nitroChargesText;
        [SerializeField] private GameObject nitroGlowObject;
        [SerializeField] private Button nitroRefillButton;
        [SerializeField] private TMP_Text nitroRefillCostText;

        [Header("Extra Fuel & Actions")]
        [SerializeField] private Button extraFuelButton;
        [SerializeField] private TMP_Text extraFuelLabelText;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button endRunButton;
        [SerializeField] private HoldToConfirmButton endRunHoldConfirm;

        [Header("Zone Banner")]
        [SerializeField] private GameObject zoneBannerRoot;
        [SerializeField] private TMP_Text zoneNameText;
        [SerializeField] private float zoneBannerDuration = 2.2f;

        private int _lastDistance = -1;
        private int _lastCoins = -1;
        private float _fuel01 = 1f;
        private bool _nitroActive;
        private float _zoneBannerTimer;
        private float _distancePunchTimer;
        private Vector3 _distanceBaseScale = Vector3.one;

        private void Awake()
        {
            if (distanceText != null) _distanceBaseScale = distanceText.transform.localScale;
        }

        private void OnEnable()
        {
            if (nitroButton != null) nitroButton.onClick.AddListener(HandleNitroClicked);
            if (nitroRefillButton != null) nitroRefillButton.onClick.AddListener(HandleNitroRefillClicked);
            if (extraFuelButton != null) extraFuelButton.onClick.AddListener(HandleExtraFuelClicked);
            if (pauseButton != null) pauseButton.onClick.AddListener(HandlePauseClicked);

            if (endRunHoldConfirm != null)
            {
                endRunHoldConfirm.Confirmed += HandleEndRunConfirmed;
            }
            else if (endRunButton != null)
            {
                endRunButton.onClick.AddListener(HandleEndRunConfirmed);
            }

            if (runEvents != null)
            {
                runEvents.DistanceChanged += HandleDistanceChanged;
                runEvents.FuelChanged += HandleFuelChanged;
                runEvents.NitroStateChanged += HandleNitroStateChanged;
                runEvents.NitroRefillAvailabilityChanged += HandleNitroRefillChanged;
                runEvents.ExtraFuelOfferChanged += HandleExtraFuelOfferChanged;
                runEvents.ZoneEntered += HandleZoneEntered;
                runEvents.MilestoneReached += HandleMilestoneReached;
            }

            if (economyEvents != null)
            {
                economyEvents.CoinsChanged += HandleCoinsChanged;
            }

            if (zoneBannerRoot != null) zoneBannerRoot.SetActive(false);
            if (extraFuelButton != null) extraFuelButton.gameObject.SetActive(false);
            if (nitroRefillButton != null) nitroRefillButton.gameObject.SetActive(false);
            if (nitroGlowObject != null) nitroGlowObject.SetActive(false);

            if (upgradeManager != null)
            {
                HandleCoinsChanged(upgradeManager.Coins);
            }
        }

        private void OnDisable()
        {
            if (nitroButton != null) nitroButton.onClick.RemoveListener(HandleNitroClicked);
            if (nitroRefillButton != null) nitroRefillButton.onClick.RemoveListener(HandleNitroRefillClicked);
            if (extraFuelButton != null) extraFuelButton.onClick.RemoveListener(HandleExtraFuelClicked);
            if (pauseButton != null) pauseButton.onClick.RemoveListener(HandlePauseClicked);

            if (endRunHoldConfirm != null)
            {
                endRunHoldConfirm.Confirmed -= HandleEndRunConfirmed;
            }
            else if (endRunButton != null)
            {
                endRunButton.onClick.RemoveListener(HandleEndRunConfirmed);
            }

            if (runEvents != null)
            {
                runEvents.DistanceChanged -= HandleDistanceChanged;
                runEvents.FuelChanged -= HandleFuelChanged;
                runEvents.NitroStateChanged -= HandleNitroStateChanged;
                runEvents.NitroRefillAvailabilityChanged -= HandleNitroRefillChanged;
                runEvents.ExtraFuelOfferChanged -= HandleExtraFuelOfferChanged;
                runEvents.ZoneEntered -= HandleZoneEntered;
                runEvents.MilestoneReached -= HandleMilestoneReached;
            }

            if (economyEvents != null)
            {
                economyEvents.CoinsChanged -= HandleCoinsChanged;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (fuelIconImage != null)
            {
                if (_fuel01 < 0.15f)
                {
                    float pulse = 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 18.85f);
                    Color c = fuelLowColor;
                    c.a = pulse;
                    fuelIconImage.color = c;
                    fuelIconImage.transform.localScale = Vector3.one * (1f + (1f - pulse) * 0.25f);
                }
                else
                {
                    fuelIconImage.color = Color.white;
                    fuelIconImage.transform.localScale = Vector3.one;
                }
            }

            if (_nitroActive && nitroButton != null)
            {
                float s = 1f + 0.04f * Mathf.Sin(Time.unscaledTime * 25f);
                nitroButton.transform.localScale = new Vector3(s, s, 1f);
            }
            else if (nitroButton != null)
            {
                nitroButton.transform.localScale = Vector3.one;
            }

            if (_zoneBannerTimer > 0f && zoneBannerRoot != null)
            {
                _zoneBannerTimer -= dt;
                if (_zoneBannerTimer <= 0f)
                {
                    zoneBannerRoot.SetActive(false);
                }
            }

            if (_distancePunchTimer > 0f && distanceText != null)
            {
                _distancePunchTimer = Mathf.Max(0f, _distancePunchTimer - dt);
                float t = 1f - (_distancePunchTimer / 0.25f);
                float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.2f;
                distanceText.transform.localScale = _distanceBaseScale * s;
            }
        }

        private void HandleDistanceChanged(int meters)
        {
            if (meters == _lastDistance) return;
            _lastDistance = meters;
            if (distanceText != null) distanceText.SetText("{0:N0} m", meters);
        }

        private void HandleCoinsChanged(int coins)
        {
            if (coins == _lastCoins) return;
            _lastCoins = coins;
            if (coinsText != null) coinsText.SetText("{0:N0}", coins);
        }

        private void HandleFuelChanged(float normalized01, float _)
        {
            _fuel01 = Mathf.Clamp01(normalized01);
            if (fuelFillImage == null) return;

            fuelFillImage.fillAmount = _fuel01;
            if (_fuel01 > 0.35f) fuelFillImage.color = fuelHighColor;
            else if (_fuel01 > 0.15f) fuelFillImage.color = fuelMidColor;
            else fuelFillImage.color = fuelLowColor;
        }

        private void HandleNitroStateChanged(int charges, int maxCharges, bool isActive)
        {
            _nitroActive = isActive;

            if (nitroButton != null)
            {
                nitroButton.gameObject.SetActive(maxCharges > 0);
                nitroButton.interactable = charges > 0 && !isActive;
            }

            if (nitroChargesText != null)
            {
                nitroChargesText.SetText("x{0}", charges);
            }

            if (nitroGlowObject != null)
            {
                nitroGlowObject.SetActive(isActive);
            }
        }

        private void HandleNitroRefillChanged(bool visible, int cost)
        {
            if (nitroRefillButton != null)
            {
                nitroRefillButton.gameObject.SetActive(visible);
            }

            if (visible && nitroRefillCostText != null)
            {
                nitroRefillCostText.SetText("{0}", cost);
            }
        }

        private void HandleExtraFuelOfferChanged(bool visible, float extraSeconds)
        {
            if (extraFuelButton != null)
            {
                extraFuelButton.gameObject.SetActive(visible);
            }

            if (visible && extraFuelLabelText != null)
            {
                extraFuelLabelText.SetText("+{0:0.0}s FUEL", extraSeconds);
            }
        }

        private void HandleZoneEntered(string _, string displayName, int __)
        {
            if (zoneBannerRoot == null) return;
            zoneBannerRoot.SetActive(true);
            _zoneBannerTimer = zoneBannerDuration;
            if (zoneNameText != null) zoneNameText.text = $"~ {displayName} ~";
        }

        private void HandleMilestoneReached(int _, int __)
        {
            _distancePunchTimer = 0.25f;
        }

        private void HandleNitroClicked() => uiRequests?.RaiseNitroActivate();
        private void HandleNitroRefillClicked() => uiRequests?.RaiseNitroRefill();
        private void HandleExtraFuelClicked() => uiRequests?.RaiseExtraFuelAd();
        private void HandlePauseClicked() => uiRequests?.RaisePause();
        private void HandleEndRunConfirmed() => uiRequests?.RaiseEndRun();
    }
}
