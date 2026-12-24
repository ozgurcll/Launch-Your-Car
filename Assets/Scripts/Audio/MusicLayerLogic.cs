namespace LaunchYourCar.Audio
{
    /// <summary>
    /// Decides which vertical music layers are audible while driving (AudioBible §5.3).
    /// Pure logic with no Unity dependencies so it can be covered by EditMode tests.
    /// </summary>
    public sealed class MusicLayerLogic
    {
        /// <summary>L2 Rhythm opens at or above this normalized speed.</summary>
        public const float RhythmSpeedThreshold = 0.55f;

        /// <summary>A layer closes only after its trigger has been absent this long (hysteresis).</summary>
        public const float ReleaseDelaySeconds = 1.5f;

        private float _rhythmIdleSeconds;
        private float _leadIdleSeconds;

        public bool RhythmOn { get; private set; }
        public bool LeadOn { get; private set; }

        public void Reset()
        {
            RhythmOn = false;
            LeadOn = false;
            _rhythmIdleSeconds = 0f;
            _leadIdleSeconds = 0f;
        }

        public void Tick(float speed01, bool nitroActive, bool airborne, float deltaSeconds)
        {
            bool rhythmWanted = speed01 >= RhythmSpeedThreshold || nitroActive;
            bool leadWanted = nitroActive || airborne;

            RhythmOn = Step(RhythmOn, rhythmWanted, ref _rhythmIdleSeconds, deltaSeconds);
            LeadOn = Step(LeadOn, leadWanted, ref _leadIdleSeconds, deltaSeconds);
        }

        private static bool Step(bool isOn, bool wanted, ref float idleSeconds, float deltaSeconds)
        {
            if (wanted)
            {
                idleSeconds = 0f;
                return true;
            }

            if (!isOn) return false;

            idleSeconds += deltaSeconds;
            return idleSeconds < ReleaseDelaySeconds;
        }
    }
}
