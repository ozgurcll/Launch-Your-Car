using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using LaunchYourCar.Core;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;

namespace LaunchYourCar.UI
{
    public class ResultsModalView : MonoBehaviour, IPointerClickHandler
    {
        [Header("Dependencies")]
        [SerializeField] private UpgradeManager upgradeManager;

        [Header("Events")]
        [SerializeField] private EconomyEventsSO economyEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        [Header("Header & Distance")]
        [SerializeField] private Image tierBannerImage;
        [SerializeField] private TMP_Text tierTitleText;
        [SerializeField] private TMP_Text distanceResultText;
        [SerializeField] private TMP_Text bestDistanceText;
        [SerializeField] private GameObject newBestBadge;
        [SerializeField] private Transform starburstTransform;
        [SerializeField] private Sprite weakBannerSprite;
        [SerializeField] private Sprite goodBannerSprite;
        [SerializeField] private Sprite greatBannerSprite;
        [SerializeField] private Sprite perfectBannerSprite;

        [Header("Breakdown")]
        [SerializeField] private TMP_Text distanceCoinsText;
        [SerializeField] private TMP_Text pickupCoinsText;
        [SerializeField] private GameObject bonusRowObject;
        [SerializeField] private TMP_Text bonusCoinsText;
        [SerializeField] private TMP_Text totalCoinsText;

        [Header("Suggested Upgrade")]
        [SerializeField] private GameObject suggestedCardRoot;
        [SerializeField] private Image suggestedIconImage;
        [SerializeField] private TMP_Text suggestedNameText;
        [SerializeField] private TMP_Text suggestedDescText;
        [SerializeField] private Button quickUpgradeButton;
        [SerializeField] private TMP_Text quickUpgradeCostText;

        [Header("Actions")]
        [SerializeField] private Button launchAgainButton;
        [SerializeField] private Button garageButton;

        [Header("VFX")]
        [SerializeField] private ParticleSystem newBestConfettiVfx;

        [Header("Animation")]
        [SerializeField, Min(0.1f)] private float countUpDuration = 1.0f;

        private RunResult _currentResult;
        private string _suggestedUpgradeId;
        private float _countTimer;
        private bool _counting;
        private int _lastDisplayedDist = -1;

        private void OnEnable()
        {
            if (launchAgainButton != null) launchAgainButton.onClick.AddListener(HandleLaunchAgain);
            if (garageButton != null) garageButton.onClick.AddListener(HandleGarage);
            if (quickUpgradeButton != null) quickUpgradeButton.onClick.AddListener(HandleQuickUpgrade);

            if (economyEvents != null)
            {
                economyEvents.CoinsChanged += HandleEconomyChanged;
                economyEvents.UpgradePurchased += HandleUpgradePurchased;
            }
        }

