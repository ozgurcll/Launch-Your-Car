using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LaunchYourCar.Core;
using LaunchYourCar.Data;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;
using LaunchYourCar.Vehicle;

namespace LaunchYourCar.UI
{
    public class GarageCarShopView : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private VehicleVisualHost vehicleVisualHost;
        [SerializeField] private UIPaletteSO uiPalette;

        [Header("Events")]
        [SerializeField] private EconomyEventsSO economyEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        [Header("Header & Stats")]
        [SerializeField] private TMP_Text carNameText;
        [SerializeField] private TMP_Text carTierText;
        [SerializeField] private Image[] tuneStarImages;
        [SerializeField] private GameObject tuneStarsRow;
        [SerializeField] private Image statSpeedFill;
        [SerializeField] private Image statFuelFill;
        [SerializeField] private Image statArmorFill;
        [SerializeField] private TMP_Text perkDescText;

        [Header("Thumbnails (11 Cars)")]
        [SerializeField] private Button[] carThumbButtons;

        [Header("Action Bar")]
        [SerializeField] private GameObject lockedButtonRoot;
        [SerializeField] private TMP_Text unlockDistText;
        [SerializeField] private Button buyButton;
        [SerializeField] private TMP_Text carCostText;
        [SerializeField] private GameObject ownedActionsRow;
        [SerializeField] private Button equipButton;
        [SerializeField] private TMP_Text equipButtonText;
        [SerializeField] private Button tuneButton;
        [SerializeField] private TMP_Text tuneButtonText;

        private string _selectedPreviewCarId;

        private void OnEnable()
        {
            Localization.LanguageChanged += RefreshDisplay;
            if (buyButton != null) buyButton.onClick.AddListener(HandleBuyClicked);
            if (equipButton != null) equipButton.onClick.AddListener(HandleEquipClicked);
            if (tuneButton != null) tuneButton.onClick.AddListener(HandleTuneClicked);

            if (carThumbButtons != null)
            {
                for (int i = 0; i < carThumbButtons.Length; i++)
                {
                    int idx = i;
                    if (carThumbButtons[i] != null)
                    {
                        carThumbButtons[i].onClick.AddListener(() => SelectCarByIndex(idx));
                    }
                }
            }

            if (economyEvents != null)
            {
                economyEvents.CoinsChanged += HandleEconomyUpdated;
                economyEvents.VehicleEquipped += HandleVehicleChanged;
                economyEvents.VehiclePurchased += HandleVehicleChanged;
                economyEvents.VehicleTuned += HandleVehicleTuned;
            }

            _selectedPreviewCarId = upgradeManager != null ? upgradeManager.SelectedCarId : "starter_truck";
            RefreshDisplay();
        }

        private void OnDisable()
        {
            Localization.LanguageChanged -= RefreshDisplay;
            if (buyButton != null) buyButton.onClick.RemoveListener(HandleBuyClicked);
            if (equipButton != null) equipButton.onClick.RemoveListener(HandleEquipClicked);
            if (tuneButton != null) tuneButton.onClick.RemoveListener(HandleTuneClicked);

            if (carThumbButtons != null)
            {
                for (int i = 0; i < carThumbButtons.Length; i++)
                {
                    if (carThumbButtons[i] != null) carThumbButtons[i].onClick.RemoveAllListeners();
                }
            }

            if (economyEvents != null)
            {
                economyEvents.CoinsChanged -= HandleEconomyUpdated;
                economyEvents.VehicleEquipped -= HandleVehicleChanged;
                economyEvents.VehiclePurchased -= HandleVehicleChanged;
                economyEvents.VehicleTuned -= HandleVehicleTuned;
            }
        }

        public void SelectCarByIndex(int index)
        {
            if (upgradeManager == null || upgradeManager.VehicleCatalog == null) return;
            VehicleCatalogSO catalog = upgradeManager.VehicleCatalog;
            if (index < 0 || index >= catalog.Count) return;

            VehicleDefinition def = catalog.GetAt(index);
            if (def == null) return;

            _selectedPreviewCarId = def.id;
            vehicleVisualHost?.PreviewVehicle(def.id);
            RefreshDisplay();
        }

