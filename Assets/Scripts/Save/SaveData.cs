using System;
using System.Collections.Generic;
using LaunchYourCar.Core;

namespace LaunchYourCar.Save
{
    [Serializable]
    public struct UpgradeLevelEntry
    {
        public string id;
        public int level;
    }

    [Serializable]
    public struct CarTuneEntry
    {
        public string carId;
        public int tuneLevel;
    }

    [Serializable]
    public class MissionProgressEntry
    {
        public string missionId;
        public MissionType type;
        public string description;
        public int target;
        public int progress;
        public int rewardCoins;
        public bool claimed;

        public bool IsCompleted => progress >= target;
    }

    [Serializable]
    public class SaveData
    {
        public int version = 5;
        public int coins;
        public int bestDistanceMeters;
        public int cycleBestDistanceMeters;
        public int allTimeBestDistanceMeters;
        public int prestigeLevel;
        public int prestigePoints;
        public int totalRunsCompleted;
        public bool tutorialDone;
        public bool soundEnabled = true;
        public bool hapticsEnabled = true;
        public float screenShakeStrength = 1.0f;
        public bool reduceFlashing;
        public bool reduceMotion;
        public bool colorblindMode;
        public int targetFrameRate = 60;
        // Empty until the player picks a language in settings; the device language is used meanwhile.
        public string languageCode = "";

        public string selectedCarId = "starter_truck";
        public List<string> ownedCarIds = new List<string> { "starter_truck" };
        public List<string> unlockedCarIds = new List<string> { "starter_truck" };
        public List<CarTuneEntry> carTuneLevels = new List<CarTuneEntry>();
        public List<string> drivenCarIds = new List<string>();

        public List<UpgradeLevelEntry> upgradeLevels = new List<UpgradeLevelEntry>();
        public List<UpgradeLevelEntry> skillNodeLevels = new List<UpgradeLevelEntry>();
        public List<UpgradeLevelEntry> permanentPerkLevels = new List<UpgradeLevelEntry>();
        public List<string> zonesUnlocked = new List<string> { "meadow" };
        public List<int> milestonesClaimed = new List<int>();

        public List<MissionProgressEntry> activeMissions = new List<MissionProgressEntry>();
        public int completedMissionCount;

        public void EnsureInitialized()
        {
            if (version < 3)
            {
                // Seamless v1/v2 -> v3 migration preserving best distance & owned cars.
                if (allTimeBestDistanceMeters < bestDistanceMeters) allTimeBestDistanceMeters = bestDistanceMeters;
                if (cycleBestDistanceMeters == 0 && bestDistanceMeters > 0) cycleBestDistanceMeters = bestDistanceMeters;
                version = 3;
            }
            if (version < 4)
            {
                // Seamless v3 -> v4 migration: ensure existing saves default to 100% shake strength (not 0).
                screenShakeStrength = 1.0f;
                reduceFlashing = false;
                version = 4;
            }
            if (version < 5)
            {
                // Seamless v4 -> v5 migration: default mobile target FPS to 60 and accessibility toggles to off.
                if (targetFrameRate <= 0) targetFrameRate = 60;
                version = 5;
            }
            if (targetFrameRate != 30 && targetFrameRate != 60 && targetFrameRate != 120)
            {
                targetFrameRate = 60;
            }
            screenShakeStrength = Math.Max(0f, Math.Min(1f, screenShakeStrength));
            if (string.IsNullOrEmpty(selectedCarId)) selectedCarId = "starter_truck";

            ownedCarIds ??= new List<string>();
            if (!ownedCarIds.Contains("starter_truck")) ownedCarIds.Add("starter_truck");

            unlockedCarIds ??= new List<string>();
            if (!unlockedCarIds.Contains("starter_truck")) unlockedCarIds.Add("starter_truck");

            carTuneLevels ??= new List<CarTuneEntry>();
            drivenCarIds ??= new List<string>();
            upgradeLevels ??= new List<UpgradeLevelEntry>();
            skillNodeLevels ??= new List<UpgradeLevelEntry>();
            permanentPerkLevels ??= new List<UpgradeLevelEntry>();
            zonesUnlocked ??= new List<string> { "meadow" };
            milestonesClaimed ??= new List<int>();
            activeMissions ??= new List<MissionProgressEntry>();

            if (GetSkillNodeLevel("root_launch") < 1)
            {
                SetSkillNodeLevel("root_launch", 1);
            }
        }

