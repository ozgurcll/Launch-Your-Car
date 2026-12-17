using System;
using UnityEngine;
using LaunchYourCar.Core;

namespace LaunchYourCar.Events
{
    [CreateAssetMenu(fileName = "RunEvents", menuName = "LaunchYourCar/Events/Run Events")]
    public class RunEventsSO : ScriptableObject
    {
        public event Action<GamePhase> PhaseChanged;
        public event Action<bool> PauseStateChanged;
        public event Action<bool> SettingsModalStateChanged;
        public event Action<float, float> SlowMoRequested;
        public event Action<float, float> HitStopRequested;

        // (needle01, timeRemaining, isInGreenZone, isInRedZone, isHolding)
        public event Action<float, float, bool, bool, bool> ChargeUpdated;
        // (fill01, segmentsFilled 0..3, coinMultiplier)
        public event Action<float, int, float> ChargeProgressUpdated;
        // (segmentIndex 1..3, coinMultiplier)
        public event Action<int, float> ChargeSegmentFilled;
        public event Action<LaunchOutcome> LaunchExecuted;

        public event Action<int> DistanceChanged;
        public event Action<float, float> FuelChanged;
        public event Action<int, int, bool> NitroStateChanged;
        public event Action<float> NitroCooldownUpdated;
        public event Action<bool, int> NitroRefillAvailabilityChanged;
        public event Action<bool, float> ExtraFuelOfferChanged;

        public event Action<string, string, int> ZoneEntered;
        public event Action<int, int> MilestoneReached;
        public event Action<int> CoinPickedUp;
        public event Action<float> FuelPickedUp;
        public event Action<float> CameraShakeRequested;
        public event Action<float, float> RampLaunched;
        public event Action<float> CarLanded;
        public event Action<string> ObstacleHit;
        public event Action<bool> BoostActivated;
        public event Action StuntRingPassed;
        public event Action<bool, float, float, int> StuntComboUpdated;
        public event Action<string, int> StuntPopRequested;
        public event Action NearMissOccurred;
        public event Action ClutchSaveTriggered;
        public event Action<HapticTier> HapticRequested;
        public event Action<Color, float> ScreenFlashRequested;

        public event Action<RunResult> RunEnded;

        public void RaisePhaseChanged(GamePhase phase) => PhaseChanged?.Invoke(phase);
        public void RaisePauseStateChanged(bool isPaused) => PauseStateChanged?.Invoke(isPaused);
        public void RaiseSettingsModalStateChanged(bool isOpen) => SettingsModalStateChanged?.Invoke(isOpen);
        public void RaiseSlowMoRequested(float scale, float durationSeconds) => SlowMoRequested?.Invoke(scale, durationSeconds);
        public void RaiseHitStopRequested(float scale, float durationSeconds) => HitStopRequested?.Invoke(scale, durationSeconds);
        public void RaiseChargeUpdated(float needle01, float timeLeft, bool inGreen, bool inRed, bool holding)
            => ChargeUpdated?.Invoke(needle01, timeLeft, inGreen, inRed, holding);
        public void RaiseChargeProgressUpdated(float fill01, int segmentsFilled, float coinMultiplier)
            => ChargeProgressUpdated?.Invoke(fill01, segmentsFilled, coinMultiplier);
        public void RaiseChargeSegmentFilled(int segmentIndex, float coinMultiplier)
            => ChargeSegmentFilled?.Invoke(segmentIndex, coinMultiplier);
        public void RaiseLaunchExecuted(LaunchOutcome outcome) => LaunchExecuted?.Invoke(outcome);
        public void RaiseDistanceChanged(int meters) => DistanceChanged?.Invoke(meters);
        public void RaiseFuelChanged(float normalized01, float secondsRemaining) => FuelChanged?.Invoke(normalized01, secondsRemaining);
        public void RaiseNitroStateChanged(int charges, int maxCharges, bool isActive) => NitroStateChanged?.Invoke(charges, maxCharges, isActive);
        public void RaiseNitroCooldownUpdated(float normalizedRemaining01) => NitroCooldownUpdated?.Invoke(normalizedRemaining01);
        public void RaiseNitroRefillAvailabilityChanged(bool visible, int cost) => NitroRefillAvailabilityChanged?.Invoke(visible, cost);
        public void RaiseExtraFuelOfferChanged(bool visible, float extraSeconds) => ExtraFuelOfferChanged?.Invoke(visible, extraSeconds);
        public void RaiseZoneEntered(string zoneId, string displayName, int firstEnterReward) => ZoneEntered?.Invoke(zoneId, displayName, firstEnterReward);
        public void RaiseMilestoneReached(int distanceMeters, int coinReward) => MilestoneReached?.Invoke(distanceMeters, coinReward);
        public void RaiseCoinPickedUp(int amount) => CoinPickedUp?.Invoke(amount);
        public void RaiseFuelPickedUp(float seconds) => FuelPickedUp?.Invoke(seconds);
        public void RaiseCameraShakeRequested(float trauma) => CameraShakeRequested?.Invoke(trauma);
        public void RaiseRampLaunched(float angleDegrees, float speedMultiplier) => RampLaunched?.Invoke(angleDegrees, speedMultiplier);
        public void RaiseCarLanded(float impactSpeed) => CarLanded?.Invoke(impactSpeed);
        public void RaiseObstacleHit(string objectId) => ObstacleHit?.Invoke(objectId);
        public void RaiseBoostActivated(bool isLaunchStation) => BoostActivated?.Invoke(isLaunchStation);
        public void RaiseStuntRingPassed() => StuntRingPassed?.Invoke();
        public void RaiseStuntComboUpdated(bool active, float multiplier, float decay01, int chainCount)
            => StuntComboUpdated?.Invoke(active, multiplier, decay01, chainCount);
        public void RaiseStuntPopRequested(string label, int bonusCoins) => StuntPopRequested?.Invoke(label, bonusCoins);
        public void RaiseNearMissOccurred() => NearMissOccurred?.Invoke();
        public void RaiseClutchSaveTriggered() => ClutchSaveTriggered?.Invoke();
        public void RaiseHapticRequested(HapticTier tier) => HapticRequested?.Invoke(tier);
        public void RaiseScreenFlashRequested(Color color, float durationSeconds) => ScreenFlashRequested?.Invoke(color, durationSeconds);
        public void RaiseRunEnded(RunResult result) => RunEnded?.Invoke(result);
    }
}
