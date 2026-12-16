using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LaunchYourCar.Economy;

namespace LaunchYourCar.UI
{
    public class UpgradeCardView : MonoBehaviour
    {
        [SerializeField] private string upgradeId;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descText;
        [SerializeField] private Button buyButton;
        [SerializeField] private TMP_Text costText;
        [SerializeField] private GameObject coinIconObject;

        private Action<string> _onBuyClicked;
        private float _punchTimer;
        private Vector3 _baseScale = Vector3.one;

        public string UpgradeId => upgradeId;

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        private void OnEnable()
        {
            if (buyButton != null)
            {
                buyButton.onClick.AddListener(HandleBuyClick);
            }
        }

        private void OnDisable()
        {
            if (buyButton != null)
            {
                buyButton.onClick.RemoveListener(HandleBuyClick);
            }
            transform.localScale = _baseScale;
            _punchTimer = 0f;
        }

        public void Bind(string id, Action<string> onBuyClicked)
        {
            upgradeId = id;
            _onBuyClicked = onBuyClicked;
        }

        public void SetDisplay(UpgradeDisplayInfo info)
        {
            if (iconImage != null && info.Icon != null)
            {
                iconImage.sprite = info.Icon;
            }

            if (nameText != null && !string.IsNullOrEmpty(info.DisplayName))
            {
                nameText.SetText(info.DisplayName);
            }

            if (descText != null)
            {
                string effect = FormatEffectLabel(info);
                descText.text = $"Lv. {info.Level}/{info.MaxLevel}  •  {effect}";
            }

            if (buyButton != null)
            {
                buyButton.interactable = !info.IsMaxed && info.CanAfford;
            }

            if (coinIconObject != null)
            {
                coinIconObject.SetActive(!info.IsMaxed);
            }

            if (costText != null)
            {
                if (info.IsMaxed)
                {
                    costText.SetText("MAX");
                }
                else
                {
                    costText.SetText("{0}", info.NextCost);
                }
            }
        }

        public void PlayPurchasePunch()
        {
            _punchTimer = 0.2f;
        }

        private void Update()
        {
            if (_punchTimer <= 0f) return;

            _punchTimer = Mathf.Max(0f, _punchTimer - Time.unscaledDeltaTime);
            float t = 1f - (_punchTimer / 0.2f);
            float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.06f;
            transform.localScale = _baseScale * scale;
        }

        private static string FormatEffectLabel(UpgradeDisplayInfo info)
        {
            return info.StatType switch
            {
                Core.UpgradeStatType.FuelSeconds => $"+{info.PerLevelValue:0.0}s Fuel",
                Core.UpgradeStatType.MaxSpeed => $"+{info.PerLevelValue * 100f:0}% Speed",
                Core.UpgradeStatType.CoinMultiplier => $"+{info.PerLevelValue * 100f:0}% Coins",
                Core.UpgradeStatType.LaunchGreenWidth => $"+{info.PerLevelValue * 100f:0}% Green",
                Core.UpgradeStatType.AirGravityReduction => $"-{info.PerLevelValue * 100f:0}% Glide",
                Core.UpgradeStatType.BounceAndLanding => $"+{info.PerLevelValue * 100f:0}% Bounce",
                Core.UpgradeStatType.Nitro => $"+{info.PerLevelValue:0.00}s Nitro",
                _ => $"+{info.PerLevelValue:0.##}"
            };
        }

        private void HandleBuyClick()
        {
            _onBuyClicked?.Invoke(upgradeId);
        }
    }
}