        public int GetSkillNodeLevel(string nodeId)
        {
            skillNodeLevels ??= new List<UpgradeLevelEntry>();
            for (int i = 0; i < skillNodeLevels.Count; i++)
            {
                if (skillNodeLevels[i].id == nodeId) return skillNodeLevels[i].level;
            }
            return 0;
        }

        public void SetSkillNodeLevel(string nodeId, int level)
        {
            skillNodeLevels ??= new List<UpgradeLevelEntry>();
            for (int i = 0; i < skillNodeLevels.Count; i++)
            {
                if (skillNodeLevels[i].id == nodeId)
                {
                    skillNodeLevels[i] = new UpgradeLevelEntry { id = nodeId, level = level };
                    return;
                }
            }
            skillNodeLevels.Add(new UpgradeLevelEntry { id = nodeId, level = level });
        }

        public int GetPermanentPerkLevel(string perkId)
        {
            permanentPerkLevels ??= new List<UpgradeLevelEntry>();
            for (int i = 0; i < permanentPerkLevels.Count; i++)
            {
                if (permanentPerkLevels[i].id == perkId) return permanentPerkLevels[i].level;
            }
            return 0;
        }

        public void SetPermanentPerkLevel(string perkId, int level)
        {
            permanentPerkLevels ??= new List<UpgradeLevelEntry>();
            for (int i = 0; i < permanentPerkLevels.Count; i++)
            {
                if (permanentPerkLevels[i].id == perkId)
                {
                    permanentPerkLevels[i] = new UpgradeLevelEntry { id = perkId, level = level };
                    return;
                }
            }
            permanentPerkLevels.Add(new UpgradeLevelEntry { id = perkId, level = level });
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
            EnsureInitialized();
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

        public bool IsCarOwned(string carId)
        {
            EnsureInitialized();
            return !string.IsNullOrEmpty(carId) && ownedCarIds.Contains(carId);
        }

        public bool TryOwnCar(string carId)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(carId) || ownedCarIds.Contains(carId)) return false;
            ownedCarIds.Add(carId);
            if (!unlockedCarIds.Contains(carId)) unlockedCarIds.Add(carId);
            return true;
        }

        public bool IsCarUnlockedNotified(string carId)
        {
            EnsureInitialized();
            return !string.IsNullOrEmpty(carId) && unlockedCarIds.Contains(carId);
        }

        public bool TryMarkCarUnlocked(string carId)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(carId) || unlockedCarIds.Contains(carId)) return false;
            unlockedCarIds.Add(carId);
            return true;
        }

        public int GetCarTuneLevel(string carId)
        {
            EnsureInitialized();
            for (int i = 0; i < carTuneLevels.Count; i++)
            {
                if (carTuneLevels[i].carId == carId) return Math.Max(1, carTuneLevels[i].tuneLevel);
            }
            return 1;
        }

        public void SetCarTuneLevel(string carId, int tuneLevel)
        {
            EnsureInitialized();
            int clamped = Math.Max(1, tuneLevel);
            for (int i = 0; i < carTuneLevels.Count; i++)
            {
                if (carTuneLevels[i].carId == carId)
                {
                    carTuneLevels[i] = new CarTuneEntry { carId = carId, tuneLevel = clamped };
                    return;
                }
            }
            carTuneLevels.Add(new CarTuneEntry { carId = carId, tuneLevel = clamped });
        }

        public bool TryRecordDrivenCar(string carId)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(carId) || drivenCarIds.Contains(carId)) return false;
            drivenCarIds.Add(carId);
            return true;
        }

        public bool IsZoneUnlocked(string zoneId)
        {
            EnsureInitialized();
            for (int i = 0; i < zonesUnlocked.Count; i++)
            {
                if (zonesUnlocked[i] == zoneId) return true;
            }
            return false;
        }

        public bool TryUnlockZone(string zoneId)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(zoneId) || IsZoneUnlocked(zoneId)) return false;
            zonesUnlocked.Add(zoneId);
            return true;
        }

        public bool IsMilestoneClaimed(int distanceMeters)
        {
            EnsureInitialized();
            for (int i = 0; i < milestonesClaimed.Count; i++)
            {
                if (milestonesClaimed[i] == distanceMeters) return true;
            }
            return false;
        }

        public bool TryClaimMilestone(int distanceMeters)
        {
            EnsureInitialized();
            if (IsMilestoneClaimed(distanceMeters)) return false;
            milestonesClaimed.Add(distanceMeters);
            return true;
        }
    }
}
