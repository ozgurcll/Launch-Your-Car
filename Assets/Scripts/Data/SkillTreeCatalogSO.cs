using System;
using UnityEngine;

namespace LaunchYourCar.Data
{
    public enum SkillBranch
    {
        Core = 0,
        Economy = 1,
        Speed = 2,
        Air = 3,
        Smash = 4
    }

    public enum SkillNodeState
    {
        PrestigeLocked = 0,
        ParentLocked = 1,
        Available = 2,
        Owned = 3,
        Maxed = 4
    }

    [Serializable]
    public class SkillNodeDefinition
    {
        public string id;
        public string displayName;
        public string description;
        public SkillBranch branch;
        public string parentId;
        [Min(0)] public int minPrestige;
        [Min(1)] public int maxLevel = 5;
        [Min(0)] public int baseCost = 40;
        [Min(1f)] public float growth = 1.45f;
        public string statKey;
        public float perLevel;
        public Vector2Int hexCoord;

        public int GetCost(int currentLevel, int discountPerkLevel)
        {
            if (currentLevel >= maxLevel) return -1;
            if (baseCost <= 0) return 0;
            float discountMult = Mathf.Max(0.5f, 1f - 0.06f * Mathf.Max(0, discountPerkLevel));
            return Mathf.RoundToInt(baseCost * Mathf.Pow(growth, currentLevel) * discountMult);
        }
    }

    [Serializable]
    public class PermanentPerkDefinition
    {
        public string id;
        public string displayName;
        public string description;
        [Min(1)] public int maxLevel = 5;
        public int[] costsPP = { 2, 3, 5, 8, 12 };
        public float perLevel;

        public int GetCostPP(int currentLevel)
        {
            if (currentLevel >= maxLevel || costsPP == null || costsPP.Length == 0) return -1;
            int idx = Mathf.Clamp(currentLevel, 0, costsPP.Length - 1);
            return costsPP[idx];
        }
    }

