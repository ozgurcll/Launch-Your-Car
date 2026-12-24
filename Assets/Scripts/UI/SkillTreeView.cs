using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LaunchYourCar.Audio;
using LaunchYourCar.Core;
using LaunchYourCar.Data;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;

namespace LaunchYourCar.UI
{
    public class SkillTreeView : MonoBehaviour
    {
        private struct FloatingPopAnim
        {
            public TMP_Text Text;
            public RectTransform Rect;
            public Vector2 StartPos;
            public float Elapsed;
            public float Duration;
            public bool Active;
        }

        private struct SparkAnim
        {
            public Image Image;
            public RectTransform Rect;
            public Vector2 StartPos;
            public Vector2 Velocity;
            public float Elapsed;
            public float Duration;
            public bool Active;
        }

        [Header("Dependencies")]
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private SkillTreeManager skillTreeManager;
        [SerializeField] private PrestigeManager prestigeManager;
        [SerializeField] private SkillTreeMapPanZoom mapPanZoom;
        [SerializeField] private GameFeelConfigSO feelConfig;
        [SerializeField] private UIPaletteSO uiPalette;
        [SerializeField] private MonoBehaviour audioServiceComponent;

        [Header("Events")]
        [SerializeField] private RunEventsSO runEvents;
        [SerializeField] private EconomyEventsSO economyEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        [Header("Top Bar")]
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private Image coinBadgeImage;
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

        [Header("Nodes, Lines & Permanent Perks")]
        [SerializeField] private bool progressiveRevealEnabled = true;
        [SerializeField] private HexNodeView[] hexNodes;
        [SerializeField] private HexLineView[] hexLines;
        [SerializeField] private PrestigePerkCardView[] perkCards;

        [Header("Juice VFX Pools & Rebirth Ritual (GameFeel Spec §3.7)")]
        [SerializeField] private TMP_Text[] floatingStatPopPool;
        [SerializeField] private Image[] sparkBurstPool;
        [SerializeField] private Image rebirthFlashImage;
        [SerializeField] private GameObject rebirthBannerRoot;
        [SerializeField] private TMP_Text rebirthBannerText;

        private readonly Dictionary<string, HexNodeView> _nodeLookup = new Dictionary<string, HexNodeView>(28);
        private readonly Dictionary<string, HexLineView> _lineLookup = new Dictionary<string, HexLineView>(28);
        private readonly Dictionary<string, PrestigePerkCardView> _perkLookup = new Dictionary<string, PrestigePerkCardView>(8);
        private readonly HashSet<string> _pendingSproutNodes = new HashSet<string>();

        private IAudioService _audio;
        private FloatingPopAnim[] _floatingAnims;
        private SparkAnim[] _sparkAnims;
        private int _floatingCursor;

        private string _selectedNodeId = "eco_coins";
        private RectTransform _buyBtnRect;
        private Vector2 _buyBtnRestPos;
        private bool _capturedBuyPos;
        private Color _coinBadgeRestColor = Color.white;
        private bool _capturedCoinBadgeColor;

        // Juice animation timers (unscaledDeltaTime, zero GC)
        private float _deniedShakeTimer;
        private float _deniedShakeDur = 0.18f;
        private float _deniedShakePx = 10f;
        private float _coinFlashTimer;
        private float _rebirthFlashTimer;
        private float _rebirthBannerTimer;

        private static readonly Color BranchEcoColor = new Color(1.00f, 0.84f, 0.15f, 1f);
        private static readonly Color BranchSpeedColor = new Color(1.00f, 0.48f, 0.14f, 1f);
        private static readonly Color BranchAirColor = new Color(0.24f, 0.84f, 1.00f, 1f);
        private static readonly Color BranchSmashColor = new Color(0.95f, 0.28f, 0.34f, 1f);
        private static readonly Color CoinDeniedTint = new Color(1.00f, 0.30f, 0.30f, 1f);

        private void Awake()
        {
            _audio = audioServiceComponent as IAudioService;

            if (buyNodeButton != null)
            {
                _buyBtnRect = buyNodeButton.transform as RectTransform;
                if (_buyBtnRect != null)
                {
                    _buyBtnRestPos = _buyBtnRect.anchoredPosition;
                    _capturedBuyPos = true;
                }
            }

            if (coinBadgeImage != null)
            {
                _coinBadgeRestColor = coinBadgeImage.color;
                _capturedCoinBadgeColor = true;
            }

            RebuildLookups();
            InitPools();
        }

