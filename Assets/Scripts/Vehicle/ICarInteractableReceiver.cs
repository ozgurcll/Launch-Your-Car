namespace LaunchYourCar.Vehicle
{
    public interface ICarInteractableReceiver
    {
        void ApplyObstacleSlowdown(float speedLossPercent, string objectId = null);
        void ApplySlip(float seconds);
        void ApplySidePush(float lateralSpeed);
        void ApplyRampLaunch(float angleDegrees, float speedMultiplier);
        void ApplyBoost(float speedMultiplier, float durationSeconds, bool consumesFuel);
        void ApplyLaunchStation(float speedMultiplier, float durationSeconds, float launchAngleDegrees);
        void AddFuel(float seconds);
        void CollectCoin(int baseAmount);
        void TriggerStuntRing();
    }
}
