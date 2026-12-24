using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LaunchYourCar.Core;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;
using LaunchYourCar.Save;
using LaunchYourCar.Data;

namespace LaunchYourCar.UI
{
    public class GarageMissionsView : MonoBehaviour
    {
        [Serializable]
        public struct MissionSlotWidgets
        {
            public GameObject root;
            public TMP_Text descText;
            public Image progressFill;
            public TMP_Text progressText;
            public TMP_Text rewardText;
            public Button claimButton;
        }

        [Header("Dependencies")]
        [SerializeField] private MissionManager missionManager;

        [Header("Events")]
        [SerializeField] private EconomyEventsSO economyEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        [Header("3 Active Mission Slots")]
        [SerializeField] private MissionSlotWidgets[] slots;

        private void OnEnable()
        {
            Localization.LanguageChanged += RefreshSlots;
            if (slots != null)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    int idx = i;
                    if (slots[i].claimButton != null)
                    {
                        slots[i].claimButton.onClick.AddListener(() => HandleClaimClicked(idx));
                    }
                }
            }

            if (economyEvents != null)
            {
                economyEvents.MissionsChanged += RefreshSlots;
            }

            RefreshSlots();
        }

        private void OnDisable()
        {
            Localization.LanguageChanged -= RefreshSlots;
            if (slots != null)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i].claimButton != null)
                    {
                        slots[i].claimButton.onClick.RemoveAllListeners();
                    }
                }
            }

            if (economyEvents != null)
            {
                economyEvents.MissionsChanged -= RefreshSlots;
            }
        }

        public void RefreshSlots()
        {
            if (missionManager == null || slots == null) return;
            IReadOnlyList<MissionProgressEntry> list = missionManager.ActiveMissions;
            if (list == null) return;

            for (int i = 0; i < slots.Length; i++)
            {
                MissionSlotWidgets slot = slots[i];
                if (i >= list.Count || list[i] == null)
                {
                    if (slot.root != null) slot.root.SetActive(false);
                    continue;
                }

                MissionProgressEntry m = list[i];
                if (slot.root != null) slot.root.SetActive(true);
                if (slot.descText != null) slot.descText.text = FormatDescription(m);
                if (slot.progressFill != null) slot.progressFill.fillAmount = m.target > 0 ? Mathf.Clamp01((float)m.progress / m.target) : 0f;
                if (slot.progressText != null) slot.progressText.SetText("{0}/{1}", m.progress, m.target);
                if (slot.rewardText != null) slot.rewardText.SetText("+{0}", m.rewardCoins);

                if (slot.claimButton != null)
                {
                    bool ready = m.IsCompleted && !m.claimed;
                    slot.claimButton.gameObject.SetActive(ready);
                    slot.claimButton.interactable = ready;

                    // The claim button covers the reward badge, so it carries the amount itself.
                    TMP_Text claimText = slot.claimButton.GetComponentInChildren<TMP_Text>(true);
                    if (claimText != null) claimText.SetText(Localization.Get("CLAIM!\n+{0}"), m.rewardCoins);
                }
            }
        }

        // Descriptions are saved already formatted in English plural: they are translated on display,
        // and in English a target of 1 is corrected to the singular.
        private static string FormatDescription(MissionProgressEntry m)
        {
            string description = Localization.FormatBaked(m.description, m.target);
            if (m.target != 1 || string.IsNullOrEmpty(description) || Localization.Language != GameLanguage.English) return description;

            return m.type switch
            {
                MissionType.UseRampsSingleRun => description.Replace("ramps", "ramp"),
                MissionType.CollectCoinsTotal => description.Replace("coins", "coin"),
                MissionType.PerfectLaunchCount => description.Replace("launches", "launch"),
                MissionType.NearMissSingleRun => description.Replace("Misses", "Miss"),
                MissionType.CollectFuelTotal => description.Replace("cans", "can"),
                MissionType.DriveUniqueCars => description.Replace("cars", "car"),
                _ => description
            };
        }

        private void HandleClaimClicked(int slotIndex)
        {
            uiRequests?.RaiseMissionClaim(slotIndex);
        }
    }
}
