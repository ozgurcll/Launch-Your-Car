using UnityEngine;
using LaunchYourCar.Data;
using LaunchYourCar.Events;
using LaunchYourCar.Save;

namespace LaunchYourCar.Economy
{
    public class PrestigeManager : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private PrestigeConfigSO prestigeConfig;
        [SerializeField] private UpgradeManager upgradeManager;

        [Header("Events")]
        [SerializeField] private EconomyEventsSO economyEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        public PrestigeConfigSO Config => prestigeConfig;
        public int CurrentPrestigeLevel => upgradeManager != null && upgradeManager.SaveData != null ? upgradeManager.SaveData.prestigeLevel : 0;
        public int PrestigePoints => upgradeManager != null && upgradeManager.SaveData != null ? upgradeManager.SaveData.prestigePoints : 0;
        public int CycleBestDistance => upgradeManager != null && upgradeManager.SaveData != null ? upgradeManager.SaveData.cycleBestDistanceMeters : 0;
        public int AllTimeBestDistance => upgradeManager != null && upgradeManager.SaveData != null ? upgradeManager.SaveData.allTimeBestDistanceMeters : 0;

        public int RequiredDistance => prestigeConfig != null ? prestigeConfig.GetRequiredDistance(CurrentPrestigeLevel) : 850;
        public bool CanPrestige => CycleBestDistance >= RequiredDistance;
        public float CurrentCoinMultiplier => prestigeConfig != null ? prestigeConfig.GetCoinMultiplier(CurrentPrestigeLevel) : 1f;
        public float NextCoinMultiplier => prestigeConfig != null ? prestigeConfig.GetCoinMultiplier(CurrentPrestigeLevel + 1) : 1.65f;

        private void OnEnable()
        {
            if (uiRequests != null)
            {
                uiRequests.ConfirmPrestigeRequested += HandleConfirmPrestigeRequested;
            }
        }

        private void OnDisable()
        {
            if (uiRequests != null)
            {
                uiRequests.ConfirmPrestigeRequested -= HandleConfirmPrestigeRequested;
            }
        }

        public int CalculatePendingPP()
        {
            if (prestigeConfig == null || upgradeManager == null || upgradeManager.SaveData == null) return 0;
            int extraPPLvl = upgradeManager.SaveData.GetPermanentPerkLevel("pp_extra_pp");
            return prestigeConfig.CalculateEarnedPP(CurrentPrestigeLevel, CycleBestDistance, extraPPLvl);
        }

        public PrestigeTierDefinition GetCurrentTierDefinition()
        {
            return prestigeConfig != null ? prestigeConfig.GetTierDefinition(CurrentPrestigeLevel) : null;
        }

        public bool TryExecutePrestige()
        {
            if (!CanPrestige || upgradeManager == null || upgradeManager.SaveData == null || prestigeConfig == null)
                return false;

            SaveData save = upgradeManager.SaveData;
            int earnedPP = CalculatePendingPP();
            PrestigeTierDefinition tierDef = prestigeConfig.GetTierDefinition(save.prestigeLevel);

            // 1. Grant permanent prestige progression (owned cars & permanent perks are NEVER wiped).
            save.prestigeLevel++;
            save.prestigePoints += earnedPP;

            if (tierDef != null && tierDef.unlockCarIds != null)
            {
                for (int i = 0; i < tierDef.unlockCarIds.Length; i++)
                {
                    save.TryMarkCarUnlocked(tierDef.unlockCarIds[i]);
                }
            }

            // 2. Reset cycle state: coins (with pp_start_coins bonus), cycle best, cycle milestones, normal skill tree nodes.
            int startCoinsLvl = save.GetPermanentPerkLevel("pp_start_coins");
            save.coins = 300 * save.prestigeLevel * startCoinsLvl;
            save.cycleBestDistanceMeters = 0;
            save.milestonesClaimed.Clear();
            save.upgradeLevels.Clear();
            save.skillNodeLevels.Clear();
            save.SetSkillNodeLevel("root_launch", 1);

            // 3. Apply Workshop Memory (pp_keep_equip): keep Wings, Big Tires & Nitro at Lv.1 after Rebirth.
            if (save.GetPermanentPerkLevel("pp_keep_equip") > 0)
            {
                save.SetSkillNodeLevel("spd_top", 1);
                save.SetSkillNodeLevel("spd_nitro", 1);
                save.SetSkillNodeLevel("air_wings", 1);
                save.SetSkillNodeLevel("air_tires", 1);
            }

            upgradeManager.RecalculateAndNotify();
            upgradeManager.SaveNow();

            economyEvents?.RaiseCoinsChanged(save.coins);
            economyEvents?.RaisePrestigeCompleted(save.prestigeLevel, save.prestigePoints);
            economyEvents?.RaiseToastRequested(Localization.Format("REBIRTH P{0}! +{1} PP", save.prestigeLevel, earnedPP));
            return true;
        }

        private void HandleConfirmPrestigeRequested()
        {
            TryExecutePrestige();
        }
    }
}
