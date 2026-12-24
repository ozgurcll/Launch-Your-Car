using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LaunchYourCar.Core;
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
        [SerializeField] private RunEventsSO runEvents;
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
        [SerializeField] private RectTransform holdVortexRect;

        [Header("Actions")]
        [SerializeField] private Button confirmHoldButton;
        [SerializeField] private HoldToConfirmButton confirmHoldTrigger;
        [SerializeField] private Button cancelButton;
        [SerializeField] private Button closeXButton;
        [SerializeField] private Button dimmerButton;

        private Image _holdVortexImage;
        private RectTransform _confirmBtnRect;
        private Vector2 _confirmBtnRestPos;
        private bool _capturedBtnPos;
        private float _holdHapticTimer;

        private void Awake()
        {
            if (holdVortexRect != null) _holdVortexImage = holdVortexRect.GetComponent<Image>();
            if (confirmHoldButton != null)
            {
                _confirmBtnRect = confirmHoldButton.transform as RectTransform;
                if (_confirmBtnRect != null)
                {
                    _confirmBtnRestPos = _confirmBtnRect.anchoredPosition;
                    _capturedBtnPos = true;
                }
            }
        }

        private void OnEnable()
        {
            Localization.LanguageChanged += RefreshDisplay;
            if (cancelButton != null) cancelButton.onClick.AddListener(HandleCancel);
            if (closeXButton != null) closeXButton.onClick.AddListener(HandleCancel);
            if (dimmerButton != null) dimmerButton.onClick.AddListener(HandleCancel);
            if (confirmHoldTrigger != null) confirmHoldTrigger.Confirmed += HandleConfirmed;

            ResetHoldVfx();
            RefreshDisplay();
        }

        private void OnDisable()
        {
            Localization.LanguageChanged -= RefreshDisplay;
            if (cancelButton != null) cancelButton.onClick.RemoveListener(HandleCancel);
            if (closeXButton != null) closeXButton.onClick.RemoveListener(HandleCancel);
            if (dimmerButton != null) dimmerButton.onClick.RemoveListener(HandleCancel);
            if (confirmHoldTrigger != null) confirmHoldTrigger.Confirmed -= HandleConfirmed;
            ResetHoldVfx();
        }

        private void ResetHoldVfx()
        {
            _holdHapticTimer = 0f;
            if (holdVortexRect != null)
            {
                holdVortexRect.gameObject.SetActive(false);
                holdVortexRect.localScale = Vector3.one;
            }
            if (_confirmBtnRect != null)
            {
                _confirmBtnRect.localScale = Vector3.one;
                if (_capturedBtnPos) _confirmBtnRect.anchoredPosition = _confirmBtnRestPos;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (starburstTransform != null)
            {
                starburstTransform.Rotate(0f, 0f, 35f * dt);
            }

            // Stage 1 Rebirth Anticipation Ritual: 1.0s energy vortex pull + trembling button + accelerating haptics (§3.7-D).
            if (confirmHoldTrigger != null && confirmHoldTrigger.IsHolding)
            {
                float p = confirmHoldTrigger.HoldProgress01;

                if (holdVortexRect != null)
                {
                    if (!holdVortexRect.gameObject.activeSelf) holdVortexRect.gameObject.SetActive(true);
                    float rotSpeed = Mathf.Lerp(110f, 580f, p);
                    holdVortexRect.Rotate(0f, 0f, -rotSpeed * dt);
                    float vortexScale = Mathf.Lerp(1.55f, 0.55f, p);
                    holdVortexRect.localScale = new Vector3(vortexScale, vortexScale, 1f);
                    if (_holdVortexImage != null)
                    {
                        Color c = _holdVortexImage.color;
                        c.a = Mathf.Lerp(0.25f, 1.0f, p);
                        _holdVortexImage.color = c;
                    }
                }

                if (_confirmBtnRect != null)
                {
                    float s = Mathf.Lerp(1.00f, 1.08f, p);
                    _confirmBtnRect.localScale = new Vector3(s, s, 1f);
                    if (_capturedBtnPos)
                    {
                        float amp = p * 5f;
                        float t = Time.unscaledTime * 55f;
                        _confirmBtnRect.anchoredPosition = _confirmBtnRestPos + new Vector2(Mathf.Sin(t) * amp, Mathf.Cos(t * 1.3f) * amp * 0.6f);
                    }
                }

                float hapticInterval = Mathf.Lerp(0.22f, 0.10f, p);
                _holdHapticTimer += dt;
                if (_holdHapticTimer >= hapticInterval)
                {
                    _holdHapticTimer = 0f;
                    runEvents?.RaiseHapticRequested(p > 0.6f ? HapticTier.Medium : HapticTier.Light);
                }
            }
            else if (holdVortexRect != null && holdVortexRect.gameObject.activeSelf)
            {
                ResetHoldVfx();
            }
        }

        public void RefreshDisplay()
        {
            if (prestigeManager == null) return;

            int nextP = prestigeManager.CurrentPrestigeLevel + 1;
            bool canPrestige = prestigeManager.CanPrestige;
            int pendingPP = prestigeManager.CalculatePendingPP();
            PrestigeTierDefinition tier = prestigeManager.GetCurrentTierDefinition();

            if (modalTitleText != null) modalTitleText.SetText(Localization.Get("REBIRTH TO P{0}"), nextP);
            if (ppGainText != null)
            {
                ppGainText.text = canPrestige
                    ? Localization.Format("+{0} Prestige Points (PP)", pendingPP)
                    : Localization.Format("Reach {0}m ({1}m)", prestigeManager.RequiredDistance, prestigeManager.CycleBestDistance);
            }

            if (coinMultGainText != null)
            {
                coinMultGainText.text = Localization.Format("Coin Mult: x{0:0.00} -> x{1:0.00}", prestigeManager.CurrentCoinMultiplier, prestigeManager.NextCoinMultiplier);
            }

            if (newCarGainText != null)
            {
                string carLabel = Localization.Get("Unlocks deeper Skill Tree ring");
                if (tier != null && tier.unlockCarIds != null && tier.unlockCarIds.Length > 0 && upgradeManager != null && upgradeManager.VehicleCatalog != null)
                {
                    VehicleDefinition firstCar = upgradeManager.VehicleCatalog.FindById(tier.unlockCarIds[0]);
                    if (firstCar != null)
                    {
                        carLabel = tier.unlockCarIds.Length > 1
                            ? Localization.Format("Unlocks {0} +{1} more", Localization.Get(firstCar.displayName), tier.unlockCarIds.Length - 1)
                            : Localization.Format("Unlocks {0}", Localization.Get(firstCar.displayName));
                    }
                }
                newCarGainText.text = carLabel;
            }

            if (newBiomeGainText != null)
            {
                newBiomeGainText.text = tier != null && !string.IsNullOrEmpty(tier.unlockedBiomeLabel)
                    ? Localization.Format("Path to {0}", Localization.Get(tier.unlockedBiomeLabel))
                    : Localization.Get("Endless Overdrive Scaling");
            }

            if (resetDescText != null && resetDescText.gameObject.activeSelf)
            {
                resetDescText.text = Localization.Get("Coins\nTree Levels");
            }

            if (confirmHoldButton != null) confirmHoldButton.interactable = canPrestige;
            if (confirmHoldTrigger != null) confirmHoldTrigger.enabled = canPrestige;
            if (holdLabelText != null)
            {
                holdLabelText.text = canPrestige ? Localization.Get("HOLD 1s TO REBIRTH") : Localization.Format("REACH {0}m", prestigeManager.RequiredDistance);
            }
        }

        private void HandleConfirmed()
        {
            ResetHoldVfx();
            uiRequests?.RaiseConfirmPrestige();
            uiRequests?.RaiseClosePrestigeModal();
        }

        private void HandleCancel()
        {
            ResetHoldVfx();
            uiRequests?.RaiseClosePrestigeModal();
        }
    }
}
