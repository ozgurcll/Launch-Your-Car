using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using LaunchYourCar.Audio;

namespace LaunchYourCar.Editor
{
    public static class AudioCatalogSyncUtility
    {
        public const string CatalogAssetPath = "Assets/ScriptableObjects/Configs/AudioEventCatalog.asset";

        [MenuItem("Tools/Launch Your Car/Sync Audio Clips From Assets/Audio")]
        public static AudioEventCatalogSO SyncAudioCatalog()
        {
            if (!AssetDatabase.IsValidFolder("Assets/ScriptableObjects"))
            {
                AssetDatabase.CreateFolder("Assets", "ScriptableObjects");
            }
            if (!AssetDatabase.IsValidFolder("Assets/ScriptableObjects/Configs"))
            {
                AssetDatabase.CreateFolder("Assets/ScriptableObjects", "Configs");
            }

            AudioEventCatalogSO catalog = AssetDatabase.LoadAssetAtPath<AudioEventCatalogSO>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<AudioEventCatalogSO>();
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
            }

            List<AudioEventEntry> defaults = BuildDefaultEntries();

            // Find all AudioClips under Assets/Audio and map them by filename prefix.
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" });
            var allClips = new List<AudioClip>(guids.Length);
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null) allClips.Add(clip);
            }

            int matchedEvents = 0;
            int totalMatchedClips = 0;
            for (int i = 0; i < defaults.Count; i++)
            {
                AudioEventEntry entry = defaults[i];
                var found = new List<AudioClip>();
                for (int c = 0; c < allClips.Count; c++)
                {
                    if (allClips[c].name.StartsWith(entry.clipNamePrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        found.Add(allClips[c]);
                    }
                }

                if (found.Count > 0)
                {
                    found.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
                    entry.clips = found.ToArray();
                    matchedEvents++;
                    totalMatchedClips += found.Count;
                }
            }

            SerializedObject so = new SerializedObject(catalog);
            SerializedProperty list = so.FindProperty("entries");
            list.arraySize = defaults.Count;

            for (int i = 0; i < defaults.Count; i++)
            {
                AudioEventEntry e = defaults[i];
                SerializedProperty el = list.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("eventId").stringValue = e.eventId;
                el.FindPropertyRelative("clipNamePrefix").stringValue = e.clipNamePrefix;
                el.FindPropertyRelative("mixerGroupName").stringValue = e.mixerGroupName;
                el.FindPropertyRelative("loop").boolValue = e.loop;
                el.FindPropertyRelative("priority").intValue = e.priority;
                el.FindPropertyRelative("maxVoices").intValue = e.maxVoices;
                el.FindPropertyRelative("cooldownMs").intValue = e.cooldownMs;
                el.FindPropertyRelative("baseVolumeDb").floatValue = e.baseVolumeDb;
                el.FindPropertyRelative("volumeJitterDb").floatValue = e.volumeJitterDb;
                el.FindPropertyRelative("pitchMin").floatValue = e.pitchMin;
                el.FindPropertyRelative("pitchMax").floatValue = e.pitchMax;
                el.FindPropertyRelative("pitchJitter").floatValue = e.pitchJitter;
                el.FindPropertyRelative("ladderResetSeconds").floatValue = e.ladderResetSeconds;

                SerializedProperty clipsProp = el.FindPropertyRelative("clips");
                clipsProp.arraySize = e.clips != null ? e.clips.Length : 0;
                for (int c = 0; c < clipsProp.arraySize; c++)
                {
                    clipsProp.GetArrayElementAtIndex(c).objectReferenceValue = e.clips[c];
                }

                SerializedProperty ladderProp = el.FindPropertyRelative("pitchLadderSemitones");
                ladderProp.arraySize = e.pitchLadderSemitones != null ? e.pitchLadderSemitones.Length : 0;
                for (int l = 0; l < ladderProp.arraySize; l++)
                {
                    ladderProp.GetArrayElementAtIndex(l).intValue = e.pitchLadderSemitones[l];
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();

            Debug.Log($"[AudioCatalogSyncUtility] Synced {defaults.Count} audio events ({matchedEvents} events populated with {totalMatchedClips} clips from Assets/Audio).");
            return catalog;
        }

        private static List<AudioEventEntry> BuildDefaultEntries()
        {
            int[] coinLadder = { 0, 2, 4, 7, 9, 12, 14, 16 };

            return new List<AudioEventEntry>
            {
                // UI
                Make("ui.click.primary", "UI_Click_Primary", "UI", false, 40, 2, 50, 0f, 1f, 0.97f, 1.03f, 0.02f),
                Make("ui.click.launch", "UI_Click_Launch", "UI", false, 40, 1, 300, 1f, 1f, 0.98f, 1.02f, 0.01f),
                Make("ui.click.soft", "UI_Click_Soft", "UI", false, 40, 2, 50, -3f, 1f, 0.95f, 1.05f, 0.02f),
                Make("ui.toggle.on", "UI_Toggle_On", "UI", false, 40, 1, 80, -2f, 0f, 0.98f, 1.02f, 0.01f),
                Make("ui.toggle.off", "UI_Toggle_Off", "UI", false, 40, 1, 80, -2f, 0f, 0.98f, 1.02f, 0.01f),
                Make("ui.pause.open", "UI_Pause_Open", "UI", false, 40, 1, 0, -3f, 0f, 1f, 1f, 0f),
                Make("ui.pause.close", "UI_Pause_Close", "UI", false, 40, 1, 0, -3f, 0f, 1f, 1f, 0f),
                Make("ui.panel.in", "UI_Panel_SlideIn", "UI", false, 40, 1, 0, -2f, 0f, 1f, 1f, 0f),
                Make("ui.buy.success", "UI_Buy_Success", "UI", false, 40, 1, 100, 0f, 0.5f, 0.98f, 1.02f, 0.01f),
                Make("ui.buy.denied", "UI_Buy_Denied", "UI", false, 40, 1, 200, -3f, 0.5f, 0.97f, 1.03f, 0.01f),
                Make("ui.toast", "UI_Toast_Pop", "UI", false, 40, 2, 150, -4f, 0.5f, 0.98f, 1.04f, 0.01f),
                Make("ui.zone.banner", "UI_Zone_Banner", "UI", false, 40, 1, 200, -5f, 0f, 1f, 1f, 0f),

                // Vehicle & Charge
                Make("veh.engine.idle", "VEH_Engine_Idle_Loop", "SFX_Vehicle", true, 30, 1, 0, -14f, 0f, 1f, 1f, 0f),
                Make("veh.charge.rev", "VEH_Charge_Rev_Low_Loop", "SFX_Vehicle", true, 30, 1, 0, -8f, 0f, 0.8f, 1.5f, 0f),
                Make("veh.charge.riser", "SFX_Charge_Riser", "SFX_Vehicle", false, 30, 1, 0, -14f, 0f, 1f, 1f, 0f),
                Make("veh.charge.green", "VEH_Charge_Green_Loop", "SFX_Vehicle", true, 30, 1, 0, -12f, 0f, 1f, 1f, 0f),
                Make("veh.charge.limiter", "VEH_Charge_Limiter_Loop", "SFX_Vehicle", true, 30, 1, 0, -9f, 0f, 0.98f, 1.02f, 0f),
                Make("veh.charge.release", "VEH_Charge_Release", "SFX_Vehicle", false, 30, 1, 300, -10f, 0.5f, 0.95f, 1.05f, 0.02f),
                Make("veh.launch", "VEH_Launch_Burst", "SFX_Vehicle", false, 20, 1, 0, 0f, 0.5f, 0.97f, 1.03f, 0.01f),
                Make("veh.engine.drive", "VEH_Engine_Drive_Low_Loop", "SFX_Vehicle", true, 30, 1, 0, -10f, 0f, 0.9f, 1.6f, 0f),
                Make("veh.nitro.start", "VEH_Nitro_Start", "SFX_Vehicle", false, 25, 1, 100, -2f, 0.5f, 0.97f, 1.03f, 0.01f),
                Make("veh.nitro.loop", "VEH_Nitro_Loop", "SFX_Vehicle", true, 25, 1, 0, -9f, 0f, 1f, 1f, 0f),
                Make("veh.nitro.end", "VEH_Nitro_End", "SFX_Vehicle", false, 25, 1, 0, -6f, 0f, 1f, 1f, 0f),
                Make("veh.ramp.small", "VEH_Ramp_Small", "SFX_Vehicle", false, 30, 1, 150, -3f, 0.5f, 0.97f, 1.03f, 0.02f),
                Make("veh.ramp.big", "VEH_Ramp_Big", "SFX_Vehicle", false, 25, 1, 150, -1f, 0f, 1f, 1f, 0f),
                Make("veh.land.grass.soft", "VEH_Land_Grass_Soft", "SFX_Vehicle", false, 30, 2, 150, -4f, 1f, 0.95f, 1.05f, 0.03f),
                Make("veh.land.grass.hard", "VEH_Land_Grass_Hard", "SFX_Vehicle", false, 25, 2, 150, -1f, 1f, 0.95f, 1.05f, 0.03f),
                Make("veh.land.sand.soft", "VEH_Land_Sand_Soft", "SFX_Vehicle", false, 30, 2, 150, -4f, 1f, 0.95f, 1.05f, 0.03f),
                Make("veh.land.sand.hard", "VEH_Land_Sand_Hard", "SFX_Vehicle", false, 25, 2, 150, -1f, 1f, 0.95f, 1.05f, 0.03f),
                Make("veh.land.snow.soft", "VEH_Land_Snow_Soft", "SFX_Vehicle", false, 30, 2, 150, -4f, 1f, 0.95f, 1.05f, 0.03f),
                Make("veh.land.snow.hard", "VEH_Land_Snow_Hard", "SFX_Vehicle", false, 25, 2, 150, -1f, 1f, 0.95f, 1.05f, 0.03f),
                Make("veh.engine.stall", "VEH_Engine_Stall", "SFX_Vehicle", false, 25, 1, 0, -3f, 0f, 1f, 1f, 0f),
                Make("veh.rollout.stop", "VEH_Rollout_Stop", "SFX_Vehicle", false, 30, 1, 0, -8f, 0f, 1f, 1f, 0f),
                Make("sfx.fuel.low", "SFX_Fuel_Low_Beep", "SFX_Vehicle", false, 35, 1, 400, -8f, 0f, 1f, 1f, 0f),

                // World
                Make("sfx.coin", "SFX_Coin_Pickup", "SFX_World", false, 60, 4, 40, -6f, 1f, 1f, 1f, 0.01f, coinLadder, 0.8f),
                Make("sfx.coin.sparkle", "SFX_Coin_Sparkle", "SFX_World", false, 55, 1, 400, -12f, 0f, 1f, 1f, 0.01f),
                Make("sfx.fuelcan", "SFX_FuelCan_Pickup", "SFX_World", false, 50, 2, 100, -3f, 0.5f, 0.98f, 1.02f, 0.01f),
                Make("sfx.cone.hit", "SFX_Cone_Hit", "SFX_World", false, 60, 3, 80, -5f, 1f, 0.92f, 1.08f, 0.04f),
                Make("sfx.crate.break", "SFX_Crate_Break", "SFX_World", false, 55, 2, 80, -3f, 1f, 0.94f, 1.06f, 0.03f),
                Make("sfx.wall.hit", "SFX_Wall_Hit", "SFX_World", false, 45, 1, 150, -1f, 1f, 0.95f, 1.05f, 0.02f),
                Make("sfx.boostpad", "SFX_BoostPad_Whoosh", "SFX_World", false, 50, 1, 300, -4f, 0.5f, 0.97f, 1.03f, 0.02f),
                Make("sfx.lstation.go", "SFX_LaunchStation_Go", "SFX_World", false, 40, 1, 300, 0f, 0f, 1f, 1f, 0f),

                // Stingers
                Make("stg.launch.weak", "STG_Launch_Weak", "Stinger", false, 10, 1, 0, -4f, 0f, 1f, 1f, 0f),
                Make("stg.launch.good", "STG_Launch_Good", "Stinger", false, 10, 1, 0, -2f, 0f, 1f, 1f, 0f),
                Make("stg.launch.great", "STG_Launch_Great", "Stinger", false, 10, 1, 0, -1f, 0f, 1f, 1f, 0f),
                Make("stg.launch.perfect", "STG_Launch_Perfect", "Stinger", false, 0, 1, 0, 0f, 0f, 1f, 1f, 0f),
                Make("stg.milestone.minor", "STG_Milestone_Minor", "Stinger", false, 10, 1, 200, -2f, 0f, 1f, 1f, 0f),
                Make("stg.milestone.major", "STG_Milestone_Major", "Stinger", false, 5, 1, 200, 0f, 0f, 1f, 1f, 0f),
                Make("stg.zone.desert", "STG_Zone_Desert", "Stinger", false, 5, 1, 0, -1f, 0f, 1f, 1f, 0f),
                Make("stg.zone.snow", "STG_Zone_Snow", "Stinger", false, 5, 1, 0, -1f, 0f, 1f, 1f, 0f),
                Make("stg.result.show", "STG_Result_Show", "Stinger", false, 10, 1, 0, -2f, 0f, 1f, 1f, 0f),
                Make("stg.newbest", "STG_NewBest", "Stinger", false, 0, 1, 0, 0f, 0f, 1f, 1f, 0f),

                // Music & Ambience
                Make("mus.garage", "MUS_Garage_Loop", "MusicDuck", true, 100, 1, 0, -8f, 0f, 1f, 1f, 0f),
                Make("mus.result", "MUS_Result_Loop", "MusicDuck", true, 100, 1, 0, -8f, 0f, 1f, 1f, 0f),
                Make("mus.zone.meadow", "MUS_Meadow_L1_Base", "MusicDuck", true, 100, 1, 0, -8f, 0f, 1f, 1f, 0f),
                Make("mus.zone.desert", "MUS_Desert_L1", "MusicDuck", true, 100, 1, 0, -8f, 0f, 1f, 1f, 0f),
                Make("mus.zone.snow", "MUS_Snow_L1", "MusicDuck", true, 100, 1, 0, -8f, 0f, 1f, 1f, 0f),
                // Vertical layers: AudioManager plays "<zone event>.l2" / ".l3" in sync with the base stem.
                Make("mus.zone.meadow.l2", "MUS_Meadow_L2", "MusicDuck", true, 100, 1, 0, -8f, 0f, 1f, 1f, 0f),
                Make("mus.zone.meadow.l3", "MUS_Meadow_L3", "MusicDuck", true, 100, 1, 0, -8f, 0f, 1f, 1f, 0f),
                Make("mus.zone.desert.l2", "MUS_Desert_L2", "MusicDuck", true, 100, 1, 0, -8f, 0f, 1f, 1f, 0f),
                Make("mus.zone.desert.l3", "MUS_Desert_L3", "MusicDuck", true, 100, 1, 0, -8f, 0f, 1f, 1f, 0f),
                Make("mus.zone.snow.l2", "MUS_Snow_L2", "MusicDuck", true, 100, 1, 0, -8f, 0f, 1f, 1f, 0f),
                Make("mus.zone.snow.l3", "MUS_Snow_L3", "MusicDuck", true, 100, 1, 0, -8f, 0f, 1f, 1f, 0f),
                Make("amb.garage", "AMB_Garage_Loop", "Ambience", true, 150, 1, 0, -24f, 0f, 1f, 1f, 0f),
                Make("amb.meadow", "AMB_Meadow_Loop", "Ambience", true, 150, 1, 0, -22f, 0f, 1f, 1f, 0f),
                Make("amb.desert", "AMB_Desert_Loop", "Ambience", true, 150, 1, 0, -22f, 0f, 1f, 1f, 0f),
                Make("amb.snow", "AMB_Snow_Loop", "Ambience", true, 150, 1, 0, -22f, 0f, 1f, 1f, 0f)
            };
        }

        private static AudioEventEntry Make(
            string eventId,
            string prefix,
            string group,
            bool loop,
            int priority,
            int maxVoices,
            int cooldownMs,
            float baseDb,
            float volJitter,
            float pitchMin,
            float pitchMax,
            float pitchJitter,
            int[] ladder = null,
            float ladderReset = 0.8f)
        {
            return new AudioEventEntry
            {
                eventId = eventId,
                clipNamePrefix = prefix,
                mixerGroupName = group,
                loop = loop,
                priority = priority,
                maxVoices = maxVoices,
                cooldownMs = cooldownMs,
                baseVolumeDb = baseDb,
                volumeJitterDb = volJitter,
                pitchMin = pitchMin,
                pitchMax = pitchMax,
                pitchJitter = pitchJitter,
                pitchLadderSemitones = ladder ?? Array.Empty<int>(),
                ladderResetSeconds = ladderReset
            };
        }
    }
}
