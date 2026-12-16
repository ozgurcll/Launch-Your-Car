using System;
using UnityEngine;

namespace LaunchYourCar.Audio
{
    [Serializable]
    public class AudioEventEntry
    {
        public string eventId;
        [Tooltip("Filename prefix used by Tools > Launch Your Car > Sync Audio Clips From Assets/Audio")]
        public string clipNamePrefix;
        public AudioClip[] clips;

        [Header("Routing & Playback")]
        public string mixerGroupName = "SFX_World";
        public bool loop;
        [Range(0, 256)] public int priority = 60;
        [Min(1)] public int maxVoices = 2;
        [Min(0)] public int cooldownMs = 50;

        [Header("Volume (dB)")]
        [Range(-80f, 6f)] public float baseVolumeDb = -3f;
        [Range(0f, 6f)] public float volumeJitterDb = 0.5f;

        [Header("Pitch")]
        [Range(0.25f, 3f)] public float pitchMin = 1f;
        [Range(0.25f, 3f)] public float pitchMax = 1f;
        [Range(0f, 0.2f)] public float pitchJitter = 0.02f;

        [Header("Pitch Ladder (e.g. Coin Chain — AudioBible §4.1)")]
        public int[] pitchLadderSemitones;
        [Min(0f)] public float ladderResetSeconds = 0.8f;
    }

    [CreateAssetMenu(fileName = "AudioEventCatalog", menuName = "LaunchYourCar/Audio/Audio Event Catalog")]
    public class AudioEventCatalogSO : ScriptableObject
    {
        [SerializeField] private AudioEventEntry[] entries = Array.Empty<AudioEventEntry>();

        public int Count => entries != null ? entries.Length : 0;

        public AudioEventEntry GetAt(int index) => entries[index];

        public AudioEventEntry FindById(string eventId)
        {
            if (entries == null || string.IsNullOrEmpty(eventId)) return null;
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i] != null && entries[i].eventId == eventId)
                {
                    return entries[i];
                }
            }
            return null;
        }
    }
}
