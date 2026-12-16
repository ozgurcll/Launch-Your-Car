using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LaunchYourCar.Data;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;

namespace LaunchYourCar.UI
{
    public class SkillTreeView : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private SkillTreeManager skillTreeManager;
        [SerializeField] private PrestigeManager prestigeManager;
        [SerializeField] private SkillTreeMapPanZoom mapPanZoom;

        [Header("Events")]
        [SerializeField] private EconomyEventsSO economyEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        [Header("Top Bar")]
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text ppText;
        [SerializeField] private TMP_Text prestigeLevelText;
        [SerializeField] private Button openPrestigeButton;
        [SerializeField] private TMP_Text openPrestigeLabelText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button centerMapButton;

        [Header("Tabs")]
        [SerializeField] private Button tabTreeButton;
        [SerializeField] private Button tabCoreButton;
        [SerializeField] private GameObject tabTreeContent;
        [SerializeField] private GameObject tabCoreContent;

        [Header("Node Detail Panel")]
        [SerializeField] private GameObject detailPanelRoot;
        [SerializeField] private TMP_Text detailNameText;
        [SerializeField] private TMP_Text detailMetaText;
        [SerializeField] private TMP_Text detailEffectText;
        [SerializeField] private Button buyNodeButton;
        [SerializeField] private TMP_Text buyNodeLabelText;

        [Header("Nodes & Permanent Perks")]
        [SerializeField] private HexNodeView[] hexNodes;
        [SerializeField] private PrestigePerkCardView[] perkCards;

        private string _selectedNodeId = "eco_coins";

        private void OnEnable()
        {
            if (closeButton != null) closeButton.onClick.AddListener(HandleCloseClicked);
            if (openPrestigeButton != null) openPrestigeButton.onClick.AddListener(HandleOpenPrestigeClicked);
            if (centerMapButton != null) centerMapButton.onClick.AddListener(HandleCenterMapClicked);
            if (buyNodeButton != null) buyNodeButton.onClick.AddListener(HandleBuySelectedNodeClicked);
            if (tabTreeButton != null) tabTreeButton.onClick.AddListener(() => SelectTab(0));
            if (tabCoreButton != null) tabCoreButton.onClick.AddListener(() => SelectTab(1));

            if (hexNodes != null)
            {
                for (int i = 0; i < hexNodes.Length; i++)
                {
                    if (hexNodes[i] != null) hexNodes[i].Bind(hexNodes[i].NodeId, HandleNodeSelected);
                }
            }

            if (perkCards != null)
            {
                for (int i = 0; i < perkCards.Length; i++)
                {
                    if (perkCards[i] != null) perkCards[i].Bind(perkCards[i].PerkId, HandlePerkBuyClicked);
                }
            }

            if (economyEvents != null)
            {
                economyEvents.CoinsChanged += HandleEconomyRefresh;
                economyEvents.SkillNodePurchased += HandleNodeOrPerkChanged;
                economyEvents.PermanentPerkPurchased += HandleNodeOrPerkChanged;
                economyEvents.PrestigeCompleted += HandlePrestigeCompleted;
            }

            SelectTab(0);
            RefreshAll();
        }

        private void OnDisable()
        {
            if (closeButton != null) closeButton.onClick.RemoveListener(HandleCloseClicked);
            if (openPrestigeButton != null) openPrestigeButton.onClick.RemoveListener(HandleOpenPrestigeClicked);
            if (centerMapButton != null) centerMapButton.onClick.RemoveListener(HandleCenterMapClicked);
            if (buyNodeButton != null) buyNodeButton.onClick.RemoveListener(HandleBuySelectedNodeClicked);
            if (tabTreeButton != null) tabTreeButton.onClick.RemoveAllListeners();
            if (tabCoreButton != null) tabCoreButton.onClick.RemoveAllListeners();

            if (economyEvents != null)
            {
                economyEvents.CoinsChanged -= HandleEconomyRefresh;
                economyEvents.SkillNodePurchased -= HandleNodeOrPerkChanged;
                economyEvents.PermanentPerkPurchased -= HandleNodeOrPerkChanged;
                economyEvents.PrestigeCompleted -= HandlePrestigeCompleted;
            }
        }

        public void SelectTab(int index)
        {
            if (tabTreeContent != null) tabTreeContent.SetActive(index == 0);
            if (tabCoreContent != null) tabCoreContent.SetActive(index == 1);
            if (detailPanelRoot != null) detailPanelRoot.SetActive(index == 0);
        }