        private void OnDisable()
        {
            if (launchAgainButton != null) launchAgainButton.onClick.RemoveListener(HandleLaunchAgain);
            if (garageButton != null) garageButton.onClick.RemoveListener(HandleGarage);
            if (quickUpgradeButton != null) quickUpgradeButton.onClick.RemoveListener(HandleQuickUpgrade);

            if (economyEvents != null)
            {
                economyEvents.CoinsChanged -= HandleEconomyChanged;
                economyEvents.UpgradePurchased -= HandleUpgradePurchased;
            }

            if (newBestConfettiVfx != null)
            {
                newBestConfettiVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        public void PresentResult(RunResult result)
        {
            _currentResult = result;
            _suggestedUpgradeId = result.SuggestedUpgradeId;
            _countTimer = 0f;
            _counting = true;
            _lastDisplayedDist = -1;

            ApplyTierBanner(result.LaunchTier);

            if (newBestBadge != null) newBestBadge.SetActive(result.IsNewBest);
            if (starburstTransform != null) starburstTransform.gameObject.SetActive(result.IsNewBest);
            if (bestDistanceText != null) bestDistanceText.SetText("BEST {0} m", result.BestDistanceMeters);

            if (newBestConfettiVfx != null)
            {
                if (result.IsNewBest) newBestConfettiVfx.Play();
                else newBestConfettiVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (distanceCoinsText != null) distanceCoinsText.SetText("+{0}", result.DistanceCoins);
            if (pickupCoinsText != null) pickupCoinsText.SetText("+{0}", result.PickupCoins);

            bool hasBonus = result.BonusCoins > 0;
            if (bonusRowObject != null) bonusRowObject.SetActive(hasBonus);
            if (hasBonus && bonusCoinsText != null) bonusCoinsText.SetText("+{0}", result.BonusCoins);

            if (totalCoinsText != null) totalCoinsText.SetText("+{0}", result.TotalCoins);

            RefreshSuggestedUpgrade();
            UpdateDistanceCounter(0);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!_counting) return;
            _counting = false;
            UpdateDistanceCounter(_currentResult.DistanceMeters);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (starburstTransform != null && starburstTransform.gameObject.activeSelf)
            {
                starburstTransform.Rotate(0f, 0f, 45f * dt);
            }

            if (_counting)
            {
                _countTimer += dt;
                float t = Mathf.Clamp01(_countTimer / countUpDuration);
                float eased = 1f - (1f - t) * (1f - t);
                int value = Mathf.RoundToInt(Mathf.Lerp(0f, _currentResult.DistanceMeters, eased));
                UpdateDistanceCounter(value);

                if (t >= 1f)
                {
                    _counting = false;
                    UpdateDistanceCounter(_currentResult.DistanceMeters);
                }
            }
        }

        private void UpdateDistanceCounter(int meters)
        {
            if (meters == _lastDisplayedDist) return;
            _lastDisplayedDist = meters;
            if (distanceResultText != null) distanceResultText.SetText("{0} m", meters);
        }

        private void ApplyTierBanner(LaunchTier tier)
        {
            if (tierBannerImage != null)
            {
                tierBannerImage.sprite = tier switch
                {
                    LaunchTier.Weak => weakBannerSprite,
                    LaunchTier.Good => goodBannerSprite,
                    LaunchTier.Great => greatBannerSprite,
                    LaunchTier.Perfect => perfectBannerSprite,
                    _ => goodBannerSprite
                };
            }

            if (tierTitleText != null)
            {
                string title = tier switch
                {
                    LaunchTier.Weak => "WEAK",
                    LaunchTier.Good => "GOOD!",
                    LaunchTier.Great => "GREAT!",
                    LaunchTier.Perfect => "PERFECT!",
                    _ => "RUN COMPLETE"
                };
                tierTitleText.SetText(title);
            }
        }

        private void RefreshSuggestedUpgrade()
        {
            if (suggestedCardRoot == null || upgradeManager == null) return;

            if (string.IsNullOrEmpty(_suggestedUpgradeId))
            {
                _suggestedUpgradeId = upgradeManager.GetCheapestUpgradeId();
            }

            if (string.IsNullOrEmpty(_suggestedUpgradeId) ||
                !upgradeManager.TryGetDisplayInfo(_suggestedUpgradeId, out UpgradeDisplayInfo info) ||
                info.IsMaxed)
            {
                suggestedCardRoot.SetActive(false);
                return;
            }

            suggestedCardRoot.SetActive(true);
            if (suggestedIconImage != null && info.Icon != null) suggestedIconImage.sprite = info.Icon;
            if (suggestedNameText != null) suggestedNameText.text = $"{info.DisplayName}  Lv.{info.Level + 1}";
            if (suggestedDescText != null) suggestedDescText.SetText("Lv. {0}/{1}", info.Level, info.MaxLevel);
            if (quickUpgradeCostText != null) quickUpgradeCostText.SetText("{0}", info.NextCost);
            if (quickUpgradeButton != null) quickUpgradeButton.interactable = info.CanAfford;
        }

        private void HandleEconomyChanged(int _) => RefreshSuggestedUpgrade();

        private void HandleUpgradePurchased(string _, int __)
        {
            _suggestedUpgradeId = upgradeManager != null ? upgradeManager.GetCheapestUpgradeId() : null;
            RefreshSuggestedUpgrade();
        }

        private void HandleQuickUpgrade()
        {
            if (!string.IsNullOrEmpty(_suggestedUpgradeId))
            {
                uiRequests?.RaiseUpgradeBuy(_suggestedUpgradeId);
            }
        }

        private void HandleLaunchAgain() => uiRequests?.RaiseLaunchAgain();
        private void HandleGarage() => uiRequests?.RaiseReturnToGarage();
    }
}
