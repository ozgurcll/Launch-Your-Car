using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using LaunchYourCar.Core;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;
using LaunchYourCar.Vehicle;

namespace LaunchYourCar.Audio
{
    public class AudioManager : MonoBehaviour, IAudioService
    {
        private sealed class RuntimeEventState
        {
            public AudioEventEntry Entry;
            public AudioMixerGroup ResolvedGroup;
            public int LastClipIndex = -1;
            public float LastPlayTime = -10f;
            public int LadderStep;
            public float LastLadderTime = -10f;
        }

        private sealed class ActiveLoopVoice
        {
            public string EventId;
            public AudioSource Source;
            public float BaseLinearVolume;
            public float FadeVelocity;
            public float TargetVolume;
            public bool Stopping;
        }

        [Header("Assets")]
        [SerializeField] private AudioMixer mainMixer;
        [SerializeField] private AudioEventCatalogSO catalog;

        [Header("Dependencies")]
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private CarController carController;

        [Header("Events")]
        [SerializeField] private RunEventsSO runEvents;
        [SerializeField] private EconomyEventsSO economyEvents;
        [SerializeField] private UIRequestEventsSO uiRequests;

        [Header("Voice Pool (AudioBible §5.1)")]
        [SerializeField, Range(8, 32)] private int oneShotPoolSize = 18;
        [SerializeField, Range(4, 12)] private int loopPoolSize = 8;

        private readonly Dictionary<string, RuntimeEventState> _eventLookup = new Dictionary<string, RuntimeEventState>(64);
        private readonly Dictionary<string, AudioMixerGroup> _groupLookup = new Dictionary<string, AudioMixerGroup>(12);
        private readonly Dictionary<string, AudioMixerSnapshot> _snapshotLookup = new Dictionary<string, AudioMixerSnapshot>(12);
        private readonly Dictionary<string, ActiveLoopVoice> _activeLoops = new Dictionary<string, ActiveLoopVoice>(12);
        private readonly List<string> _stoppedLoopKeys = new List<string>(8);

        private AudioSource[] _oneShotSources;
        private AudioSource[] _loopSources;
        private int _oneShotCursor;

        private bool _soundEnabled = true;
        private GamePhase _currentPhase = GamePhase.Garage;
        private string _currentZoneId = "meadow";
        private bool _wasHoldingCharge;
        private bool _wasInGreen;
        private bool _wasInRed;
        private bool _chargeRiserStarted;
        private float _fuelLowBeepTimer;
        private int _fuelLowBeepCount;
        private bool _isFuelLow;

        // Music runs on its own player (not the SFX loop pool). A layered track is the base event
        // plus optional "<eventId>.l2" / "<eventId>.l3" catalog entries (AudioBible §5.3).
        private const string MusicEventPrefix = "mus.";
        private static readonly string[] MusicLayerSuffixes = { string.Empty, ".l2", ".l3" };
        private readonly MusicLayerLogic _musicLayers = new MusicLayerLogic();
        private readonly AudioClip[] _musicClipBuffer = new AudioClip[MusicPlayer.MaxLayers];
        private readonly float[] _musicVolumeBuffer = new float[MusicPlayer.MaxLayers];
        private MusicPlayer _music;

        private static readonly string[] KnownSnapshots =
        {
            "Garage", "Charge", "Drive", "SlowMo", "RunEnd", "Result", "Pause", "AdBreak"
        };

        private void Awake()
        {
            BuildMixerLookups();
            BuildEventLookup();
            BuildSourcePools();
            BuildMusicPlayer();
        }

        private void OnEnable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged += HandlePhaseChanged;
                runEvents.PauseStateChanged += HandlePauseStateChanged;
                runEvents.ChargeUpdated += HandleChargeUpdated;
                runEvents.ChargeSegmentFilled += HandleChargeSegmentFilled;
                runEvents.LaunchExecuted += HandleLaunchExecuted;
                runEvents.FuelChanged += HandleFuelChanged;
                runEvents.NitroStateChanged += HandleNitroStateChanged;
                runEvents.ZoneEntered += HandleZoneEntered;
                runEvents.MilestoneReached += HandleMilestoneReached;
                runEvents.CoinPickedUp += HandleCoinPickedUp;
                runEvents.FuelPickedUp += HandleFuelPickedUp;
                runEvents.RampLaunched += HandleRampLaunched;
                runEvents.CarLanded += HandleCarLanded;
                runEvents.ObstacleHit += HandleObstacleHit;
                runEvents.BoostActivated += HandleBoostActivated;
                runEvents.StuntRingPassed += HandleStuntRingPassed;
                runEvents.ClutchSaveTriggered += HandleClutchSaveTriggered;
                runEvents.RunEnded += HandleRunEnded;
            }