        public void RefreshDisplay()
        {
            if (upgradeManager == null || upgradeManager.VehicleCatalog == null) return;

            VehicleCatalogSO catalog = upgradeManager.VehicleCatalog;
            VehicleDefinition def = catalog.FindById(_selectedPreviewCarId);
            if (def == null) return;

            if (carNameText != null) carNameText.text = Localization.Get(def.displayName);
            if (carTierText != null) carTierText.text = Localization.Get(def.tierLabel);
            if (perkDescText != null) perkDescText.text = $"{Localization.Get(def.perkTitle)}: {Localization.Get(def.perkDescription)}";

            // Normalized stat bars (0..1)
            if (statSpeedFill != null) statSpeedFill.fillAmount = Mathf.Clamp01((def.speedMult - 0.85f) / 1.1f);
            if (statFuelFill != null) statFuelFill.fillAmount = Mathf.Clamp01((def.fuelBonusSeconds + 1f) / 5.2f);
            if (statArmorFill != null) statArmorFill.fillAmount = Mathf.Clamp01(1.15f - def.obstacleLossMult * 0.85f);

            int tuneLvl = upgradeManager.SaveData != null ? upgradeManager.SaveData.GetCarTuneLevel(def.id) : 1;
            bool tuneEnabled = catalog.CarTuneEnabled;
            if (tuneStarsRow != null) tuneStarsRow.SetActive(tuneEnabled);
            if (tuneEnabled && tuneStarImages != null)
            {
                bool cb = upgradeManager.SaveData != null && upgradeManager.SaveData.colorblindMode;
                UIPaletteTheme theme = uiPalette != null
                    ? uiPalette.GetTheme(cb)
                    : (cb ? UIPaletteTheme.Colorblind : UIPaletteTheme.Standard);
                for (int i = 0; i < tuneStarImages.Length; i++)
                {
                    if (tuneStarImages[i] != null)
                    {
                        tuneStarImages[i].color = i < tuneLvl ? theme.tuneStarFilled : theme.tuneStarEmpty;
                    }
                }
            }

            VehicleUnlockState state = upgradeManager.GetVehicleState(def.id);
            bool isLocked = state == VehicleUnlockState.Locked;
            bool isUnlocked = state == VehicleUnlockState.Unlocked;
            bool isOwnedOrEquipped = state == VehicleUnlockState.Owned || state == VehicleUnlockState.Equipped;

            if (lockedButtonRoot != null) lockedButtonRoot.SetActive(isLocked);
            if (isLocked && unlockDistText != null) unlockDistText.SetText(Localization.Get("REACH {0} m"), def.unlockDistanceMeters);

            if (buyButton != null)
            {
                buyButton.gameObject.SetActive(isUnlocked);
                buyButton.interactable = upgradeManager.Coins >= def.unlockCost;
            }
            if (isUnlocked && carCostText != null) carCostText.SetText("{0}", def.unlockCost);

            if (ownedActionsRow != null) ownedActionsRow.SetActive(isOwnedOrEquipped);
            if (isOwnedOrEquipped)
            {
                bool equipped = state == VehicleUnlockState.Equipped;
                if (equipButton != null) equipButton.interactable = !equipped;
                if (equipButtonText != null) equipButtonText.text = equipped ? Localization.Get("EQUIPPED") : Localization.Get("EQUIP");

                if (tuneButton != null)
                {
                    tuneButton.gameObject.SetActive(tuneEnabled);
                    if (tuneEnabled)
                    {
                        int tuneCost = catalog.GetTuneCost(def, tuneLvl);
                        bool canTune = tuneCost >= 0 && upgradeManager.Coins >= tuneCost;
                        tuneButton.interactable = canTune;
                        if (tuneButtonText != null)
                        {
                            tuneButtonText.text = tuneCost < 0 ? Localization.Get("MAX ★") : Localization.Format("TUNE {0}", tuneCost);
                        }
                    }
                }
            }

            RefreshThumbCards(catalog);
        }

