namespace LaunchYourCar.Audio
{
    public interface IAudioService
    {
        void Play(string eventId, float paramFloat = 0f);
        void Stop(string eventId, float fadeSeconds = 0.1f);
        void SetParam(string paramId, float value);
        void SetState(string stateId, float transitionSeconds = 0.25f);
    }
}