        private void RebuildLookups()
        {
            _nodeLookup.Clear();
            if (hexNodes != null)
            {
                for (int i = 0; i < hexNodes.Length; i++)
                {
                    if (hexNodes[i] != null && !string.IsNullOrEmpty(hexNodes[i].NodeId))
                    {
                        _nodeLookup[hexNodes[i].NodeId] = hexNodes[i];
                    }
                }
            }

            _lineLookup.Clear();
            if (hexLines != null)
            {
                for (int i = 0; i < hexLines.Length; i++)
                {
                    if (hexLines[i] != null && !string.IsNullOrEmpty(hexLines[i].ChildNodeId))
                    {
                        _lineLookup[hexLines[i].ChildNodeId] = hexLines[i];
                    }
                }
            }

            _perkLookup.Clear();
            if (perkCards != null)
            {
                for (int i = 0; i < perkCards.Length; i++)
                {
                    if (perkCards[i] != null && !string.IsNullOrEmpty(perkCards[i].PerkId))
                    {
                        _perkLookup[perkCards[i].PerkId] = perkCards[i];
                    }
                }
            }
        }

        private void InitPools()
        {
            if (floatingStatPopPool != null)
            {
                _floatingAnims = new FloatingPopAnim[floatingStatPopPool.Length];
                for (int i = 0; i < floatingStatPopPool.Length; i++)
                {
                    if (floatingStatPopPool[i] == null) continue;
                    floatingStatPopPool[i].gameObject.SetActive(false);
                    _floatingAnims[i].Text = floatingStatPopPool[i];
                    _floatingAnims[i].Rect = floatingStatPopPool[i].rectTransform;
                }
            }

            if (sparkBurstPool != null)
            {
                _sparkAnims = new SparkAnim[sparkBurstPool.Length];
                for (int i = 0; i < sparkBurstPool.Length; i++)
                {
                    if (sparkBurstPool[i] == null) continue;
                    sparkBurstPool[i].gameObject.SetActive(false);
                    _sparkAnims[i].Image = sparkBurstPool[i];
                    _sparkAnims[i].Rect = sparkBurstPool[i].rectTransform;
                }
            }
        }

