using System;

namespace LaunchYourCar.Services
{
    public interface IRewardedAdService
    {
        bool IsAdReady { get; }
        void ShowRewardedAd(Action onCompleted, Action onFailed);
    }
}
