using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LaunchYourCar.Data;

namespace LaunchYourCar.UI
{
    public class PrestigePerkCardView : MonoBehaviour
    {
        [SerializeField] private string perkId;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descText;
        [SerializeField] private Button buyButton;
        [SerializeField] private TMP_Text costPPText;

        private Action<string> _onBuyClicked;

        public string PerkId => perkId;

        private void OnEnable()
        {
            if (buyButton != null) buyButton.onClick.AddListener(HandleClick);
        }

        private void OnDisable()
        {
            if (buyButton != null) buyButton.onClick.RemoveListener(HandleClick);
        }

        public void Bind(string id, Action<string> onBuyClicked)
        {
            perkId = id;
            _onBuyClicked = onBuyClicked;
        }

        public void Refresh(PermanentPerkDefinition def, int level, int costPP, bool canAfford)
        {
            if (def == null) return;

            bool isMaxed = level >= def.maxLevel || costPP < 0;
            if (nameText != null) nameText.text = $"{def.displayName}  Lv.{level}/{def.maxLevel}";
            if (descText != null) descText.text = def.description;

            if (buyButton != null) buyButton.interactable = !isMaxed && canAfford;
            if (costPPText != null)
            {
                if (isMaxed) costPPText.SetText("MAX");
                else costPPText.SetText("{0} PP", costPP);
            }
        }

        private void HandleClick()
        {
            _onBuyClicked?.Invoke(perkId);
        }
    }
}