        public void RefreshAll()
        {
            if (upgradeManager != null && coinsText != null)
            {
                coinsText.SetText("{0}", upgradeManager.Coins);
            }

            if (prestigeManager != null)
            {
                if (ppText != null) ppText.SetText("{0} PP", prestigeManager.PrestigePoints);
                if (prestigeLevelText != null) prestigeLevelText.SetText("P{0}", prestigeManager.CurrentPrestigeLevel);

                if (openPrestigeButton != null)
                {
                    bool ready = prestigeManager.CanPrestige;
                    openPrestigeButton.interactable = true;
                    if (openPrestigeLabelText != null)
                    {
                        openPrestigeLabelText.text = ready
                            ? $"REBIRTH! (+{prestigeManager.CalculatePendingPP()} PP)"
                            : $"REBIRTH ({prestigeManager.CycleBestDistance}/{prestigeManager.RequiredDistance}m)";
                    }
                }
            }

            RefreshNodes();
            RefreshDetailPanel();
            RefreshPerkCards();
        }

        private void RefreshNodes()
        {
            if (skillTreeManager == null || skillTreeManager.Catalog == null || hexNodes == null) return;

            for (int i = 0; i < hexNodes.Length; i++)
            {
                HexNodeView view = hexNodes[i];
                if (view == null) continue;

                SkillNodeDefinition def = skillTreeManager.Catalog.FindNode(view.NodeId);
                if (def == null) continue;

                int lvl = skillTreeManager.GetNodeLevel(def.id);
                SkillNodeState state = skillTreeManager.GetNodeState(def.id);
                bool canBuy = skillTreeManager.CanBuyNode(def.id);
                view.Refresh(def, lvl, state, canBuy, def.id == _selectedNodeId);
            }
        }

        private void RefreshDetailPanel()
        {
            if (skillTreeManager == null || skillTreeManager.Catalog == null) return;
            SkillNodeDefinition def = skillTreeManager.Catalog.FindNode(_selectedNodeId);
            if (def == null) return;

            int lvl = skillTreeManager.GetNodeLevel(def.id);
            SkillNodeState state = skillTreeManager.GetNodeState(def.id);
            int cost = skillTreeManager.GetNodeCost(def.id);
            bool canBuy = skillTreeManager.CanBuyNode(def.id);

            if (detailNameText != null) detailNameText.text = def.displayName;
            if (detailMetaText != null) detailMetaText.SetText("Lv. {0}/{1}", lvl, def.maxLevel);
            if (detailEffectText != null) detailEffectText.text = def.description;

            if (buyNodeButton != null) buyNodeButton.interactable = canBuy;
            if (buyNodeLabelText != null)
            {
                if (state == SkillNodeState.Maxed) buyNodeLabelText.SetText("MAX");
                else if (state == SkillNodeState.PrestigeLocked) buyNodeLabelText.SetText("REBIRTH {0} REQUIRED", def.minPrestige);
                else if (state == SkillNodeState.ParentLocked) buyNodeLabelText.SetText("UNLOCK PARENT FIRST");
                else buyNodeLabelText.SetText("BUY  {0}", cost);
            }
        }

        private void RefreshPerkCards()
        {
            if (skillTreeManager == null || skillTreeManager.Catalog == null || perkCards == null) return;

            for (int i = 0; i < perkCards.Length; i++)
            {
                PrestigePerkCardView card = perkCards[i];
                if (card == null) continue;

                PermanentPerkDefinition def = skillTreeManager.Catalog.FindPerk(card.PerkId);
                if (def == null) continue;

                int lvl = skillTreeManager.GetPermanentPerkLevel(def.id);
                int costPP = skillTreeManager.GetPermanentPerkCostPP(def.id);
                bool canAfford = skillTreeManager.CanBuyPermanentPerk(def.id);
                card.Refresh(def, lvl, costPP, canAfford);
            }
        }

        private void HandleNodeSelected(string nodeId)
        {
            // Second tap on already-selected affordable node buys it directly for fast mobile UX (Spec §7.2).
            if (_selectedNodeId == nodeId && skillTreeManager != null && skillTreeManager.CanBuyNode(nodeId))
            {
                uiRequests?.RaiseSkillNodeBuy(nodeId);
                return;
            }

            _selectedNodeId = nodeId;
            RefreshNodes();
            RefreshDetailPanel();
        }

        private void HandleBuySelectedNodeClicked()
        {
            if (!string.IsNullOrEmpty(_selectedNodeId))
            {
                uiRequests?.RaiseSkillNodeBuy(_selectedNodeId);
            }
        }

        private void HandlePerkBuyClicked(string perkId) => uiRequests?.RaisePermanentPerkBuy(perkId);
        private void HandleOpenPrestigeClicked() => uiRequests?.RaiseOpenPrestigeModal();
        private void HandleCloseClicked() => uiRequests?.RaiseCloseSkillTree();
        private void HandleCenterMapClicked() => mapPanZoom?.CenterMap();
        private void HandleEconomyRefresh(int _) => RefreshAll();
        private void HandleNodeOrPerkChanged(string _, int __) => RefreshAll();
        private void HandlePrestigeCompleted(int _, int __) => RefreshAll();
    }
}
