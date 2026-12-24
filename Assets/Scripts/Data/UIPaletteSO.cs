using System;
using UnityEngine;

namespace LaunchYourCar.Data
{
    [Serializable]
    public struct UIPaletteTheme
    {
        [Header("Charge Gauge Tiers")]
        public Color chargeWeak;
        public Color chargeSeg1Good;
        public Color chargeSeg2Great;
        public Color chargeSeg3Perfect;

        [Header("Fuel Bar")]
        public Color fuelHigh;
        public Color fuelMid;
        public Color fuelLow;

        [Header("Skill Tree Branches & Feedback")]
        public Color branchEconomy;
        public Color branchSpeed;
        public Color branchAir;
        public Color branchSmash;
        public Color deniedFlashTint;
        public Color hexNodeLocked;
        public Color hexLineLocked;

        [Header("Garage Stars & Car Badges")]
        public Color tuneStarFilled;
        public Color tuneStarEmpty;
        public Color carBadgeEquipped;
        public Color carBadgeAvailable;
        public Color carBadgeLocked;

        public static UIPaletteTheme Standard => new UIPaletteTheme
        {
            chargeWeak = new Color(0.169f, 0.227f, 0.333f, 1f), // dark navy: readable on the white badge
            chargeSeg1Good = new Color(0.224f, 0.827f, 0.325f, 1f),   // #39D353
            chargeSeg2Great = new Color(1.000f, 0.839f, 0.000f, 1f),  // #FFD600
            chargeSeg3Perfect = new Color(1.000f, 0.541f, 0.118f, 1f),// #FF8A1E
            fuelHigh = new Color(0.224f, 0.827f, 0.325f, 1f),
            fuelMid = new Color(1.000f, 0.839f, 0.000f, 1f),
            fuelLow = new Color(0.898f, 0.224f, 0.208f, 1f),
            branchEconomy = new Color(1.00f, 0.84f, 0.15f, 1f),
            branchSpeed = new Color(1.00f, 0.48f, 0.14f, 1f),
            branchAir = new Color(0.24f, 0.84f, 1.00f, 1f),
            branchSmash = new Color(0.95f, 0.28f, 0.34f, 1f),
            deniedFlashTint = new Color(1.00f, 0.30f, 0.30f, 1f),
            hexNodeLocked = new Color(0.863f, 0.902f, 0.949f, 1f),    // #DCE6F2 (v4.0 light cloud-blue)
            hexLineLocked = new Color(0.796f, 0.843f, 0.910f, 0.78f), // #CBD7E8
            tuneStarFilled = new Color(1.00f, 0.84f, 0.00f, 1f),
            tuneStarEmpty = new Color(0.796f, 0.843f, 0.910f, 0.75f),
            carBadgeEquipped = new Color(0.224f, 0.827f, 0.325f, 1f),
            carBadgeAvailable = new Color(0.180f, 0.560f, 0.920f, 1f),
            carBadgeLocked = new Color(0.796f, 0.843f, 0.910f, 1f)    // #CBD7E8
        };

        // Okabe-Ito inspired deuteranopia/protanopia-safe palette (high luminance & hue separation).
        public static UIPaletteTheme Colorblind => new UIPaletteTheme
        {
            chargeWeak = new Color(0.169f, 0.227f, 0.333f, 1f), // dark navy: readable on the white badge
            chargeSeg1Good = new Color(0.337f, 0.706f, 0.914f, 1f),   // Sky Blue #56B4E9
            chargeSeg2Great = new Color(0.941f, 0.894f, 0.259f, 1f),  // Yellow #F0E442
            chargeSeg3Perfect = new Color(0.835f, 0.369f, 0.000f, 1f),// Vermilion #D55E00
            fuelHigh = new Color(0.337f, 0.706f, 0.914f, 1f),
            fuelMid = new Color(0.941f, 0.894f, 0.259f, 1f),
            fuelLow = new Color(0.835f, 0.369f, 0.000f, 1f),
            branchEconomy = new Color(0.941f, 0.894f, 0.259f, 1f),
            branchSpeed = new Color(0.835f, 0.369f, 0.000f, 1f),
            branchAir = new Color(0.337f, 0.706f, 0.914f, 1f),
            branchSmash = new Color(0.800f, 0.475f, 0.655f, 1f),      // Reddish Purple #CC79A7
            deniedFlashTint = new Color(0.835f, 0.369f, 0.000f, 1f),
            hexNodeLocked = new Color(0.863f, 0.902f, 0.949f, 1f),    // #DCE6F2
            hexLineLocked = new Color(0.796f, 0.843f, 0.910f, 0.78f), // #CBD7E8
            tuneStarFilled = new Color(0.941f, 0.894f, 0.259f, 1f),
            tuneStarEmpty = new Color(0.796f, 0.843f, 0.910f, 0.75f),
            carBadgeEquipped = new Color(0.000f, 0.620f, 0.451f, 1f), // Okabe-Ito Bluish-Green #009E73
            carBadgeAvailable = new Color(0.337f, 0.706f, 0.914f, 1f),// Okabe-Ito Sky Blue #56B4E9
            carBadgeLocked = new Color(0.796f, 0.843f, 0.910f, 1f)    // #CBD7E8
        };
    }

    [CreateAssetMenu(fileName = "UIPalette", menuName = "LaunchYourCar/Config/UI Palette")]
    public class UIPaletteSO : ScriptableObject
    {
        [SerializeField] private UIPaletteTheme standardTheme = UIPaletteTheme.Standard;
        [SerializeField] private UIPaletteTheme colorblindTheme = UIPaletteTheme.Colorblind;

        public UIPaletteTheme GetTheme(bool colorblind) => colorblind ? colorblindTheme : standardTheme;

        public Color GetBranchColor(SkillBranch branch, bool colorblind)
        {
            UIPaletteTheme t = GetTheme(colorblind);
            return branch switch
            {
                SkillBranch.Economy => t.branchEconomy,
                SkillBranch.Speed => t.branchSpeed,
                SkillBranch.Air => t.branchAir,
                SkillBranch.Smash => t.branchSmash,
                _ => Color.white
            };
        }
    }
}
