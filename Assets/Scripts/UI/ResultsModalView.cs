using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using LaunchYourCar.Core;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;
using LaunchYourCar.Data;

namespace LaunchYourCar.UI
{
    public class ResultsModalView : MonoBehaviour, IPointerClickHandler
    {
        [Header("Dependencies")]
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private MissionManager missionManager;
        [SerializeField] private SkillTreeManager skillTreeManager;
        [SerializeField] private SkillTreeView skillTreeView;

        [Header("Events")]
        [SerializeField] private EconomyEventsSO economyEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        [Header("Header & Distance")]
        [SerializeField] private Image tierBannerImage;
        [SerializeField] private TMP_Text tierTitleText;
        [SerializeField] private TMP_Text distanceResultText;
        [SerializeField] private TMP_Text bestDistanceText;
        [SerializeField] private TMP_Text nextGoalText;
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

        [Header("Actions & v1.0 Banners")]
        [SerializeField] private Button launchAgainButton;
        [SerializeField] private Button garageButton;
        [SerializeField] private GameObject garageNotifyDot;
        [SerializeField] private Button doubleCoinsButton;
        [SerializeField] private TMP_Text doubleCoinsLabelText;
        [SerializeField] private GameObject newCarUnlockedBanner;
        [SerializeField] private TMP_Text newCarUnlockedText;

        [Header("VFX")]
        [SerializeField] private ParticleSystem newBestConfettiVfx;

        [Header("Animation")]
        [SerializeField, Min(0.1f)] private float countUpDuration = 1.0f;

        private RunResult _currentResult;
        private string _suggestedUpgradeId;
        private float _countTimer;
        private bool _counting;
        private int _lastDisplayedDist = -1;
        private RectTransform _panelRect;
        private Vector2 _panelRestSize;

        private void Awake()
        {
            if (skillTreeView == null) skillTreeView = transform.root.GetComponentInChildren<SkillTreeView>(true);
            if (suggestedCardRoot != null) _panelRect = suggestedCardRoot.transform.parent as RectTransform;
            if (_panelRect != null) _panelRestSize = _panelRect.sizeDelta;
        }

        private void OnEnable()
        {
            if (launchAgainButton != null) launchAgainButton.onClick.AddListener(HandleLaunchAgain);
            if (garageButton != null) garageButton.onClick.AddListener(HandleGarage);
            if (quickUpgradeButton != null) quickUpgradeButton.onClick.AddListener(HandleQuickUpgrade);
            if (doubleCoinsButton != null) doubleCoinsButton.onClick.AddListener(HandleDoubleCoinsClicked);

            if (economyEvents != null)
            {
                economyEvents.CoinsChanged += HandleEconomyChanged;
                economyEvents.SkillNodePurchased += HandleSkillNodePurchased;
                economyEvents.DoubleCoinsGranted += HandleDoubleCoinsGranted;
            }
        }

        private void OnDisable()
        {
            if (launchAgainButton != null) launchAgainButton.onClick.RemoveListener(HandleLaunchAgain);
            if (garageButton != null) garageButton.onClick.RemoveListener(HandleGarage);
            if (quickUpgradeButton != null) quickUpgradeButton.onClick.RemoveListener(HandleQuickUpgrade);
            if (doubleCoinsButton != null) doubleCoinsButton.onClick.RemoveListener(HandleDoubleCoinsClicked);

            if (economyEvents != null)
            {
                economyEvents.CoinsChanged -= HandleEconomyChanged;
                economyEvents.SkillNodePurchased -= HandleSkillNodePurchased;
                economyEvents.DoubleCoinsGranted -= HandleDoubleCoinsGranted;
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
            if (bestDistanceText != null) bestDistanceText.SetText(Localization.Get("BEST {0} m"), result.BestDistanceMeters);
            RefreshNextGoal(result);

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
            RefreshPanelHeight(hasBonus);

            if (totalCoinsText != null) totalCoinsText.SetText("+{0}", result.TotalCoins);

            bool canDouble = result.DoubleAdEligibleCoins > 0;
            if (doubleCoinsButton != null)
            {
                doubleCoinsButton.gameObject.SetActive(canDouble);
                doubleCoinsButton.interactable = canDouble;
            }
            if (canDouble && doubleCoinsLabelText != null)
            {
                doubleCoinsLabelText.SetText(Localization.Get("2x COINS (+{0})"), result.DoubleAdEligibleCoins);
            }

            bool hasNewCar = !string.IsNullOrEmpty(result.NewlyUnlockedCarName);
            if (newCarUnlockedBanner != null) newCarUnlockedBanner.SetActive(hasNewCar);
            if (hasNewCar && newCarUnlockedText != null)
            {
                newCarUnlockedText.text = Localization.Format("NEW CAR UNLOCKED!\n{0}", Localization.Get(result.NewlyUnlockedCarName));
            }

            if (garageNotifyDot != null)
            {
                bool notify = hasNewCar ||
                              (upgradeManager != null && upgradeManager.HasAnyAffordableUnlockedVehicle()) ||
                              (missionManager != null && missionManager.HasAnyClaimableMission());
                garageNotifyDot.SetActive(notify);
            }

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
                    LaunchTier.Weak => Localization.Get("WEAK"),
                    LaunchTier.Good => Localization.Get("GOOD!"),
                    LaunchTier.Great => Localization.Get("GREAT!"),
                    LaunchTier.Perfect => Localization.Get("PERFECT!"),
                    _ => Localization.Get("RUN COMPLETE")
                };
                tierTitleText.SetText(title);
            }
        }