    [CreateAssetMenu(fileName = "SkillTreeCatalog", menuName = "LaunchYourCar/Config/Skill Tree Catalog")]
    public class SkillTreeCatalogSO : ScriptableObject
    {
        [Header("26 Hex Skill Tree Nodes (1 Root + 25 Normal — GDD §4 & §8)")]
        [SerializeField] private SkillNodeDefinition[] nodes =
        {
            // Core
            new SkillNodeDefinition { id = "root_launch",      displayName = "Quick Launch",       description = "Unlocks all 4 branches",                              branch = SkillBranch.Core,    parentId = "",                minPrestige = 0, maxLevel = 1, baseCost = 0,     growth = 1.00f, statKey = "unlock_root",     perLevel = 1.00f, hexCoord = new Vector2Int(0, 0) },

            // Branch 1: Economy (6)
            new SkillNodeDefinition { id = "eco_coins",        displayName = "More Coins",         description = "+12% distance & general coin income per level",        branch = SkillBranch.Economy, parentId = "root_launch",     minPrestige = 0, maxLevel = 5, baseCost = 40,    growth = 1.45f, statKey = "coinMultAdd",     perLevel = 0.12f, hexCoord = new Vector2Int(-1, 0) },
            new SkillNodeDefinition { id = "eco_super_coins",  displayName = "Super Coins",        description = "+20% road pickup coin value per level",                branch = SkillBranch.Economy, parentId = "eco_coins",       minPrestige = 0, maxLevel = 5, baseCost = 140,   growth = 1.50f, statKey = "pickupCoinAdd",   perLevel = 0.20f, hexCoord = new Vector2Int(-2, 1) },
            new SkillNodeDefinition { id = "eco_air_coins",    displayName = "Air Coins",          description = "+25% Air & Stunt Combo coin bonus per level",          branch = SkillBranch.Economy, parentId = "eco_super_coins", minPrestige = 1, maxLevel = 5, baseCost = 450,   growth = 1.55f, statKey = "stuntCoinAdd",    perLevel = 0.25f, hexCoord = new Vector2Int(-3, 1) },
            new SkillNodeDefinition { id = "eco_magnet",       displayName = "Gold Magnet",        description = "+1.0m coin magnet radius for all cars per level",      branch = SkillBranch.Economy, parentId = "eco_coins",       minPrestige = 1, maxLevel = 3, baseCost = 600,   growth = 1.80f, statKey = "magnetRadiusAdd", perLevel = 1.00f, hexCoord = new Vector2Int(-1, 1) },
            new SkillNodeDefinition { id = "eco_mega_coins",   displayName = "Mega Coins",         description = "x1.15 multiplicative total run income per level",      branch = SkillBranch.Economy, parentId = "eco_super_coins", minPrestige = 3, maxLevel = 3, baseCost = 4500,  growth = 2.00f, statKey = "coinMultFactor",  perLevel = 0.15f, hexCoord = new Vector2Int(-2, 2) },
            new SkillNodeDefinition { id = "eco_jackpot",      displayName = "Gold Rain",          description = "Surprise coin burst every 500m (+40% per level)",      branch = SkillBranch.Economy, parentId = "eco_mega_coins",  minPrestige = 5, maxLevel = 3, baseCost = 28000, growth = 2.20f, statKey = "distanceJackpot", perLevel = 0.40f, hexCoord = new Vector2Int(-2, 3) },

            // Branch 2: Speed (8)
            new SkillNodeDefinition { id = "spd_top",          displayName = "Super Launch",       description = "+9% top speed per level",                              branch = SkillBranch.Speed,   parentId = "root_launch",     minPrestige = 0, maxLevel = 5, baseCost = 45,    growth = 1.45f, statKey = "maxSpeedAdd",     perLevel = 0.09f, hexCoord = new Vector2Int(1, 0) },
            new SkillNodeDefinition { id = "spd_fuel",         displayName = "Wide Tank",          description = "+1.0s fuel capacity per level",                        branch = SkillBranch.Speed,   parentId = "spd_top",         minPrestige = 0, maxLevel = 5, baseCost = 40,    growth = 1.45f, statKey = "fuelSecondsAdd",  perLevel = 1.00f, hexCoord = new Vector2Int(1, 1) },
            new SkillNodeDefinition { id = "spd_nitro",        displayName = "Nitro System",       description = "Unlocks Nitro (1 charge) & +0.35s duration per level", branch = SkillBranch.Speed,   parentId = "spd_top",         minPrestige = 0, maxLevel = 3, baseCost = 180,   growth = 1.70f, statKey = "nitroUnlockDur",  perLevel = 0.35f, hexCoord = new Vector2Int(2, 0) },
            new SkillNodeDefinition { id = "spd_mega_launch",  displayName = "Mega Launch",        description = "+8% Great/Perfect launch speed & +0.02 green zone",    branch = SkillBranch.Speed,   parentId = "spd_top",         minPrestige = 1, maxLevel = 5, baseCost = 380,   growth = 1.55f, statKey = "launchPowerAdd",  perLevel = 0.08f, hexCoord = new Vector2Int(2, 1) },
            new SkillNodeDefinition { id = "spd_roll",         displayName = "Super Roll",         description = "-7% roll-out friction per level",                      branch = SkillBranch.Speed,   parentId = "spd_mega_launch", minPrestige = 1, maxLevel = 5, baseCost = 420,   growth = 1.55f, statKey = "rollFrictionRed", perLevel = 0.07f, hexCoord = new Vector2Int(3, 1) },
            new SkillNodeDefinition { id = "spd_mega_roll",    displayName = "Mega Roll",          description = "-8% extra roll friction (+1 Nitro charge at Lv.3)",    branch = SkillBranch.Speed,   parentId = "spd_roll",        minPrestige = 2, maxLevel = 3, baseCost = 1800,  growth = 1.85f, statKey = "megaRollRed",     perLevel = 0.08f, hexCoord = new Vector2Int(4, 2) },
            new SkillNodeDefinition { id = "spd_ultra_launch", displayName = "Ultra Launch",       description = "+0.6s free super launch thrust per level",             branch = SkillBranch.Speed,   parentId = "spd_mega_launch", minPrestige = 3, maxLevel = 3, baseCost = 5200,  growth = 2.00f, statKey = "launchBoostSec",  perLevel = 0.60f, hexCoord = new Vector2Int(2, 2) },
            new SkillNodeDefinition { id = "spd_mega_ramps",   displayName = "Mega Ramps",         description = "+20% Ramp & Launch Station boost power per level",     branch = SkillBranch.Speed,   parentId = "spd_mega_roll",   minPrestige = 5, maxLevel = 3, baseCost = 32000, growth = 2.20f, statKey = "rampBoostMult",   perLevel = 0.20f, hexCoord = new Vector2Int(5, 2) },

            // Branch 3: Air & Bounce (7)
            new SkillNodeDefinition { id = "air_wings",        displayName = "Longer Jumps",       description = "Unlocks Wings & -5% air gravity per level",            branch = SkillBranch.Air,     parentId = "spd_top",         minPrestige = 0, maxLevel = 5, baseCost = 120,   growth = 1.50f, statKey = "wingsGravityRed", perLevel = 0.05f, hexCoord = new Vector2Int(1, -1) },
            new SkillNodeDefinition { id = "air_tires",        displayName = "Bouncy Tires",       description = "Unlocks Big Tires: +8% bounce, -6% landing loss",      branch = SkillBranch.Air,     parentId = "air_wings",       minPrestige = 0, maxLevel = 3, baseCost = 110,   growth = 1.60f, statKey = "bounceAdd",       perLevel = 0.08f, hexCoord = new Vector2Int(2, -1) },
            new SkillNodeDefinition { id = "air_super_glide",  displayName = "Super Jumps",        description = "+8% air speed retention & -4% air gravity per level",  branch = SkillBranch.Air,     parentId = "air_wings",       minPrestige = 1, maxLevel = 5, baseCost = 400,   growth = 1.55f, statKey = "glideGravityRed", perLevel = 0.04f, hexCoord = new Vector2Int(1, -2) },
            new SkillNodeDefinition { id = "air_trampoline",   displayName = "Trampolines",        description = "-10% bounce speed loss & higher bounce per level",     branch = SkillBranch.Air,     parentId = "air_tires",       minPrestige = 2, maxLevel = 4, baseCost = 1500,  growth = 1.75f, statKey = "bounceKeepSpeed", perLevel = 0.10f, hexCoord = new Vector2Int(3, -1) },
            new SkillNodeDefinition { id = "air_mega_glide",   displayName = "Mega Jumps",         description = "+15% ramp air launch & glide lift per level",          branch = SkillBranch.Air,     parentId = "air_super_glide", minPrestige = 3, maxLevel = 3, baseCost = 4800,  growth = 2.00f, statKey = "rampAirBonus",    perLevel = 0.15f, hexCoord = new Vector2Int(1, -3) },
            new SkillNodeDefinition { id = "air_space_grav",   displayName = "Space Gravity",      description = "-10% air gravity per level (min 0.30x cap)",           branch = SkillBranch.Air,     parentId = "air_mega_glide",  minPrestige = 4, maxLevel = 3, baseCost = 14000, growth = 2.10f, statKey = "spaceGravityRed", perLevel = 0.10f, hexCoord = new Vector2Int(2, -4) },
            new SkillNodeDefinition { id = "air_super_space",  displayName = "Super Space Grav",   description = "-10% gravity & -35% airborne fuel drain per level",    branch = SkillBranch.Air,     parentId = "air_space_grav",  minPrestige = 5, maxLevel = 2, baseCost = 38000, growth = 2.40f, statKey = "airFuelSave",     perLevel = 0.35f, hexCoord = new Vector2Int(3, -5) },

            // Branch 4: Smash (4)
            new SkillNodeDefinition { id = "sm_power",         displayName = "Smash Power",        description = "-8% obstacle slowdown per level",                      branch = SkillBranch.Smash,   parentId = "eco_coins",       minPrestige = 0, maxLevel = 5, baseCost = 90,    growth = 1.50f, statKey = "obstacleLossRed", perLevel = 0.08f, hexCoord = new Vector2Int(-1, -1) },
            new SkillNodeDefinition { id = "sm_coin_break",    displayName = "Smash for Coins",    description = "+6 coins per smashed cone/crate per level",            branch = SkillBranch.Smash,   parentId = "sm_power",        minPrestige = 1, maxLevel = 5, baseCost = 480,   growth = 1.55f, statKey = "breakCoinReward", perLevel = 6.00f, hexCoord = new Vector2Int(-1, -2) },
            new SkillNodeDefinition { id = "sm_super_smash",   displayName = "Super Smash",        description = "Crates keep combo; -12% heavy wall slowdown per lvl",  branch = SkillBranch.Smash,   parentId = "sm_power",        minPrestige = 2, maxLevel = 4, baseCost = 1700,  growth = 1.80f, statKey = "heavyLossRed",    perLevel = 0.12f, hexCoord = new Vector2Int(-2, -1) },
            new SkillNodeDefinition { id = "sm_juggernaut",    displayName = "Unstoppable",        description = "Nitro crushes all obstacles (0 loss) & +25 coins/lvl", branch = SkillBranch.Smash,   parentId = "sm_super_smash",  minPrestige = 4, maxLevel = 3, baseCost = 15000, growth = 2.10f, statKey = "nitroCrushCoins", perLevel = 25.0f, hexCoord = new Vector2Int(-3, -1) }
        };

