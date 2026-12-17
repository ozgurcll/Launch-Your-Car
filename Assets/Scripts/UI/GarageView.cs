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
        [SerializeField] private MissionManager missionManager;
        [SerializeField] private SkillTreeManager skillTreeManager;
        [SerializeField] private PrestigeManager prestigeManager;
        [SerializeField] private Vehicle.VehicleVisualHost vehicleVisualHost;

        [Header("Events")]
        [SerializeField] private EconomyEventsSO economyEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        [Header("Top Bar & Actions")]
        [SerializeField] private TMP_Text totalCoinsText;
        [SerializeField] private TMP_Text bestDistanceText;
        [SerializeField] private Button launchButton;
        [SerializeField] private Button settingsButton;

        [Header("Action Dock & Separate Panels")]
        [SerializeField] private Button tabUpgradesButton;
        [SerializeField] private Button tabCarsButton;
        [SerializeField] private Button tabMissionsButton;
        [SerializeField] private Button closeCarsButton;
        [SerializeField] private Button closeMissionsButton;
        [SerializeField] private Button missionsDimmerButton;
        [SerializeField] private GameObject tabCarsContent;
        [SerializeField] private GameObject tabMissionsContent;
        [SerializeField] private GameObject upgradesNotifyDot;
        [SerializeField] private GameObject carsNotifyDot;
        [SerializeField] private GameObject missionsNotifyDot;

        private int _lastCoins = -1;
        private int _lastBest = -1;

        private void OnEnable()
        {
            if (launchButton != null) launchButton.onClick.AddListener(HandleLaunchClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(HandleSettingsClicked);
            if (tabUpgradesButton != null) tabUpgradesButton.onClick.AddListener(HandleOpenSkillTreeClicked);
            if (tabCarsButton != null) tabCarsButton.onClick.AddListener(() => SelectTab(1));
            if (tabMissionsButton != null) tabMissionsButton.onClick.AddListener(() => SelectTab(2));
            if (closeCarsButton != null) closeCarsButton.onClick.AddListener(CloseAllSubPanels);
            if (closeMissionsButton != null) closeMissionsButton.onClick.AddListener(CloseAllSubPanels);
            if (missionsDimmerButton != null) missionsDimmerButton.onClick.AddListener(CloseAllSubPanels);

            if (economyEvents != null)
            {
                economyEvents.CoinsChanged += HandleCoinsChanged;
                economyEvents.BestDistanceChanged += HandleBestDistanceChanged;
                economyEvents.MissionsChanged += RefreshNotifyDots;
                economyEvents.VehiclePurchased += HandleVehicleUpdated;
                economyEvents.PrestigeCompleted += HandlePrestigeUpdated;
            }

            CloseAllSubPanels();
            RefreshAll();
        }

        private void OnDisable()
        {
            if (launchButton != null) launchButton.onClick.RemoveListener(HandleLaunchClicked);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(HandleSettingsClicked);
            if (tabUpgradesButton != null) tabUpgradesButton.onClick.RemoveAllListeners();
            if (tabCarsButton != null) tabCarsButton.onClick.RemoveAllListeners();
            if (tabMissionsButton != null) tabMissionsButton.onClick.RemoveAllListeners();
            if (closeCarsButton != null) closeCarsButton.onClick.RemoveListener(CloseAllSubPanels);
            if (closeMissionsButton != null) closeMissionsButton.onClick.RemoveListener(CloseAllSubPanels);
            if (missionsDimmerButton != null) missionsDimmerButton.onClick.RemoveListener(CloseAllSubPanels);

            if (economyEvents != null)
            {
                economyEvents.CoinsChanged -= HandleCoinsChanged;
                economyEvents.BestDistanceChanged -= HandleBestDistanceChanged;
                economyEvents.MissionsChanged -= RefreshNotifyDots;
                economyEvents.VehiclePurchased -= HandleVehicleUpdated;
                economyEvents.PrestigeCompleted -= HandlePrestigeUpdated;
            }

            uiRequests?.RaiseCarShopOpenStateChanged(false);
        }

        public bool TryCloseOpenSubPanel()
        {
            bool anyOpen = (tabCarsContent != null && tabCarsContent.activeSelf) ||
                           (tabMissionsContent != null && tabMissionsContent.activeSelf);
            if (!anyOpen) return false;
            CloseAllSubPanels();
            return true;
        }

        public void CloseAllSubPanels()
        {
            SelectTab(-1);
        }

        public void SelectTab(int tabIndex)
        {
            bool carsOpen = tabIndex == 1;
            if (tabCarsContent != null) tabCarsContent.SetActive(carsOpen);
            if (tabMissionsContent != null) tabMissionsContent.SetActive(tabIndex == 2);

            uiRequests?.RaiseCarShopOpenStateChanged(carsOpen);

            if (!carsOpen)
            {
                vehicleVisualHost?.RestoreEquippedVehicle();
            }
        }

        public void RefreshAll()
        {
            if (upgradeManager == null) return;

            UpdateCoinsDisplay(upgradeManager.Coins);
            HandleBestDistanceChanged(upgradeManager.BestDistanceMeters);
            RefreshNotifyDots();
        }

        private void RefreshNotifyDots()
        {
            if (upgradesNotifyDot != null)
            {
                bool skillReady = (skillTreeManager != null && skillTreeManager.HasAnyAffordableNode()) ||
                                  (prestigeManager != null && prestigeManager.CanPrestige);
                upgradesNotifyDot.SetActive(skillReady);
            }

            if (carsNotifyDot != null && upgradeManager != null)
            {
                carsNotifyDot.SetActive(upgradeManager.HasAnyAffordableUnlockedVehicle());
            }

            if (missionsNotifyDot != null && missionManager != null)
            {
                missionsNotifyDot.SetActive(missionManager.HasAnyClaimableMission());
            }
        }

        private void HandleOpenSkillTreeClicked()
        {
            CloseAllSubPanels();
            uiRequests?.RaiseOpenSkillTree();
        }

        private void HandlePrestigeUpdated(int _, int __) => RefreshAll();
        private void HandleVehicleUpdated(string _) => RefreshNotifyDots();
        private void HandleCoinsChanged(int coins) => UpdateCoinsDisplay(coins);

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

        private void HandleLaunchClicked() => uiRequests?.RaiseLaunchFromGarage();
        private void HandleSettingsClicked() => uiRequests?.RaiseSettings();
    }
}
