using UnityEngine;
using LaunchYourCar.Data;
using LaunchYourCar.Events;
using LaunchYourCar.Save;

namespace LaunchYourCar.Economy
{
    public class SkillTreeManager : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private SkillTreeCatalogSO catalog;
        [SerializeField] private UpgradeManager upgradeManager;

        [Header("Events")]
        [SerializeField] private EconomyEventsSO economyEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        public SkillTreeCatalogSO Catalog => catalog;

        private void OnEnable()
        {
            if (uiRequests != null)
            {
                uiRequests.SkillNodeBuyRequested += HandleNodeBuyRequested;
                uiRequests.PermanentPerkBuyRequested += HandlePermanentPerkBuyRequested;
            }
        }

        private void OnDisable()
        {
            if (uiRequests != null)
            {
                uiRequests.SkillNodeBuyRequested -= HandleNodeBuyRequested;
                uiRequests.PermanentPerkBuyRequested -= HandlePermanentPerkBuyRequested;
            }
        }

        public int GetNodeLevel(string nodeId)
        {
            return upgradeManager != null && upgradeManager.SaveData != null
                ? upgradeManager.SaveData.GetSkillNodeLevel(nodeId)
                : 0;
        }

        public int GetPermanentPerkLevel(string perkId)
        {
            return upgradeManager != null && upgradeManager.SaveData != null
                ? upgradeManager.SaveData.GetPermanentPerkLevel(perkId)
                : 0;
        }

        public SkillNodeState GetNodeState(string nodeId)
        {
            if (catalog == null || upgradeManager == null || upgradeManager.SaveData == null)
                return SkillNodeState.ParentLocked;

            SkillNodeDefinition def = catalog.FindNode(nodeId);
            if (def == null) return SkillNodeState.ParentLocked;

            SaveData save = upgradeManager.SaveData;
            int lvl = save.GetSkillNodeLevel(nodeId);
            if (lvl >= def.maxLevel) return SkillNodeState.Maxed;
            if (lvl > 0) return SkillNodeState.Owned;
            if (save.prestigeLevel < def.minPrestige) return SkillNodeState.PrestigeLocked;

            if (!string.IsNullOrEmpty(def.parentId) && save.GetSkillNodeLevel(def.parentId) < 1)
            {
                return SkillNodeState.ParentLocked;
            }

            return SkillNodeState.Available;
        }

        public int GetNodeCost(string nodeId)
        {
            if (catalog == null || upgradeManager == null || upgradeManager.SaveData == null) return -1;
            SkillNodeDefinition def = catalog.FindNode(nodeId);
            if (def == null) return -1;

            int lvl = upgradeManager.SaveData.GetSkillNodeLevel(nodeId);
            int discountLvl = upgradeManager.SaveData.GetPermanentPerkLevel("pp_discount");
            return def.GetCost(lvl, discountLvl);
        }

        public bool CanBuyNode(string nodeId)
        {
            SkillNodeState state = GetNodeState(nodeId);
            if (state != SkillNodeState.Available && state != SkillNodeState.Owned) return false;

            int cost = GetNodeCost(nodeId);
            return cost >= 0 && upgradeManager != null && upgradeManager.Coins >= cost;
        }

        public bool TryPurchaseNode(string nodeId)
        {
            if (!CanBuyNode(nodeId)) return false;

            SaveData save = upgradeManager.SaveData;
            int cost = GetNodeCost(nodeId);
            if (cost > 0 && save.coins < cost) return false;

            save.coins -= cost;
            int nextLevel = save.GetSkillNodeLevel(nodeId) + 1;
            save.SetSkillNodeLevel(nodeId, nextLevel);

            upgradeManager.RecalculateAndNotify();
            upgradeManager.SaveNow();

            economyEvents?.RaiseCoinsChanged(save.coins);
            economyEvents?.RaiseSkillNodePurchased(nodeId, nextLevel);
            return true;
        }

        public int GetPermanentPerkCostPP(string perkId)
        {
            if (catalog == null || upgradeManager == null || upgradeManager.SaveData == null) return -1;
            PermanentPerkDefinition def = catalog.FindPerk(perkId);
            if (def == null) return -1;
            return def.GetCostPP(upgradeManager.SaveData.GetPermanentPerkLevel(perkId));
        }

        public bool CanBuyPermanentPerk(string perkId)
        {
            if (upgradeManager == null || upgradeManager.SaveData == null) return false;
            int cost = GetPermanentPerkCostPP(perkId);
            return cost > 0 && upgradeManager.SaveData.prestigePoints >= cost;
        }

        public bool TryPurchasePermanentPerk(string perkId)
        {
            if (!CanBuyPermanentPerk(perkId)) return false;

            SaveData save = upgradeManager.SaveData;
            int cost = GetPermanentPerkCostPP(perkId);
            save.prestigePoints -= cost;
            int nextLevel = save.GetPermanentPerkLevel(perkId) + 1;
            save.SetPermanentPerkLevel(perkId, nextLevel);

            upgradeManager.RecalculateAndNotify();
            upgradeManager.SaveNow();

            economyEvents?.RaisePermanentPerkPurchased(perkId, nextLevel);
            return true;
        }

        public string FindCheapestSuggestedNodeId()
        {
            if (catalog == null) return null;

            string bestAffordableId = null;
            int bestAffordableCost = int.MaxValue;
            string bestAvailableId = null;
            int bestAvailableCost = int.MaxValue;

            for (int i = 0; i < catalog.NodeCount; i++)
            {
                SkillNodeDefinition def = catalog.GetNodeAt(i);
                if (def == null || def.id == "root_launch") continue;

                SkillNodeState state = GetNodeState(def.id);
                if (state != SkillNodeState.Available && state != SkillNodeState.Owned) continue;

                int cost = GetNodeCost(def.id);
                if (cost <= 0) continue;

                if (CanBuyNode(def.id) && cost < bestAffordableCost)
                {
                    bestAffordableCost = cost;
                    bestAffordableId = def.id;
                }

                if (cost < bestAvailableCost)
                {
                    bestAvailableCost = cost;
                    bestAvailableId = def.id;
                }
            }

            return !string.IsNullOrEmpty(bestAffordableId) ? bestAffordableId : bestAvailableId;
        }

        public bool HasAnyAffordableNode()
        {
            if (catalog == null) return false;
            for (int i = 0; i < catalog.NodeCount; i++)
            {
                SkillNodeDefinition def = catalog.GetNodeAt(i);
                if (def != null && def.id != "root_launch" && CanBuyNode(def.id))
                {
                    return true;
                }
            }
            return false;
        }

        private void HandleNodeBuyRequested(string nodeId) => TryPurchaseNode(nodeId);
        private void HandlePermanentPerkBuyRequested(string perkId) => TryPurchasePermanentPerk(perkId);
    }
}