            if (economyEvents != null)
            {
                economyEvents.UpgradePurchased += HandleUpgradePurchased;
                economyEvents.ToastRequested += HandleToastRequested;
            }

            if (uiRequests != null)
            {
                uiRequests.LaunchFromGarageRequested += HandleLaunchClicked;
                uiRequests.LaunchAgainRequested += HandleLaunchClicked;
                uiRequests.SoundToggleChanged += HandleSoundToggleChanged;
                uiRequests.HapticsToggleChanged += HandleGenericToggleChanged;
            }
        }

        private void OnDisable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged -= HandlePhaseChanged;
                runEvents.PauseStateChanged -= HandlePauseStateChanged;
                runEvents.ChargeUpdated -= HandleChargeUpdated;
                runEvents.ChargeSegmentFilled -= HandleChargeSegmentFilled;
                runEvents.LaunchExecuted -= HandleLaunchExecuted;
                runEvents.FuelChanged -= HandleFuelChanged;
                runEvents.NitroStateChanged -= HandleNitroStateChanged;
                runEvents.ZoneEntered -= HandleZoneEntered;
                runEvents.MilestoneReached -= HandleMilestoneReached;
                runEvents.CoinPickedUp -= HandleCoinPickedUp;
                runEvents.FuelPickedUp -= HandleFuelPickedUp;
                runEvents.RampLaunched -= HandleRampLaunched;
                runEvents.CarLanded -= HandleCarLanded;
                runEvents.ObstacleHit -= HandleObstacleHit;
                runEvents.BoostActivated -= HandleBoostActivated;
                runEvents.StuntRingPassed -= HandleStuntRingPassed;
                runEvents.ClutchSaveTriggered -= HandleClutchSaveTriggered;
                runEvents.RunEnded -= HandleRunEnded;
            }

            if (economyEvents != null)
            {
                economyEvents.UpgradePurchased -= HandleUpgradePurchased;
                economyEvents.ToastRequested -= HandleToastRequested;
            }

            if (uiRequests != null)
            {
                uiRequests.LaunchFromGarageRequested -= HandleLaunchClicked;
                uiRequests.LaunchAgainRequested -= HandleLaunchClicked;
                uiRequests.SoundToggleChanged -= HandleSoundToggleChanged;
                uiRequests.HapticsToggleChanged -= HandleGenericToggleChanged;
            }
        }

        private void Start()
        {
            if (upgradeManager != null && upgradeManager.SaveData != null)
            {
                ApplyMasterMute(upgradeManager.SaveData.soundEnabled);
            }
        }

        private void OnApplicationPause(bool paused)
        {
            AudioListener.pause = paused;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            UpdateLoopFades(dt);
            UpdateDrivingContinuousParams();
            UpdateMusicLayers(dt);
            UpdateFuelLowWarning(dt);
        }

        // --- IAudioService (AudioBible §8) ---

        public void Play(string eventId, float paramFloat = 0f)
        {
            if (!_soundEnabled || string.IsNullOrEmpty(eventId)) return;
            if (!_eventLookup.TryGetValue(eventId, out RuntimeEventState state)) return;

            AudioEventEntry entry = state.Entry;
            if (entry.clips == null || entry.clips.Length == 0) return;

            if (IsMusicEvent(eventId))
            {
                PlayMusic(eventId, state);
                return;
            }

            float now = Time.unscaledTime;
            if (entry.cooldownMs > 0 && (now - state.LastPlayTime) * 1000f < entry.cooldownMs)
            {
                return;
            }

            AudioClip clip = PickClipNoRepeat(state);
            if (clip == null) return;

            state.LastPlayTime = now;
            float linearVol = DbToLinear(entry.baseVolumeDb + Random.Range(-entry.volumeJitterDb, entry.volumeJitterDb));
            float pitch = ComputePitch(state, paramFloat, now);

            if (entry.loop)
            {
                PlayOrUpdateLoop(eventId, state, clip, linearVol, pitch);
            }
            else
            {
                PlayOneShotVoice(state, clip, linearVol, pitch);
            }
        }

        public void Stop(string eventId, float fadeSeconds = 0.1f)
        {
            if (string.IsNullOrEmpty(eventId)) return;
            if (IsMusicEvent(eventId))
            {
                if (_music != null) _music.StopTrack(eventId, fadeSeconds);
                return;
            }
            if (!_activeLoops.TryGetValue(eventId, out ActiveLoopVoice voice)) return;

            if (fadeSeconds <= 0.01f)
            {
                voice.Source.Stop();
                voice.Source.clip = null;
                _activeLoops.Remove(eventId);
            }
            else
            {
                voice.Stopping = true;
                voice.TargetVolume = 0f;
                voice.FadeVelocity = Mathf.Max(0.1f, voice.Source.volume / fadeSeconds);
            }
        }

        public void SetParam(string paramId, float value)
        {
            if (string.IsNullOrEmpty(paramId)) return;

            switch (paramId)
            {
                case "charge.needle01":
                    if (_activeLoops.TryGetValue("veh.charge.rev", out ActiveLoopVoice revVoice))
                    {
                        revVoice.Source.pitch = Mathf.Lerp(0.8f, 1.6f, Mathf.Clamp01(value));
                    }
                    break;

                case "drive.speed01":
                    if (_activeLoops.TryGetValue("veh.engine.drive", out ActiveLoopVoice driveVoice))
                    {
                        float nitroBonus = carController != null && carController.IsNitroActive ? 0.15f : 0f;
                        driveVoice.Source.pitch = Mathf.Lerp(0.9f, 1.6f, Mathf.Clamp01(value)) + nitroBonus;
                    }
                    break;
            }
        }

        public void SetState(string stateId, float transitionSeconds = 0.25f)
        {
            if (string.IsNullOrEmpty(stateId)) return;
            if (_snapshotLookup.TryGetValue(stateId, out AudioMixerSnapshot snapshot) && snapshot != null)
            {
                snapshot.TransitionTo(Mathf.Max(0.01f, transitionSeconds));
            }
        }

        // --- Event Handlers ---

        private void HandlePhaseChanged(GamePhase phase)
        {
            _currentPhase = phase;
            _isFuelLow = false;
            _fuelLowBeepCount = 0;

            switch (phase)
            {
                case GamePhase.Garage:
                    StopAllGameplayLoops(0.15f);
                    Stop("mus.result", 0.15f);
                    SetState("Garage", 0.4f);
                    Play("mus.garage");
                    Play("amb.garage");
                    Play("veh.engine.idle");
                    break;

                case GamePhase.Charging:
                    _wasHoldingCharge = false;
                    _wasInGreen = false;
                    _wasInRed = false;
                    _chargeRiserStarted = false;
                    Stop("mus.result", 0.15f);
                    // Every run starts in the first zone again; ZoneTracker resets without raising ZoneEntered.
                    StopAllGameplayLoops(0.15f);
                    _currentZoneId = "meadow";
                    SetState("Charge", 0.25f);
                    Play("veh.engine.idle");
                    break;

                case GamePhase.Driving:
                    StopChargeLoops(0.05f);
                    Stop("veh.engine.idle", 0.05f);
                    Stop("mus.garage", 0.25f);
                    Stop("amb.garage", 0.25f);
                    SetState("Drive", 0.15f);
                    _musicLayers.Reset();
                    Play("veh.engine.drive");
                    Play($"mus.zone.{_currentZoneId}");
                    Play($"amb.{_currentZoneId}");
                    break;

                case GamePhase.RollOut:
                    Stop("veh.engine.drive", 0.1f);
                    Play("veh.engine.stall");
                    SetState("RunEnd", 0.4f);
                    break;

                case GamePhase.Results:
                    StopAllGameplayLoops(0.2f);
                    Play("veh.rollout.stop");
                    SetState("Result", 0.3f);
                    Play("ui.panel.in");
                    Play("stg.result.show");
                    Play("mus.result");
                    break;
            }
        }

        private void HandlePauseStateChanged(bool isPaused)
        {
            if (isPaused)
            {
                Play("ui.pause.open");
                SetState("Pause", 0.15f);
            }
            else
            {
                Play("ui.pause.close");
                string backState = _currentPhase switch
                {
                    GamePhase.Charging => "Charge",
                    GamePhase.Driving => "Drive",
                    GamePhase.RollOut => "RunEnd",
                    GamePhase.Results => "Result",
                    _ => "Garage"
                };
                SetState(backState, 0.15f);
            }
        }

        private void HandleChargeUpdated(float needle01, float _, bool inGreen, bool inRed, bool holding)
        {
            if (holding && !_chargeRiserStarted)
            {
                _chargeRiserStarted = true;
                Play("veh.charge.rev");
                Play("veh.charge.riser");
            }

            if (_wasHoldingCharge && !holding)
            {
                Play("veh.charge.release");
            }
            _wasHoldingCharge = holding;

            SetParam("charge.needle01", needle01);

            if (inGreen && !_wasInGreen) Play("veh.charge.green");
            else if (!inGreen && _wasInGreen) Stop("veh.charge.green", 0.15f);
            _wasInGreen = inGreen;

            if (inRed && !_wasInRed) Play("veh.charge.limiter");
            else if (!inRed && _wasInRed) Stop("veh.charge.limiter", 0.1f);
            _wasInRed = inRed;
        }

        private void HandleLaunchExecuted(LaunchOutcome outcome)
        {
            StopChargeLoops(0.05f);
            Play("veh.launch");
            string tierEvent = outcome.Tier switch
            {
                LaunchTier.Weak => "stg.launch.weak",
                LaunchTier.Good => "stg.launch.good",
                LaunchTier.Great => "stg.launch.great",
                LaunchTier.Perfect => "stg.launch.perfect",
                _ => "stg.launch.good"
            };
            Play(tierEvent);
        }

        private void HandleFuelChanged(float normalized01, float _)
        {
            bool low = _currentPhase == GamePhase.Driving && normalized01 > 0f && normalized01 < 0.15f;
            if (low && !_isFuelLow)
            {
                _fuelLowBeepTimer = 0f;
                _fuelLowBeepCount = 0;
            }
            _isFuelLow = low;
        }

        private void HandleNitroStateChanged(int _, int __, bool isActive)
        {
            if (isActive)
            {
                Play("veh.nitro.start");
                Play("veh.nitro.loop");
            }
            else
            {
                Stop("veh.nitro.loop", 0.1f);
                if (_currentPhase == GamePhase.Driving || _currentPhase == GamePhase.RollOut)
                {
                    Play("veh.nitro.end");
                }
            }
        }

        private void HandleZoneEntered(string zoneId, string _, int firstEnterReward)
        {
            string prevZone = _currentZoneId;
            _currentZoneId = string.IsNullOrEmpty(zoneId) ? "meadow" : zoneId;

            if (prevZone != _currentZoneId)
            {
                Stop($"mus.zone.{prevZone}", 0.5f);
                Stop($"amb.{prevZone}", 1.0f);
                Play($"mus.zone.{_currentZoneId}");
                Play($"amb.{_currentZoneId}");
            }

            Play("ui.zone.banner");
            if (firstEnterReward > 0)
            {
                Play($"stg.zone.{_currentZoneId}");
            }
        }

        private void HandleMilestoneReached(int distanceMeters, int _)
        {
            Play(distanceMeters >= 1000 ? "stg.milestone.major" : "stg.milestone.minor");
        }

        private void HandleCoinPickedUp(int _)
        {
            Play("sfx.coin");
            if (_eventLookup.TryGetValue("sfx.coin", out RuntimeEventState st) && st.LadderStep >= 5)
            {
                Play("sfx.coin.sparkle");
            }
        }

        private void HandleFuelPickedUp(float _) => Play("sfx.fuelcan");

        private void HandleRampLaunched(float angleDegrees, float _)
        {
            Play(angleDegrees >= 24f ? "veh.ramp.big" : "veh.ramp.small");
        }

        private void HandleCarLanded(float impactSpeed)
        {
            string surface = _currentZoneId switch
            {
                "desert" => "sand",
                "snow" => "snow",
                _ => "grass"
            };
            bool hard = impactSpeed >= 8f;
            Play($"veh.land.{surface}.{(hard ? "hard" : "soft")}");
        }

        private void HandleObstacleHit(string objectId)
        {
            switch (objectId)
            {
                case "cone":
                case "road_sign_warning":
                case "road_sign_arrow":
                    Play("sfx.cone.hit");
                    break;
                case "crate":
                case "tire_stack":
                case "oil_barrel":
                case "hay_bale":
                case "construction_gate":
                    Play("sfx.crate.break");
                    break;
                case "wall_low":
                case "jersey_barrier":
                case "stunt_ring":
                    Play("sfx.wall.hit");
                    break;
            }
        }

        private void HandleChargeSegmentFilled(int segmentIndex, float _)
        {
            // Escalating pentatonic chime across the 3 multiplier segments (GameFeel Spec §3.1).
            Play(segmentIndex >= 3 ? "stg.launch.perfect" : "sfx.coin.sparkle", segmentIndex * 2f);
        }

        private void HandleClutchSaveTriggered()
        {
            // Immediately clear RollOut music LPF and re-ignite engine sound (GameFeel Spec §3.5).
            SetParam("MusicLPF", 22000f);
            Play("sfx.fuel.pickup");
            Play("veh.nitro.start");
            Play("veh.engine.loop");
        }

        private void HandleStuntRingPassed()
        {
            Play("sfx.coin.sparkle");
            Play("sfx.boostpad");
        }

        private void HandleBoostActivated(bool isLaunchStation)
        {
            Play(isLaunchStation ? "sfx.lstation.go" : "sfx.boostpad");
        }

        private void HandleRunEnded(RunResult result)
        {
            if (result.IsNewBest)
            {
                Play("stg.newbest");
            }
        }

        private void HandleUpgradePurchased(string _, int __) => Play("ui.buy.success");
        private void HandleToastRequested(string _) => Play("ui.toast");
        private void HandleLaunchClicked() => Play("ui.click.launch");
        private void HandleGenericToggleChanged(bool on) => Play(on ? "ui.toggle.on" : "ui.toggle.off");

        private void HandleSoundToggleChanged(bool enabled)
        {
            ApplyMasterMute(enabled);
            if (enabled) Play("ui.toggle.on");
        }

        private void ApplyMasterMute(bool enabled)
        {
            _soundEnabled = enabled;
            if (mainMixer != null)
            {
                mainMixer.SetFloat("MasterVol", enabled ? 0f : -80f);
            }
        }

        // --- Internal Helpers ---

        private void UpdateDrivingContinuousParams()
        {
            if (_currentPhase != GamePhase.Driving || carController == null) return;
            SetParam("drive.speed01", carController.NormalizedSpeed01);
        }

        private static bool IsMusicEvent(string eventId)
        {
            return eventId.StartsWith(MusicEventPrefix, System.StringComparison.Ordinal);
        }

        private void PlayMusic(string eventId, RuntimeEventState baseState)
        {
            if (_music == null) return;

            int layerCount = 0;
            AudioClip baseClip = null;
            for (int i = 0; i < MusicLayerSuffixes.Length; i++)
            {
                RuntimeEventState layer = baseState;
                if (i > 0 && !_eventLookup.TryGetValue(eventId + MusicLayerSuffixes[i], out layer)) break;

                AudioClip[] clips = layer.Entry.clips;
                if (clips == null || clips.Length == 0 || clips[0] == null) break;

                if (i == 0)
                {
                    baseClip = clips[0];
                }
                else if (clips[0].samples != baseClip.samples || clips[0].frequency != baseClip.frequency)
                {
                    // Stems of different length would drift out of sync as they loop.
                    Debug.LogWarning($"[AudioManager] Music layer '{eventId}{MusicLayerSuffixes[i]}' does not match the base stem length; layer skipped.", this);
                    break;
                }

                _musicClipBuffer[i] = clips[0];
                _musicVolumeBuffer[i] = DbToLinear(layer.Entry.baseVolumeDb);
                layerCount++;
            }

            if (layerCount == 0) return;
            _music.PlayTrack(eventId, _musicClipBuffer, _musicVolumeBuffer, layerCount, baseState.ResolvedGroup, baseState.Entry.priority);
        }

        private void UpdateMusicLayers(float dt)
        {
            if (_music == null) return;

            bool inRun = _currentPhase == GamePhase.Driving || _currentPhase == GamePhase.RollOut;
            if (!inRun || carController == null)
            {
                _music.SetLayerTargets(false, false);
                return;
            }

            // Frozen while paused so layers do not close behind the pause menu.
            if (Time.timeScale > 0f)
            {
                _musicLayers.Tick(
                    carController.NormalizedSpeed01,
                    carController.IsNitroActive,
                    !carController.IsGrounded,
                    dt);
            }

            _music.SetLayerTargets(_musicLayers.RhythmOn, _musicLayers.LeadOn);
        }

        private void UpdateFuelLowWarning(float dt)
        {
            if (!_isFuelLow || Time.timeScale <= 0f) return;

            _fuelLowBeepTimer -= dt;
            if (_fuelLowBeepTimer <= 0f)
            {
                Play("sfx.fuel.low");
                _fuelLowBeepCount++;
                // AudioBible §3.3: 1.5 Hz for first 6 beeps, then 0.5 Hz to avoid ear fatigue.
                _fuelLowBeepTimer = _fuelLowBeepCount < 6 ? 0.66f : 2.0f;
            }
        }

        private void UpdateLoopFades(float dt)
        {
            if (_activeLoops.Count == 0) return;

            _stoppedLoopKeys.Clear();
            foreach (var kvp in _activeLoops)
            {
                ActiveLoopVoice v = kvp.Value;
                if (v.Stopping)
                {
                    v.Source.volume = Mathf.MoveTowards(v.Source.volume, 0f, v.FadeVelocity * dt);
                    if (v.Source.volume <= 0.001f)
                    {
                        v.Source.Stop();
                        v.Source.clip = null;
                        _stoppedLoopKeys.Add(kvp.Key);
                    }
                }
            }

            for (int i = 0; i < _stoppedLoopKeys.Count; i++)
            {
                _activeLoops.Remove(_stoppedLoopKeys[i]);
            }
        }

        private void StopChargeLoops(float fadeSeconds)
        {
            Stop("veh.charge.rev", fadeSeconds);
            Stop("veh.charge.green", fadeSeconds);
            Stop("veh.charge.limiter", fadeSeconds);
        }

        private void StopAllGameplayLoops(float fadeSeconds)
        {
            StopChargeLoops(fadeSeconds);
            Stop("veh.engine.drive", fadeSeconds);
            Stop("veh.nitro.loop", fadeSeconds);
            Stop("mus.zone.meadow", fadeSeconds);
            Stop("mus.zone.desert", fadeSeconds);
            Stop("mus.zone.snow", fadeSeconds);
            Stop("amb.meadow", fadeSeconds);
            Stop("amb.desert", fadeSeconds);
            Stop("amb.snow", fadeSeconds);
        }

        private void PlayOneShotVoice(RuntimeEventState state, AudioClip clip, float volume, float pitch)
        {
            if (_oneShotSources == null || _oneShotSources.Length == 0) return;

            AudioSource src = _oneShotSources[_oneShotCursor];
            _oneShotCursor = (_oneShotCursor + 1) % _oneShotSources.Length;

            src.outputAudioMixerGroup = state.ResolvedGroup;
            src.priority = state.Entry.priority;
            src.pitch = pitch;
            src.volume = volume;
            src.clip = clip;
            src.Play();
        }

        private void PlayOrUpdateLoop(string eventId, RuntimeEventState state, AudioClip clip, float volume, float pitch)
        {
            if (_activeLoops.TryGetValue(eventId, out ActiveLoopVoice existing))
            {
                existing.Stopping = false;
                existing.TargetVolume = volume;
                existing.Source.volume = volume;
                existing.Source.pitch = pitch;
                if (!existing.Source.isPlaying) existing.Source.Play();
                return;
            }

            AudioSource freeSrc = null;
            for (int i = 0; i < _loopSources.Length; i++)
            {
                if (!_loopSources[i].isPlaying && _loopSources[i].clip == null)
                {
                    freeSrc = _loopSources[i];
                    break;
                }
            }
            if (freeSrc == null) return;

            freeSrc.outputAudioMixerGroup = state.ResolvedGroup;
            freeSrc.priority = state.Entry.priority;
            freeSrc.loop = true;
            freeSrc.clip = clip;
            freeSrc.volume = volume;
            freeSrc.pitch = pitch;
            freeSrc.Play();

            _activeLoops[eventId] = new ActiveLoopVoice
            {
                EventId = eventId,
                Source = freeSrc,
                BaseLinearVolume = volume,
                TargetVolume = volume,
                Stopping = false
            };
        }

        private static AudioClip PickClipNoRepeat(RuntimeEventState state)
        {
            AudioClip[] clips = state.Entry.clips;
            if (clips.Length == 1) return clips[0];

            int idx = Random.Range(0, clips.Length);
            if (idx == state.LastClipIndex)
            {
                idx = (idx + 1) % clips.Length;
            }
            state.LastClipIndex = idx;
            return clips[idx];
        }

        private static float ComputePitch(RuntimeEventState state, float paramFloat, float now)
        {
            AudioEventEntry entry = state.Entry;
            if (entry.pitchLadderSemitones != null && entry.pitchLadderSemitones.Length > 0)
            {
                if (now - state.LastLadderTime <= entry.ladderResetSeconds)
                {
                    state.LadderStep = Mathf.Min(state.LadderStep + 1, entry.pitchLadderSemitones.Length - 1);
                }
                else
                {
                    state.LadderStep = 0;
                }
                state.LastLadderTime = now;

                int semitones = entry.pitchLadderSemitones[state.LadderStep];
                float ladderPitch = Mathf.Pow(2f, semitones / 12f);
                return ladderPitch + Random.Range(-entry.pitchJitter, entry.pitchJitter);
            }

            float basePitch = Mathf.Lerp(entry.pitchMin, entry.pitchMax, Mathf.Clamp01(paramFloat));
            return basePitch + Random.Range(-entry.pitchJitter, entry.pitchJitter);
        }

        private static float DbToLinear(float db)
        {
            return db <= -80f ? 0f : Mathf.Pow(10f, db / 20f);
        }

        private void BuildMixerLookups()
        {
            if (mainMixer == null) return;

            AudioMixerGroup[] groups = mainMixer.FindMatchingGroups(string.Empty);
            for (int i = 0; i < groups.Length; i++)
            {
                if (groups[i] != null && !_groupLookup.ContainsKey(groups[i].name))
                {
                    _groupLookup.Add(groups[i].name, groups[i]);
                }
            }

            for (int i = 0; i < KnownSnapshots.Length; i++)
            {
                AudioMixerSnapshot snap = mainMixer.FindSnapshot(KnownSnapshots[i]);
                if (snap != null)
                {
                    _snapshotLookup[KnownSnapshots[i]] = snap;
                }
            }
        }

        private void BuildEventLookup()
        {
            if (catalog == null) return;

            AudioMixerGroup defaultGroup = _groupLookup.TryGetValue("SFX_World", out var g) ? g : null;
            for (int i = 0; i < catalog.Count; i++)
            {
                AudioEventEntry entry = catalog.GetAt(i);
                if (entry == null || string.IsNullOrEmpty(entry.eventId)) continue;

                AudioMixerGroup resolved = defaultGroup;
                if (!string.IsNullOrEmpty(entry.mixerGroupName) && _groupLookup.TryGetValue(entry.mixerGroupName, out var exact))
                {
                    resolved = exact;
                }

                _eventLookup[entry.eventId] = new RuntimeEventState
                {
                    Entry = entry,
                    ResolvedGroup = resolved
                };
            }
        }

        private void BuildMusicPlayer()
        {
            GameObject musicRoot = new GameObject("_Music");
            musicRoot.transform.SetParent(transform, false);
            _music = musicRoot.AddComponent<MusicPlayer>();
        }

        private void BuildSourcePools()
        {
            GameObject poolRoot = new GameObject("_AudioVoices");
            poolRoot.transform.SetParent(transform, false);

            _oneShotSources = new AudioSource[oneShotPoolSize];
            for (int i = 0; i < oneShotPoolSize; i++)
            {
                AudioSource src = poolRoot.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _oneShotSources[i] = src;
            }

            _loopSources = new AudioSource[loopPoolSize];
            for (int i = 0; i < loopPoolSize; i++)
            {
                AudioSource src = poolRoot.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                src.loop = true;
                _loopSources[i] = src;
            }
        }
    }
}
