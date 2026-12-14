using System;
using UnityEngine;

namespace LaunchYourCar.Services
{
    // Placeholder rewarded ad implementation for MVP/Editor testing; swap with real SDK implementation later.
    public class MockRewardedAdService : MonoBehaviour, IRewardedAdService
    {
        [SerializeField] private bool simulateAvailable = true;

        public bool IsAdReady => simulateAvailable;

        public void ShowRewardedAd(Action onCompleted, Action onFailed)
        {
            if (simulateAvailable)
            {
                onCompleted?.Invoke();
            }
            else
            {
                onFailed?.Invoke();
            }
        }
    }
}
