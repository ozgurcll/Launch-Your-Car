using System;
using System.Collections.Generic;

namespace LaunchYourCar.Save
{
    [Serializable]
    public struct UpgradeLevelEntry
    {
        public string id;
        public int level;
    }

    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int coins;
        public int bestDistanceMeters;
        public int totalRunsCompleted;
        public bool tutorialDone;
        public bool soundEnabled = true;
        public bool hapticsEnabled = true;

        public List<UpgradeLevelEntry> upgradeLevels = new List<UpgradeLevelEntry>();
        public List<string> zonesUnlocked = new List<string> { "meadow" };
        public List<int> milestonesClaimed = new List<int>();

        public void EnsureInitialized()
        {
            upgradeLevels ??= new List<UpgradeLevelEntry>();
            zonesUnlocked ??= new List<string> { "meadow" };
            milestonesClaimed ??= new List<int>();
        }

        public int GetUpgradeLevel(string id)
        {
            EnsureInitialized();
            for (int i = 0; i < upgradeLevels.Count; i++)
            {
                if (upgradeLevels[i].id == id) return upgradeLevels[i].level;
            }
            return 0;
        }

        public void SetUpgradeLevel(string id, int level)
        {
            for (int i = 0; i < upgradeLevels.Count; i++)
            {
                if (upgradeLevels[i].id == id)
                {
                    upgradeLevels[i] = new UpgradeLevelEntry { id = id, level = level };
                    return;
                }
            }
            upgradeLevels.Add(new UpgradeLevelEntry { id = id, level = level });
        }

        public bool IsZoneUnlocked(string zoneId)
        {
            for (int i = 0; i < zonesUnlocked.Count; i++)
            {
                if (zonesUnlocked[i] == zoneId) return true;
            }
            return false;
        }

        public bool TryUnlockZone(string zoneId)
        {
            if (string.IsNullOrEmpty(zoneId) || IsZoneUnlocked(zoneId)) return false;
            zonesUnlocked.Add(zoneId);
            return true;
        }

        public bool IsMilestoneClaimed(int distanceMeters)
        {
            for (int i = 0; i < milestonesClaimed.Count; i++)
            {
                if (milestonesClaimed[i] == distanceMeters) return true;
            }
            return false;
        }

        public bool TryClaimMilestone(int distanceMeters)
        {
            if (IsMilestoneClaimed(distanceMeters)) return false;
            milestonesClaimed.Add(distanceMeters);
            return true;
        }
    }
}
