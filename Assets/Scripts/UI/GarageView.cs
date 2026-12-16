using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;

namespace LaunchYourCar.UI
{
    public class GarageView : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private UpgradeManager upgradeManager;

        [Header("Events")]
        [SerializeField] private EconomyEventsSO economyEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        [Header("Top Bar & Actions")]
        [SerializeField] private TMP_Text totalCoinsText;
        [SerializeField] private TMP_Text bestDistanceText;
        [SerializeField] private Button launchButton;
        [SerializeField] private Button settingsButton;

        [Header("Upgrade Cards")]
        [SerializeField] private UpgradeCardView[] upgradeCards;

        private int _lastCoins = -1;
        private int _lastBest = -1;

        private void OnEnable()
        {
            if (launchButton != null) launchButton.onClick.AddListener(HandleLaunchClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(HandleSettingsClicked);

            if (upgradeCards != null)
            {
                for (int i = 0; i < upgradeCards.Length; i++)
                {
                    if (upgradeCards[i] != null)
                    {
                        upgradeCards[i].Bind(upgradeCards[i].UpgradeId, HandleCardBuyClicked);
                    }
                }
            }

            if (economyEvents != null)
            {
                economyEvents.CoinsChanged += HandleCoinsChanged;
                economyEvents.BestDistanceChanged += HandleBestDistanceChanged;
                economyEvents.UpgradePurchased += HandleUpgradePurchased;
            }

            RefreshAll();
        }

        private void OnDisable()
        {
            if (launchButton != null) launchButton.onClick.RemoveListener(HandleLaunchClicked);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(HandleSettingsClicked);

            if (economyEvents != null)
            {
                economyEvents.CoinsChanged -= HandleCoinsChanged;
                economyEvents.BestDistanceChanged -= HandleBestDistanceChanged;
                economyEvents.UpgradePurchased -= HandleUpgradePurchased;
            }
        }

        public void RefreshAll()
        {
            if (upgradeManager == null) return;

            UpdateCoinsDisplay(upgradeManager.Coins);
            HandleBestDistanceChanged(upgradeManager.BestDistanceMeters);
            RefreshCards();
        }

        private void RefreshCards()
        {
            if (upgradeManager == null || upgradeCards == null) return;

            for (int i = 0; i < upgradeCards.Length; i++)
            {
                UpgradeCardView card = upgradeCards[i];
                if (card == null) continue;

                if (upgradeManager.TryGetDisplayInfo(card.UpgradeId, out UpgradeDisplayInfo info))
                {
                    card.SetDisplay(info);
                }
            }
        }

        private void HandleCoinsChanged(int coins)
        {
            UpdateCoinsDisplay(coins);
            RefreshCards();
        }

        private void UpdateCoinsDisplay(int coins)
        {
            if (coins == _lastCoins) return;
            _lastCoins = coins;
            if (totalCoinsText != null) totalCoinsText.SetText("{0}", coins);
        }

        private void HandleBestDistanceChanged(int bestMeters)
        {
            if (bestMeters == _lastBest) return;
            _lastBest = bestMeters;
            if (bestDistanceText != null) bestDistanceText.SetText("{0} m", bestMeters);
        }

        private void HandleUpgradePurchased(string upgradeId, int _)
        {
            RefreshCards();
            if (upgradeCards == null) return;

            for (int i = 0; i < upgradeCards.Length; i++)
            {
                if (upgradeCards[i] != null && upgradeCards[i].UpgradeId == upgradeId)
                {
                    upgradeCards[i].PlayPurchasePunch();
                    break;
                }
            }
        }

        private void HandleCardBuyClicked(string upgradeId)
        {
            uiRequests?.RaiseUpgradeBuy(upgradeId);
        }

        private void HandleLaunchClicked()
        {
            uiRequests?.RaiseLaunchFromGarage();
        }

        private void HandleSettingsClicked()
        {
            uiRequests?.RaiseSettings();
        }
    }
}
