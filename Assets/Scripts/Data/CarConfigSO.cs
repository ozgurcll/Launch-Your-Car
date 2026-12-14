using UnityEngine;

namespace LaunchYourCar.Data
{
    [CreateAssetMenu(fileName = "CarConfig", menuName = "LaunchYourCar/Config/Car Config")]
    public class CarConfigSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string carId = "starter_truck";

        [Header("Base Movement (GDD §7)")]
        [SerializeField, Min(1f)] private float baseMaxSpeed = 30f;
        [SerializeField, Min(0.5f)] private float baseFuelSeconds = 6f;
        [SerializeField, Min(1f)] private float acceleration = 12f;
        [SerializeField, Min(0.5f)] private float coastDecel = 4f;

        [Header("Steering & Road Bounds")]
        [SerializeField, Min(0.1f)] private float steerSensitivity = 1f;
        [SerializeField, Range(0f, 1f)] private float airSteerMultiplier = 0.5f;
        [SerializeField, Min(1f)] private float lateralSpeed = 14f;
        [SerializeField, Min(1f)] private float roadHalfWidth = 5.5f;

        [Header("Nitro & Landing")]
        [SerializeField, Min(1f)] private float nitroSpeedMultiplier = 1.5f;
        [SerializeField, Min(1f)] private float nitroAccelMultiplier = 2f;
        [SerializeField, Range(0f, 1f)] private float baseLandingSpeedLoss = 0.25f;
        [SerializeField, Min(0.1f)] private float hardLandingVelocityThreshold = 8f;

        [Header("Run End Rule (GDD §1)")]
        [SerializeField, Min(0.1f)] private float stopSpeedThreshold = 2f;
        [SerializeField, Min(0.1f)] private float stopDurationSeconds = 1f;

        public string CarId => carId;
        public float BaseMaxSpeed => baseMaxSpeed;
        public float BaseFuelSeconds => baseFuelSeconds;
        public float Acceleration => acceleration;
        public float CoastDecel => coastDecel;
        public float SteerSensitivity => steerSensitivity;
        public float AirSteerMultiplier => airSteerMultiplier;
        public float LateralSpeed => lateralSpeed;
        public float RoadHalfWidth => roadHalfWidth;
        public float NitroSpeedMultiplier => nitroSpeedMultiplier;
        public float NitroAccelMultiplier => nitroAccelMultiplier;
        public float BaseLandingSpeedLoss => baseLandingSpeedLoss;
        public float HardLandingVelocityThreshold => hardLandingVelocityThreshold;
        public float StopSpeedThreshold => stopSpeedThreshold;
        public float StopDurationSeconds => stopDurationSeconds;
    }
}