        [Header("6 Permanent Prestige Core Perks (PP — Never Reset — GDD §5)")]
        [SerializeField] private PermanentPerkDefinition[] permanentPerks =
        {
            new PermanentPerkDefinition { id = "pp_start_coins", displayName = "Quick Start",     description = "+(300 x Prestige x Lv) starting coins after Rebirth", maxLevel = 5, costsPP = new[] { 2, 3, 5, 8, 12 },  perLevel = 300f },
            new PermanentPerkDefinition { id = "pp_perm_speed",  displayName = "Eternal Engine",  description = "+5% permanent base speed for all cars per level",     maxLevel = 5, costsPP = new[] { 3, 5, 8, 12, 18 }, perLevel = 0.05f },
            new PermanentPerkDefinition { id = "pp_perm_fuel",   displayName = "Eternal Reserve", description = "+0.6s permanent base fuel for all cars per level",    maxLevel = 5, costsPP = new[] { 3, 5, 8, 12, 18 }, perLevel = 0.60f },
            new PermanentPerkDefinition { id = "pp_keep_equip",  displayName = "Workshop Memory", description = "Keep Wings, Big Tires & Nitro at Lv.1 after Rebirth", maxLevel = 1, costsPP = new[] { 6 },               perLevel = 1.0f },
            new PermanentPerkDefinition { id = "pp_extra_pp",    displayName = "Prestige Master", description = "+20% Prestige Points earned on Rebirth per level",    maxLevel = 5, costsPP = new[] { 4, 7, 11, 16, 24 }, perLevel = 0.20f },
            new PermanentPerkDefinition { id = "pp_discount",    displayName = "Master Discount", description = "-6% cost on all Skill Tree nodes (max -30%)",         maxLevel = 5, costsPP = new[] { 4, 7, 11, 16, 24 }, perLevel = 0.06f }
        };

        public int NodeCount => nodes != null ? nodes.Length : 0;
        public int PermanentPerkCount => permanentPerks != null ? permanentPerks.Length : 0;

        public SkillNodeDefinition GetNodeAt(int index) => nodes[index];
        public PermanentPerkDefinition GetPerkAt(int index) => permanentPerks[index];

        public SkillNodeDefinition FindNode(string id)
        {
            if (nodes == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] != null && nodes[i].id == id) return nodes[i];
            }
            return null;
        }

        public PermanentPerkDefinition FindPerk(string id)
        {
            if (permanentPerks == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < permanentPerks.Length; i++)
            {
                if (permanentPerks[i] != null && permanentPerks[i].id == id) return permanentPerks[i];
            }
            return null;
        }
    }
}
