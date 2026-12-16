using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LaunchYourCar.Data;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;

namespace LaunchYourCar.UI
{
    public class PrestigeModalView : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private PrestigeManager prestigeManager;
        [SerializeField] private UpgradeManager upgradeManager;

        [Header("Events")]
        [SerializeField] private UIRequestEventsSO uiRequests;

        [Header("Display")]
        [SerializeField] private TMP_Text modalTitleText;
        [SerializeField] private TMP_Text ppGainText;
        [SerializeField] private TMP_Text coinMultGainText;
        [SerializeField] private TMP_Text newCarGainText;
        [SerializeField] private TMP_Text newBiomeGainText;
        [SerializeField] private TMP_Text resetDescText;
        [SerializeField] private TMP_Text holdLabelText;
        [SerializeField] private Transform starburstTransform;

        [Header("Actions")]
        [SerializeField] private Button confirmHoldButton;
        [SerializeField] private HoldToConfirmButton confirmHoldTrigger;
        [SerializeField] private Button cancelButton;
        [SerializeField] private Button dimmerButton;

        private void OnEnable()
        {
            if (cancelButton != null) cancelButton.onClick.AddListener(HandleCancel);
            if (dimmerButton != null) dimmerButton.onClick.AddListener(HandleCancel);
            if (confirmHoldTrigger != null) confirmHoldTrigger.Confirmed += HandleConfirmed;

            RefreshDisplay();
        }

        private void OnDisable()
        {
            if (cancelButton != null) cancelButton.onClick.RemoveListener(HandleCancel);
            if (dimmerButton != null) dimmerButton.onClick.RemoveListener(HandleCancel);
            if (confirmHoldTrigger != null) confirmHoldTrigger.Confirmed -= HandleConfirmed;
        }

        private void Update()
        {
            if (starburstTransform != null)
            {
                starburstTransform.Rotate(0f, 0f, 35f * Time.unscaledDeltaTime);
            }
        }

        public void RefreshDisplay()
        {
            if (prestigeManager == null) return;

            int nextP = prestigeManager.CurrentPrestigeLevel + 1;
            bool canPrestige = prestigeManager.CanPrestige;
            int pendingPP = prestigeManager.CalculatePendingPP();
            PrestigeTierDefinition tier = prestigeManager.GetCurrentTierDefinition();

            if (modalTitleText != null) modalTitleText.SetText("REBIRTH TO P{0}", nextP);
            if (ppGainText != null)
            {
                ppGainText.text = canPrestige
                    ? $"+{pendingPP} Prestige Points (PP)"
                    : $"Reach {prestigeManager.RequiredDistance}m ({prestigeManager.CycleBestDistance}m)";
            }

            if (coinMultGainText != null)
            {
                coinMultGainText.text = $"Coin Mult: x{prestigeManager.CurrentCoinMultiplier:0.00} -> x{prestigeManager.NextCoinMultiplier:0.00}";
            }

            if (newCarGainText != null)
            {
                string carLabel = "Unlocks deeper Skill Tree ring";
                if (tier != null && tier.unlockCarIds != null && tier.unlockCarIds.Length > 0 && upgradeManager != null && upgradeManager.VehicleCatalog != null)
                {
                    VehicleDefinition firstCar = upgradeManager.VehicleCatalog.FindById(tier.unlockCarIds[0]);
                    if (firstCar != null)
                    {
                        carLabel = tier.unlockCarIds.Length > 1
                            ? $"Unlocks {firstCar.displayName} +{tier.unlockCarIds.Length - 1} more"
                            : $"Unlocks {firstCar.displayName}";
                    }
                }
                newCarGainText.text = carLabel;
            }

            if (newBiomeGainText != null)
            {
                newBiomeGainText.text = tier != null && !string.IsNullOrEmpty(tier.unlockedBiomeLabel)
                    ? $"Path to {tier.unlockedBiomeLabel}"
                    : "Endless Overdrive Scaling";
            }

            if (resetDescText != null)
            {
                resetDescText.text = "Resets: Coins & Normal Skill Nodes\nKept Forever: All Owned Cars, PP & Prestige Perks!";
            }

            if (confirmHoldButton != null) confirmHoldButton.interactable = canPrestige;
            if (confirmHoldTrigger != null) confirmHoldTrigger.enabled = canPrestige;
            if (holdLabelText != null)
            {
                holdLabelText.text = canPrestige ? "HOLD 1s TO REBIRTH" : $"REACH {prestigeManager.RequiredDistance}m";
            }
        }

        private void HandleConfirmed()
        {
            uiRequests?.RaiseConfirmPrestige();
            uiRequests?.RaiseClosePrestigeModal();
        }

        private void HandleCancel()
        {
            uiRequests?.RaiseClosePrestigeModal();
        }
    }
}
