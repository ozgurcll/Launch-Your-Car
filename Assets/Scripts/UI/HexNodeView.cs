using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LaunchYourCar.Data;

namespace LaunchYourCar.UI
{
    public class HexNodeView : MonoBehaviour
    {
        [SerializeField] private string nodeId;
        [SerializeField] private Button button;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private GameObject frameMax;
        [SerializeField] private GameObject frameSelected;
        [SerializeField] private GameObject alertBadge;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private GameObject prestigeGatePill;
        [SerializeField] private TMP_Text gateText;

        private Action<string> _onClicked;
        private Color _originalBgColor = Color.white;
        private bool _capturedColor;

        public string NodeId => nodeId;

        private void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (backgroundImage == null) backgroundImage = GetComponent<Image>();
            if (backgroundImage != null)
            {
                _originalBgColor = backgroundImage.color;
                _capturedColor = true;
            }
        }

        private void OnEnable()
        {
            if (button != null) button.onClick.AddListener(HandleClick);
        }

        private void OnDisable()
        {
            if (button != null) button.onClick.RemoveListener(HandleClick);
        }

        public void Bind(string id, Action<string> onClicked)
        {
            nodeId = id;
            _onClicked = onClicked;
        }

        public void Refresh(
            SkillNodeDefinition def,
            int level,
            SkillNodeState state,
            bool canAfford,
            bool isSelected)
        {
            if (def == null) return;

            if (levelText != null)
            {
                levelText.SetText("{0}/{1}", level, def.maxLevel);
            }

            bool isMaxed = state == SkillNodeState.Maxed;
            bool isPrestigeLocked = state == SkillNodeState.PrestigeLocked;
            bool isParentLocked = state == SkillNodeState.ParentLocked;
            bool isLocked = isPrestigeLocked || isParentLocked;

            if (frameMax != null) frameMax.SetActive(isMaxed);
            if (frameSelected != null) frameSelected.SetActive(isSelected);
            if (alertBadge != null) alertBadge.SetActive(!isMaxed && !isLocked && canAfford);
            if (lockIcon != null) lockIcon.SetActive(isLocked);

            if (prestigeGatePill != null)
            {
                prestigeGatePill.SetActive(isPrestigeLocked);
                if (isPrestigeLocked && gateText != null)
                {
                    gateText.SetText("Rebirth {0}", def.minPrestige);
                }
            }

            if (backgroundImage != null && _capturedColor)
            {
                backgroundImage.color = isLocked
                    ? new Color(_originalBgColor.r * 0.45f, _originalBgColor.g * 0.45f, _originalBgColor.b * 0.45f, 1f)
                    : _originalBgColor;
            }
        }

        private void HandleClick()
        {
            _onClicked?.Invoke(nodeId);
        }
    }
}
