using UnityEngine;
using UnityEngine.Audio;

namespace LaunchYourCar.Audio
{
    /// <summary>
    /// Dedicated music playback, separate from the SFX loop pool so music can never be starved of a voice.
    /// A track is 1–3 sample-aligned stems started on the same DSP tick: layer 0 (Base) is always audible,
    /// layers 1 (Rhythm) and 2 (Lead) fade in and out on demand (AudioBible §5.3).
    /// Tracks are independent: each plays until it is stopped.
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        public const int MaxLayers = 3;

        /// <summary>All layered zone stems are 16 bars long, so one bar is clip length / 16.</summary>
        public const int BarsPerLoop = 16;

        private const int DeckCount = 4;
        private const double ScheduleLeadSeconds = 0.1;
        private const float MinLayerFadeSeconds = 0.25f;
        private const float MaxLayerFadeSeconds = 4f;
        private const float SilenceEpsilon = 0.0005f;

        private sealed class Deck
        {
            public readonly AudioSource[] Sources = new AudioSource[MaxLayers];
            public readonly float[] BaseVolume = new float[MaxLayers];
            public readonly float[] LayerGain = new float[MaxLayers];
            public string TrackId;
            public int LayerCount;
            public bool Active;
            public bool Stopping;
            public float StopSeconds;
            public float LayerFadeSeconds;
            public float Master;
        }

        private readonly Deck[] _decks = new Deck[DeckCount];
        private readonly float[] _layerTargets = new float[MaxLayers];

        private void Awake()
        {
            for (int d = 0; d < DeckCount; d++)
            {
                var deck = new Deck();
                for (int i = 0; i < MaxLayers; i++)
                {
                    AudioSource src = gameObject.AddComponent<AudioSource>();
                    src.playOnAwake = false;
                    src.spatialBlend = 0f;
                    src.loop = true;
                    src.volume = 0f;
                    deck.Sources[i] = src;
                }
                _decks[d] = deck;
            }
            _layerTargets[0] = 1f;
        }

        /// <summary>
        /// Starts a track at full volume, or keeps it running if it is already playing.
        /// </summary>
        /// <param name="clips">Stems in layer order (Base, Rhythm, Lead). Must be the same length to stay aligned.</param>
        /// <param name="linearVolumes">Full-level linear volume per stem.</param>
        public void PlayTrack(string trackId, AudioClip[] clips, float[] linearVolumes, int layerCount, AudioMixerGroup group, int priority)
        {
            if (string.IsNullOrEmpty(trackId) || clips == null || layerCount <= 0 || clips[0] == null) return;
            layerCount = Mathf.Min(layerCount, MaxLayers);

            Deck existing = FindDeck(trackId);
            if (existing != null)
            {
                existing.Stopping = false;
                existing.Master = 1f;
                return;
            }

            Deck deck = FindFreeDeck();
            if (deck == null) return;

            deck.TrackId = trackId;
            deck.LayerCount = layerCount;
            deck.Active = true;
            deck.Stopping = false;
            deck.Master = 1f;
            deck.LayerFadeSeconds = Mathf.Clamp(clips[0].length / BarsPerLoop, MinLayerFadeSeconds, MaxLayerFadeSeconds);

            // One shared DSP start time keeps the stems sample-aligned; starting them separately drifts.
            double startTime = AudioSettings.dspTime + ScheduleLeadSeconds;
            for (int i = 0; i < MaxLayers; i++)
            {
                AudioSource src = deck.Sources[i];
                bool used = i < layerCount && clips[i] != null;
                deck.BaseVolume[i] = used ? linearVolumes[i] : 0f;
                deck.LayerGain[i] = i == 0 ? 1f : 0f;
                src.volume = deck.BaseVolume[i] * deck.LayerGain[i];
                if (!used) continue;

                src.outputAudioMixerGroup = group;
                src.priority = priority;
                src.pitch = 1f;
                src.clip = clips[i];
                src.PlayScheduled(startTime);
            }
        }

        public void StopTrack(string trackId, float fadeSeconds)
        {
            Deck deck = FindDeck(trackId);
            if (deck == null) return;

            if (fadeSeconds <= 0.01f)
            {
                Release(deck);
                return;
            }
            deck.Stopping = true;
            deck.StopSeconds = fadeSeconds;
        }

        /// <summary>
        /// Sets which optional layers of layered tracks should be audible. Changes fade over one bar.
        /// </summary>
        public void SetLayerTargets(bool rhythmOn, bool leadOn)
        {
            _layerTargets[1] = rhythmOn ? 1f : 0f;
            _layerTargets[2] = leadOn ? 1f : 0f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int d = 0; d < DeckCount; d++)
            {
                Deck deck = _decks[d];
                if (!deck.Active) continue;

                if (deck.Stopping)
                {
                    deck.Master = Mathf.MoveTowards(deck.Master, 0f, dt / deck.StopSeconds);
                }

                for (int i = 0; i < deck.LayerCount; i++)
                {
                    if (!deck.Stopping)
                    {
                        deck.LayerGain[i] = Mathf.MoveTowards(deck.LayerGain[i], _layerTargets[i], dt / deck.LayerFadeSeconds);
                    }
                    deck.Sources[i].volume = deck.BaseVolume[i] * deck.LayerGain[i] * deck.Master;
                }

                if (deck.Stopping && deck.Master <= SilenceEpsilon)
                {
                    Release(deck);
                }
            }
        }

        private void Release(Deck deck)
        {
            for (int i = 0; i < MaxLayers; i++)
            {
                AudioSource src = deck.Sources[i];
                src.Stop();
                src.clip = null;
                src.volume = 0f;
            }
            deck.Active = false;
            deck.Stopping = false;
            deck.TrackId = null;
            deck.LayerCount = 0;
            deck.Master = 0f;
        }

        private Deck FindDeck(string trackId)
        {
            for (int d = 0; d < DeckCount; d++)
            {
                if (_decks[d].Active && _decks[d].TrackId == trackId) return _decks[d];
            }
            return null;
        }

        private Deck FindFreeDeck()
        {
            for (int d = 0; d < DeckCount; d++)
            {
                if (!_decks[d].Active) return _decks[d];
            }
            return null;
        }
    }
}