        private void OnEnable()
        {
            Localization.LanguageChanged += RefreshAll;
            if (closeButton != null) closeButton.onClick.AddListener(HandleCloseClicked);
            if (openPrestigeButton != null) openPrestigeButton.onClick.AddListener(HandleOpenPrestigeClicked);
            if (centerMapButton != null) centerMapButton.onClick.AddListener(HandleCenterMapClicked);
            if (buyNodeButton != null) buyNodeButton.onClick.AddListener(HandleBuySelectedNodeClicked);
            if (tabTreeButton != null) tabTreeButton.onClick.AddListener(() => SelectTab(0));
            if (tabCoreButton != null) tabCoreButton.onClick.AddListener(() => SelectTab(1));

            SkillTreeJuiceSettings juice = GetJuice();
            if (hexNodes != null)
            {
                for (int i = 0; i < hexNodes.Length; i++)
                {
                    if (hexNodes[i] != null)
                    {
                        hexNodes[i].Bind(hexNodes[i].NodeId, HandleNodeSelected);
                        hexNodes[i].ConfigureJuice(juice);
                    }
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
                economyEvents.SkillNodePurchased += HandleSkillNodePurchased;
                economyEvents.PermanentPerkPurchased += HandlePermanentPerkPurchased;
                economyEvents.PrestigeCompleted += HandlePrestigeCompleted;
            }

            if (rebirthFlashImage != null) rebirthFlashImage.gameObject.SetActive(false);
            if (rebirthBannerRoot != null) rebirthBannerRoot.SetActive(false);
            _pendingSproutNodes.Clear();

            SelectTab(0);
            RefreshAll();
            SyncLinesImmediate();
            PlayOpeningSequence();
        }

        private void OnDisable()
        {
            Localization.LanguageChanged -= RefreshAll;
            if (closeButton != null) closeButton.onClick.RemoveListener(HandleCloseClicked);
            if (openPrestigeButton != null) openPrestigeButton.onClick.RemoveListener(HandleOpenPrestigeClicked);
            if (centerMapButton != null) centerMapButton.onClick.RemoveListener(HandleCenterMapClicked);
            if (buyNodeButton != null) buyNodeButton.onClick.RemoveListener(HandleBuySelectedNodeClicked);
            if (tabTreeButton != null) tabTreeButton.onClick.RemoveAllListeners();
            if (tabCoreButton != null) tabCoreButton.onClick.RemoveAllListeners();

            if (economyEvents != null)
            {
                economyEvents.CoinsChanged -= HandleEconomyRefresh;
                economyEvents.SkillNodePurchased -= HandleSkillNodePurchased;
                economyEvents.PermanentPerkPurchased -= HandlePermanentPerkPurchased;
                economyEvents.PrestigeCompleted -= HandlePrestigeCompleted;
            }

            if (_buyBtnRect != null && _capturedBuyPos) _buyBtnRect.anchoredPosition = _buyBtnRestPos;
            if (coinBadgeImage != null && _capturedCoinBadgeColor) coinBadgeImage.color = _coinBadgeRestColor;
            if (rebirthFlashImage != null) rebirthFlashImage.gameObject.SetActive(false);
            if (rebirthBannerRoot != null) rebirthBannerRoot.SetActive(false);
            _pendingSproutNodes.Clear();
        }

        private bool IsNodeVisible(SkillNodeDefinition def)
        {
            if (def == null) return false;
            if (!progressiveRevealEnabled) return true;
            if (_pendingSproutNodes.Contains(def.id)) return false;

            // Root node or already-owned nodes are always visible; children reveal once their direct parent reaches Lv.1.
            if (string.IsNullOrEmpty(def.parentId)) return true;
            if (skillTreeManager == null) return true;
            if (skillTreeManager.GetNodeLevel(def.id) >= 1) return true;
            return skillTreeManager.GetNodeLevel(def.parentId) >= 1;
        }

        // Node icons live on the hex prefabs, not in the catalog. Nodes without their own hex reuse the closest parent icon.
        public Sprite FindNodeIcon(string nodeId)
        {
            if (hexNodes == null || skillTreeManager == null || skillTreeManager.Catalog == null) return null;

            SkillNodeDefinition def = skillTreeManager.Catalog.FindNode(nodeId);
            while (def != null)
            {
                for (int i = 0; i < hexNodes.Length; i++)
                {
                    if (hexNodes[i] == null || hexNodes[i].NodeId != def.id) continue;
                    Sprite icon = hexNodes[i].IconSprite;
                    if (icon != null) return icon;
                }
                def = string.IsNullOrEmpty(def.parentId) ? null : skillTreeManager.Catalog.FindNode(def.parentId);
            }
            return null;
        }

        private void FrameVisibleNodes()
        {
            if (mapPanZoom == null || hexNodes == null) return;

            Vector2 min = Vector2.positiveInfinity;
            Vector2 max = Vector2.negativeInfinity;
            for (int i = 0; i < hexNodes.Length; i++)
            {
                HexNodeView view = hexNodes[i];
                if (view == null || !view.gameObject.activeSelf) continue;

                Vector2 pos = view.RectTransform.anchoredPosition;
                Vector2 half = view.RectTransform.sizeDelta * 0.5f;
                min = Vector2.Min(min, pos - half);
                max = Vector2.Max(max, pos + half);
            }

            if (min.x > max.x) mapPanZoom.CenterMap(instant: false);
            else mapPanZoom.FrameArea(Rect.MinMaxRect(min.x, min.y, max.x, max.y));
        }

        private SkillTreeJuiceSettings GetJuice()
        {
            return feelConfig != null ? feelConfig.SkillTreeJuice : SkillTreeJuiceSettings.Default;
        }

        private void PlayOpeningSequence()
        {
            if (hexNodes == null || hexNodes.Length == 0) return;

            SkillTreeJuiceSettings juice = GetJuice();
            float stagger = juice.nodeStaggerSec > 0f ? juice.nodeStaggerSec : 0.02f;

            // Stagger hex pop-ins outward from map center (0, 0) + select closest affordable node (§3.7-A).
            HexNodeView bestFocusNode = null;
            float bestFocusDistSq = float.MaxValue;

            for (int i = 0; i < hexNodes.Length; i++)
            {
                HexNodeView view = hexNodes[i];
                if (view == null || !view.gameObject.activeSelf) continue;

                float dist = view.RectTransform.anchoredPosition.magnitude;
                int ringIdx = Mathf.Clamp(Mathf.RoundToInt(dist / 160f), 0, 8);
                view.PlayOpenPopIn(ringIdx * stagger);

                if (skillTreeManager != null && skillTreeManager.CanBuyNode(view.NodeId))
                {
                    float dSq = dist * dist;
                    if (dSq < bestFocusDistSq)
                    {
                        bestFocusDistSq = dSq;
                        bestFocusNode = view;
                    }
                }
            }

            if (bestFocusNode != null)
            {
                _selectedNodeId = bestFocusNode.NodeId;
                RefreshNodes();
                RefreshDetailPanel();
            }

            // Frame the whole revealed tree so edge nodes are never cut off on narrow portrait screens.
            FrameVisibleNodes();
        }

        private UIPaletteTheme GetActivePalette()
        {
            bool cb = upgradeManager != null && upgradeManager.SaveData != null && upgradeManager.SaveData.colorblindMode;
            return uiPalette != null ? uiPalette.GetTheme(cb) : (cb ? UIPaletteTheme.Colorblind : UIPaletteTheme.Standard);
        }

        private void SyncLinesImmediate()
        {
            if (hexLines == null || skillTreeManager == null || skillTreeManager.Catalog == null) return;
            Color lockedLineColor = GetActivePalette().hexLineLocked;

            for (int i = 0; i < hexLines.Length; i++)
            {
                HexLineView line = hexLines[i];
                if (line == null) continue;

                SkillNodeDefinition childDef = skillTreeManager.Catalog.FindNode(line.ChildNodeId);
                bool parentUnlocked = childDef != null &&
                    (string.IsNullOrEmpty(childDef.parentId) || skillTreeManager.GetNodeLevel(childDef.parentId) >= 1);
                bool lineVisible = !progressiveRevealEnabled || parentUnlocked;
                line.SetVisibleAndUnlocked(lineVisible, parentUnlocked, lockedLineColor);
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
                            ? Localization.Format("REBIRTH! (+{0} PP)", prestigeManager.CalculatePendingPP())
                            : Localization.Format("REBIRTH ({0}/{1}m)", prestigeManager.CycleBestDistance, prestigeManager.RequiredDistance);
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
            Color lockedNodeColor = GetActivePalette().hexNodeLocked;

            for (int i = 0; i < hexNodes.Length; i++)
            {
                HexNodeView view = hexNodes[i];
                if (view == null) continue;

                SkillNodeDefinition def = skillTreeManager.Catalog.FindNode(view.NodeId);
                if (def == null) continue;

                bool visible = IsNodeVisible(def);
                if (view.gameObject.activeSelf != visible)
                {
                    view.gameObject.SetActive(visible);
                }
                if (!visible) continue;

                int lvl = skillTreeManager.GetNodeLevel(def.id);
                SkillNodeState state = skillTreeManager.GetNodeState(def.id);
                bool canBuy = skillTreeManager.CanBuyNode(def.id);
                view.Refresh(def, lvl, state, canBuy, def.id == _selectedNodeId, lockedNodeColor);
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

            if (detailNameText != null) detailNameText.text = Localization.Get(def.displayName);
            if (detailMetaText != null) detailMetaText.SetText(Localization.Get("Lv. {0}/{1}"), lvl, def.maxLevel);
            if (detailEffectText != null) detailEffectText.text = Localization.Get(def.description);

            // Keep button clickable while not Maxed so unaffordable/locked taps deliver denied-shake feedback (§3.7-C).
            if (buyNodeButton != null) buyNodeButton.interactable = state != SkillNodeState.Maxed;
            if (buyNodeLabelText != null)
            {
                if (state == SkillNodeState.Maxed) buyNodeLabelText.SetText(Localization.Get("MAX"));
                else if (state == SkillNodeState.PrestigeLocked) buyNodeLabelText.SetText(Localization.Get("REBIRTH {0} REQUIRED"), def.minPrestige);
                else if (state == SkillNodeState.ParentLocked) buyNodeLabelText.SetText(Localization.Get("UNLOCK PARENT FIRST"));
                else buyNodeLabelText.SetText(Localization.Get("BUY  {0}"), cost);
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
            SkillTreeJuiceSettings juice = GetJuice();
            SkillNodeState state = skillTreeManager != null ? skillTreeManager.GetNodeState(nodeId) : SkillNodeState.Available;

            if (state == SkillNodeState.PrestigeLocked || state == SkillNodeState.ParentLocked)
            {
                if (_nodeLookup.TryGetValue(nodeId, out HexNodeView lockedView))
                {
                    lockedView.PlayLockRattle(juice.lockRattleDeg, juice.lockRattleSec);
                }
                _audio?.Play("ui.buy.fail");
                runEvents?.RaiseHapticRequested(HapticTier.Light);
                _selectedNodeId = nodeId;
                RefreshNodes();
                RefreshDetailPanel();
                return;
            }

            // Second tap on already-selected node: attempt purchase or play denied feedback.
            if (_selectedNodeId == nodeId && state != SkillNodeState.Maxed)
            {
                if (skillTreeManager != null && skillTreeManager.CanBuyNode(nodeId))
                {
                    uiRequests?.RaiseSkillNodeBuy(nodeId);
                }
                else
                {
                    TriggerDeniedFeedback();
                }
                return;
            }

            _selectedNodeId = nodeId;
            _audio?.Play("ui.click");
            runEvents?.RaiseHapticRequested(HapticTier.Selection);
            RefreshNodes();
            RefreshDetailPanel();
        }

        private void HandleBuySelectedNodeClicked()
        {
            if (string.IsNullOrEmpty(_selectedNodeId) || skillTreeManager == null) return;

            SkillNodeState state = skillTreeManager.GetNodeState(_selectedNodeId);
            if (state == SkillNodeState.Maxed) return;

            if (state == SkillNodeState.PrestigeLocked || state == SkillNodeState.ParentLocked)
            {
                SkillTreeJuiceSettings juice = GetJuice();
                if (_nodeLookup.TryGetValue(_selectedNodeId, out HexNodeView lockedView))
                {
                    lockedView.PlayLockRattle(juice.lockRattleDeg, juice.lockRattleSec);
                }
                TriggerDeniedFeedback();
                return;
            }

            if (skillTreeManager.CanBuyNode(_selectedNodeId))
            {
                uiRequests?.RaiseSkillNodeBuy(_selectedNodeId);
            }
            else
            {
                TriggerDeniedFeedback();
            }
        }

        private void TriggerDeniedFeedback()
        {
            SkillTreeJuiceSettings juice = GetJuice();
            _deniedShakePx = juice.deniedShakePx > 0.5f ? juice.deniedShakePx : 10f;
            _deniedShakeDur = juice.deniedShakeSec > 0.05f ? juice.deniedShakeSec : 0.18f;
            _deniedShakeTimer = _deniedShakeDur;
            _coinFlashTimer = 0.24f;

            _audio?.Play("ui.buy.fail");
            runEvents?.RaiseHapticRequested(HapticTier.Light);
        }

        private void HandleSkillNodePurchased(string nodeId, int newLevel)
        {
            SkillTreeJuiceSettings juice = GetJuice();
            SkillTreeCatalogSO catalog = skillTreeManager != null ? skillTreeManager.Catalog : null;

            // If this node just reached Lv.1, hold its newly sprouting children hidden while their lines draw out (0.28s).
            List<string> sproutingChildren = null;
            if (newLevel == 1 && catalog != null)
            {
                int count = catalog.NodeCount;
                for (int i = 0; i < count; i++)
                {
                    SkillNodeDefinition childDef = catalog.GetNodeAt(i);
                    if (childDef == null || childDef.parentId != nodeId) continue;
                    if (_nodeLookup.TryGetValue(childDef.id, out HexNodeView childView) && !childView.gameObject.activeSelf)
                    {
                        sproutingChildren ??= new List<string>(4);
                        sproutingChildren.Add(childDef.id);
                        _pendingSproutNodes.Add(childDef.id);
                    }
                }
            }

            RefreshAll();

            SkillNodeDefinition def = catalog != null ? catalog.FindNode(nodeId) : null;
            bool isMaxed = def != null && newLevel >= def.maxLevel;

            if (_nodeLookup.TryGetValue(nodeId, out HexNodeView nodeView))
            {
                nodeView.PlayBuyPop(isMaxed, juice.buyPopScale, juice.buyPopDurationSec);
                Color branchColor = GetBranchColor(def != null ? def.branch : SkillBranch.Economy);
                SpawnSparkBurst(nodeView.RectTransform.anchoredPosition, branchColor, isMaxed ? 10 : 7);

                if (def != null)
                {
                    SpawnFloatingStatPop(nodeView.RectTransform.anchoredPosition, FormatShortStatGain(def), branchColor, juice.floatingTextDurationSec);
                }
            }

            // Ascending pitch ladder per level (§3.7-C)
            if (isMaxed)
            {
                _audio?.Play("stg.launch.perfect");
                runEvents?.RaiseHapticRequested(HapticTier.Success);
            }
            else
            {
                _audio?.Play("ui.upgrade.buy", newLevel * juice.buyPipPitchStep);
                runEvents?.RaiseHapticRequested(HapticTier.Light);
            }

            // First time reaching Lv.1: draw outgoing energy lines (0.28s) -> sprout new child hexes out of the tips!
            if (sproutingChildren != null)
            {
                for (int i = 0; i < sproutingChildren.Count; i++)
                {
                    string childId = sproutingChildren[i];
                    void RevealChild()
                    {
                        _pendingSproutNodes.Remove(childId);
                        if (_nodeLookup.TryGetValue(childId, out HexNodeView childView) && catalog != null)
                        {
                            SkillNodeDefinition cDef = catalog.FindNode(childId);
                            if (cDef != null)
                            {
                                childView.gameObject.SetActive(true);
                                int cLvl = skillTreeManager.GetNodeLevel(cDef.id);
                                SkillNodeState cState = skillTreeManager.GetNodeState(cDef.id);
                                bool cCanBuy = skillTreeManager.CanBuyNode(cDef.id);
                                childView.Refresh(cDef, cLvl, cState, cCanBuy, cDef.id == _selectedNodeId);
                                childView.PlaySproutReveal(0.26f);
                                SpawnSparkBurst(childView.RectTransform.anchoredPosition, GetBranchColor(cDef.branch), 5);
                            }
                        }
                    }

                    if (_lineLookup.TryGetValue(childId, out HexLineView lineView))
                    {
                        lineView.PlayEnergyFlow(juice.edgeUnlockFillSec, RevealChild);
                    }
                    else
                    {
                        RevealChild();
                    }
                }
            }
        }

        private void HandlePermanentPerkPurchased(string perkId, int _)
        {
            RefreshAll();
            if (_perkLookup.TryGetValue(perkId, out PrestigePerkCardView card))
            {
                card.PlayCosmicWave();
            }
            _audio?.Play("ui.upgrade.buy", 0.25f);
            runEvents?.RaiseHapticRequested(HapticTier.Medium);
        }

        // Stages 2 & 3 of the Rebirth Ritual: WCAG-safe flash -> focus newly unlocked Prestige node -> lock break + celebration banner (§3.7-D).
        private void HandlePrestigeCompleted(int newPrestigeLevel, int earnedPP)
        {
            _pendingSproutNodes.Clear();
            _selectedNodeId = "eco_coins";
            SelectTab(0);
            RefreshAll();
            SyncLinesImmediate();

            // Stage 2: Single WCAG-safe gold flash (soft tint when reduceFlashing is enabled)
            bool reduceFlash = upgradeManager != null && upgradeManager.SaveData != null && upgradeManager.SaveData.reduceFlashing;
            if (rebirthFlashImage != null)
            {
                rebirthFlashImage.gameObject.SetActive(true);
                Color c = rebirthFlashImage.color;
                c.a = reduceFlash ? 0.25f : 0.78f;
                rebirthFlashImage.color = c;
                _rebirthFlashTimer = 0.55f;
            }

            _audio?.Play("stg.launch.perfect");
            runEvents?.RaiseHapticRequested(HapticTier.Success);

            // Stage 3: Focus newly unlocked "Rebirth X" node + lock-break burst + celebration banner
            SkillTreeJuiceSettings juice = GetJuice();
            HexNodeView firstUnlockedNode = null;
            if (skillTreeManager != null && skillTreeManager.Catalog != null)
            {
                SkillTreeCatalogSO catalog = skillTreeManager.Catalog;
                int count = catalog.NodeCount;
                for (int i = 0; i < count; i++)
                {
                    SkillNodeDefinition n = catalog.GetNodeAt(i);
                    if (n != null && n.minPrestige == newPrestigeLevel && _nodeLookup.TryGetValue(n.id, out HexNodeView view))
                    {
                        if (firstUnlockedNode == null) firstUnlockedNode = view;
                        view.PlayLockBreak();
                    }
                }
            }

            if (firstUnlockedNode != null)
            {
                mapPanZoom?.FocusOnNode(firstUnlockedNode.RectTransform, 0.45f);
            }
            else
            {
                FrameVisibleNodes();
            }

            if (rebirthBannerRoot != null)
            {
                rebirthBannerRoot.SetActive(true);
                _rebirthBannerTimer = Mathf.Max(2.6f, juice.prestigeLockBreakSequenceSec + 1.6f);
                if (rebirthBannerText != null && prestigeManager != null)
                {
                    rebirthBannerText.text = Localization.Format("REBIRTH P{0}!  x{1:0.00} COINS  +{2} PP", newPrestigeLevel, prestigeManager.CurrentCoinMultiplier, earnedPP);
                }
            }
        }

        private void SpawnFloatingStatPop(Vector2 nodePos, string label, Color color, float durationSec)
        {
            if (_floatingAnims == null || _floatingAnims.Length == 0) return;

            int idx = _floatingCursor % _floatingAnims.Length;
            _floatingCursor++;
            if (_floatingAnims[idx].Text == null) return;

            _floatingAnims[idx].StartPos = nodePos + new Vector2(0f, 52f);
            _floatingAnims[idx].Rect.anchoredPosition = _floatingAnims[idx].StartPos;
            _floatingAnims[idx].Text.text = label;
            _floatingAnims[idx].Text.color = color;
            _floatingAnims[idx].Text.gameObject.SetActive(true);
            _floatingAnims[idx].Elapsed = 0f;
            _floatingAnims[idx].Duration = Mathf.Max(0.25f, durationSec);
            _floatingAnims[idx].Active = true;
        }

        private void SpawnSparkBurst(Vector2 centerPos, Color color, int count)
        {
            if (_sparkAnims == null || _sparkAnims.Length == 0) return;

            int n = Mathf.Min(count, _sparkAnims.Length);
            float step = (Mathf.PI * 2f) / Mathf.Max(1, n);
            for (int i = 0; i < n; i++)
            {
                if (_sparkAnims[i].Image == null) continue;
                float angle = step * i + UnityEngine.Random.Range(-0.22f, 0.22f);
                float speed = UnityEngine.Random.Range(145f, 250f);
                _sparkAnims[i].StartPos = centerPos;
                _sparkAnims[i].Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                _sparkAnims[i].Rect.anchoredPosition = centerPos;
                _sparkAnims[i].Rect.localScale = Vector3.one;
                _sparkAnims[i].Image.color = color;
                _sparkAnims[i].Image.gameObject.SetActive(true);
                _sparkAnims[i].Elapsed = 0f;
                _sparkAnims[i].Duration = UnityEngine.Random.Range(0.28f, 0.42f);
                _sparkAnims[i].Active = true;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // Denied buy button shake ±10px (§3.7-C)
            if (_deniedShakeTimer > 0f && _buyBtnRect != null && _capturedBuyPos)
            {
                _deniedShakeTimer = Mathf.Max(0f, _deniedShakeTimer - dt);
                float t = 1f - (_deniedShakeTimer / Mathf.Max(0.01f, _deniedShakeDur));
                float offsetX = Mathf.Sin(t * Mathf.PI * 6f) * _deniedShakePx * (1f - t);
                _buyBtnRect.anchoredPosition = _buyBtnRestPos + new Vector2(offsetX, 0f);
                if (_deniedShakeTimer <= 0f) _buyBtnRect.anchoredPosition = _buyBtnRestPos;
            }

            // CoinBadge brief red flash
            if (_coinFlashTimer > 0f && coinBadgeImage != null && _capturedCoinBadgeColor)
            {
                _coinFlashTimer = Mathf.Max(0f, _coinFlashTimer - dt);
                float t = _coinFlashTimer / 0.24f;
                bool cb = upgradeManager != null && upgradeManager.SaveData != null && upgradeManager.SaveData.colorblindMode;
                Color denied = uiPalette != null ? uiPalette.GetTheme(cb).deniedFlashTint : CoinDeniedTint;
                coinBadgeImage.color = Color.Lerp(_coinBadgeRestColor, denied, t);
                if (_coinFlashTimer <= 0f) coinBadgeImage.color = _coinBadgeRestColor;
            }

            // Floating stat pop pool
            if (_floatingAnims != null)
            {
                for (int i = 0; i < _floatingAnims.Length; i++)
                {
                    if (!_floatingAnims[i].Active) continue;
                    _floatingAnims[i].Elapsed += dt;
                    float t = Mathf.Clamp01(_floatingAnims[i].Elapsed / _floatingAnims[i].Duration);
                    float y = Mathf.Lerp(0f, 72f, 1f - (1f - t) * (1f - t));
                    _floatingAnims[i].Rect.anchoredPosition = _floatingAnims[i].StartPos + new Vector2(0f, y);
                    Color c = _floatingAnims[i].Text.color;
                    c.a = t < 0.65f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.65f) / 0.35f);
                    _floatingAnims[i].Text.color = c;
                    if (t >= 1f)
                    {
                        _floatingAnims[i].Active = false;
                        _floatingAnims[i].Text.gameObject.SetActive(false);
                    }
                }
            }

            // Radial spark burst pool
            if (_sparkAnims != null)
            {
                for (int i = 0; i < _sparkAnims.Length; i++)
                {
                    if (!_sparkAnims[i].Active) continue;
                    _sparkAnims[i].Elapsed += dt;
                    float t = Mathf.Clamp01(_sparkAnims[i].Elapsed / _sparkAnims[i].Duration);
                    float eased = 1f - (1f - t) * (1f - t);
                    _sparkAnims[i].Rect.anchoredPosition = _sparkAnims[i].StartPos + _sparkAnims[i].Velocity * (_sparkAnims[i].Duration * eased);
                    float s = Mathf.Lerp(1.1f, 0.2f, t);
                    _sparkAnims[i].Rect.localScale = new Vector3(s, s, 1f);
                    Color c = _sparkAnims[i].Image.color;
                    c.a = 1f - t;
                    _sparkAnims[i].Image.color = c;
                    if (t >= 1f)
                    {
                        _sparkAnims[i].Active = false;
                        _sparkAnims[i].Image.gameObject.SetActive(false);
                    }
                }
            }

            // Rebirth WCAG-safe flash fade
            if (_rebirthFlashTimer > 0f && rebirthFlashImage != null)
            {
                _rebirthFlashTimer = Mathf.Max(0f, _rebirthFlashTimer - dt);
                Color c = rebirthFlashImage.color;
                c.a = Mathf.MoveTowards(c.a, 0f, dt * 1.5f);
                rebirthFlashImage.color = c;
                if (_rebirthFlashTimer <= 0f || c.a <= 0.005f)
                {
                    rebirthFlashImage.gameObject.SetActive(false);
                }
            }

            // Rebirth celebration banner auto-hide
            if (_rebirthBannerTimer > 0f && rebirthBannerRoot != null)
            {
                _rebirthBannerTimer = Mathf.Max(0f, _rebirthBannerTimer - dt);
                if (_rebirthBannerTimer <= 0f)
                {
                    rebirthBannerRoot.SetActive(false);
                }
            }
        }

        private Color GetBranchColor(SkillBranch branch)
        {
            bool cb = upgradeManager != null && upgradeManager.SaveData != null && upgradeManager.SaveData.colorblindMode;
            if (uiPalette != null) return uiPalette.GetBranchColor(branch, cb);
            UIPaletteTheme t = cb ? UIPaletteTheme.Colorblind : UIPaletteTheme.Standard;
            return branch switch
            {
                SkillBranch.Economy => t.branchEconomy,
                SkillBranch.Speed => t.branchSpeed,
                SkillBranch.Air => t.branchAir,
                SkillBranch.Smash => t.branchSmash,
                _ => Color.white
            };
        }

        private static string FormatShortStatGain(SkillNodeDefinition def)
        {
            if (def.perLevel <= 0f) return Localization.ToUpper(Localization.Get(def.displayName)) + "!";
            if (def.perLevel < 1f)
            {
                int pct = Mathf.RoundToInt(def.perLevel * 100f);
                return $"+{pct}% {Localization.ToUpper(Localization.Get(def.displayName))}!";
            }
            return $"+{def.perLevel:0.#} {Localization.ToUpper(Localization.Get(def.displayName))}!";
        }

        private void HandlePerkBuyClicked(string perkId) => uiRequests?.RaisePermanentPerkBuy(perkId);
        private void HandleOpenPrestigeClicked() => uiRequests?.RaiseOpenPrestigeModal();
        private void HandleCloseClicked() => uiRequests?.RaiseCloseSkillTree();
        private void HandleCenterMapClicked() => FrameVisibleNodes();
        private void HandleEconomyRefresh(int _) => RefreshAll();
    }
}