        private void RefreshNextGoal(RunResult result)
        {
            if (nextGoalText == null) return;

            int remaining = result.NextGoalRemainingMeters;
            bool hasGoal = remaining > 0;
            nextGoalText.gameObject.SetActive(hasGoal);
            if (!hasGoal) return;

            if (!string.IsNullOrEmpty(result.NextGoalCarName))
            {
                nextGoalText.text = Localization.Format("{0} m TO UNLOCK {1}", remaining, Localization.Get(result.NextGoalCarName));
            }
            else
            {
                nextGoalText.SetText(Localization.Get("{0} m TO +{1} COINS"), remaining, result.NextGoalRewardCoins);
            }
        }

        // Upper rows hang from the panel top and the card/buttons from its bottom: a hidden bonus row shrinks the panel by one row.
        private void RefreshPanelHeight(bool hasBonus)
        {
            if (_panelRect == null || bonusRowObject == null) return;

            float hiddenHeight = 0f;
            if (!hasBonus)
            {
                hiddenHeight = ((RectTransform)bonusRowObject.transform).rect.height;
                VerticalLayoutGroup list = bonusRowObject.GetComponentInParent<VerticalLayoutGroup>(true);
                if (list != null) hiddenHeight += list.spacing;
            }
            _panelRect.sizeDelta = _panelRestSize - new Vector2(0f, hiddenHeight);
        }

        private void RefreshSuggestedUpgrade()
        {
            if (suggestedCardRoot == null || skillTreeManager == null || skillTreeManager.Catalog == null)
            {
                if (suggestedCardRoot != null) suggestedCardRoot.SetActive(false);
                return;
            }

            _suggestedUpgradeId = skillTreeManager.FindCheapestSuggestedNodeId();
            if (string.IsNullOrEmpty(_suggestedUpgradeId))
            {
                suggestedCardRoot.SetActive(false);
                return;
            }

            LaunchYourCar.Data.SkillNodeDefinition def = skillTreeManager.Catalog.FindNode(_suggestedUpgradeId);
            if (def == null)
            {
                suggestedCardRoot.SetActive(false);
                return;
            }

            int lvl = skillTreeManager.GetNodeLevel(def.id);
            int cost = skillTreeManager.GetNodeCost(def.id);
            bool canAfford = skillTreeManager.CanBuyNode(def.id);

            suggestedCardRoot.SetActive(true);
            if (suggestedIconImage != null && skillTreeView != null)
            {
                Sprite icon = skillTreeView.FindNodeIcon(def.id);
                suggestedIconImage.enabled = icon != null;
                suggestedIconImage.sprite = icon;
            }
            if (suggestedNameText != null) suggestedNameText.text = Localization.Get(def.displayName);
            if (suggestedDescText != null) suggestedDescText.SetText(Localization.Get("Lv. {0}/{1}"), lvl, def.maxLevel);
            if (quickUpgradeCostText != null) quickUpgradeCostText.SetText("{0}", cost);
            if (quickUpgradeButton != null) quickUpgradeButton.interactable = canAfford;
        }

        private void HandleEconomyChanged(int _) => RefreshSuggestedUpgrade();

        private void HandleSkillNodePurchased(string _, int __)
        {
            RefreshSuggestedUpgrade();
        }

        private void HandleQuickUpgrade()
        {
            if (!string.IsNullOrEmpty(_suggestedUpgradeId))
            {
                uiRequests?.RaiseSkillNodeBuy(_suggestedUpgradeId);
            }
        }

        private void HandleDoubleCoinsGranted(int bonusCoins)
        {
            if (doubleCoinsButton != null) doubleCoinsButton.gameObject.SetActive(false);
            if (totalCoinsText != null) totalCoinsText.SetText("+{0}", _currentResult.TotalCoins + bonusCoins);
        }

        private void HandleDoubleCoinsClicked() => uiRequests?.RaiseResultsDoubleCoinsAd();
        private void HandleLaunchAgain() => uiRequests?.RaiseLaunchAgain();
        private void HandleGarage() => uiRequests?.RaiseReturnToGarage();
    }
}