        private void RefreshThumbCards(VehicleCatalogSO catalog)
        {
            if (carThumbButtons == null || catalog == null) return;

            bool cb = upgradeManager.SaveData != null && upgradeManager.SaveData.colorblindMode;
            UIPaletteTheme theme = uiPalette != null
                ? uiPalette.GetTheme(cb)
                : (cb ? UIPaletteTheme.Colorblind : UIPaletteTheme.Standard);

            int count = Mathf.Min(carThumbButtons.Length, catalog.Count);
            for (int i = 0; i < count; i++)
            {
                Button btn = carThumbButtons[i];
                VehicleDefinition cardDef = catalog.GetAt(i);
                if (btn == null || cardDef == null) continue;

                VehicleUnlockState cardState = upgradeManager.GetVehicleState(cardDef.id);
                bool isSelected = cardDef.id == _selectedPreviewCarId;
                bool isEquipped = cardState == VehicleUnlockState.Equipped;
                bool isOwned = cardState == VehicleUnlockState.Owned;
                bool isUnlocked = cardState == VehicleUnlockState.Unlocked;
                bool isLocked = cardState == VehicleUnlockState.Locked;

                Transform root = btn.transform;

                Transform highlight = root.Find("IMG_SelectedHighlight");
                if (highlight != null) highlight.gameObject.SetActive(isSelected || isEquipped);

                Transform glow = root.Find("VFX_CardGlow");
                if (glow != null) glow.gameObject.SetActive(isEquipped);

                Transform lockBadge = root.Find("IMG_LockBadge");
                if (lockBadge != null) lockBadge.gameObject.SetActive(isLocked);

                Transform badge = root.Find("Badge_Status");
                if (badge != null)
                {
                    Image badgeImg = badge.GetComponent<Image>();
                    if (badgeImg != null)
                    {
                        if (isEquipped) badgeImg.color = theme.carBadgeEquipped;
                        else if (isOwned || isUnlocked) badgeImg.color = theme.carBadgeAvailable;
                        else badgeImg.color = theme.carBadgeLocked;
                    }

                    Transform coinIcon = badge.Find("IMG_Coin");
                    if (coinIcon != null) coinIcon.gameObject.SetActive(isUnlocked);

                    TMP_Text statusTxt = badge.GetComponentInChildren<TMP_Text>(true);
                    if (statusTxt != null)
                    {
                        if (isEquipped) statusTxt.text = Localization.Get("EQUIPPED");
                        else if (isOwned) statusTxt.text = Localization.Get("OWNED");
                        else if (isUnlocked) statusTxt.SetText("{0}", cardDef.unlockCost);
                        else statusTxt.SetText("{0}m", cardDef.unlockDistanceMeters);
                    }
                }
            }
        }

        private void HandleEconomyUpdated(int _) => RefreshDisplay();
        private void HandleVehicleChanged(string _) => RefreshDisplay();
        private void HandleVehicleTuned(string _, int __) => RefreshDisplay();

        private void HandleBuyClicked()
        {
            if (!string.IsNullOrEmpty(_selectedPreviewCarId))
            {
                uiRequests?.RaiseVehicleBuy(_selectedPreviewCarId);
            }
        }

        private void HandleEquipClicked()
        {
            if (!string.IsNullOrEmpty(_selectedPreviewCarId))
            {
                uiRequests?.RaiseVehicleEquip(_selectedPreviewCarId);
            }
        }

        private void HandleTuneClicked()
        {
            if (!string.IsNullOrEmpty(_selectedPreviewCarId))
            {
                uiRequests?.RaiseVehicleTune(_selectedPreviewCarId);
            }
        }
    }
}
