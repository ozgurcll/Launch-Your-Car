using UnityEngine;
using LaunchYourCar.Core;
using LaunchYourCar.Events;
using LaunchYourCar.Vehicle;

namespace LaunchYourCar.Camera
{
    public class FollowCameraController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private CarController carController;
        [SerializeField] private UnityEngine.Camera targetCamera;

        [Header("Events")]
        [SerializeField] private RunEventsSO runEvents;

        [Header("Phase Offsets")]
        [SerializeField] private Vector3 garageOffset = new Vector3(4.8f, 4.2f, -9.2f);
        [SerializeField] private Vector3 garageLookOffset = new Vector3(0f, -0.35f, 1.5f);
        [SerializeField] private Vector3 chargeOffset = new Vector3(0f, 3.6f, -7.2f);
        [SerializeField] private Vector3 driveOffset = new Vector3(0f, 5.2f, -9.8f);
        [SerializeField] private Vector3 driveLookOffset = new Vector3(0f, 1.4f, 8f);

        [Header("Dynamic Speed & FOV (GDD §2 & §6)")]
        [SerializeField] private float baseFov = 58f;
        [SerializeField] private float launchFovBoost = 8f;
        [SerializeField] private float nitroFovBoost = 10f;
        [SerializeField] private float maxSpeedPullback = 3.2f;
        [SerializeField] private float followSmoothSpeed = 8f;
        [SerializeField] private float fovSmoothSpeed = 6f;

        [Header("Big Ramp Slow-Mo (GDD §2.2)")]
        [SerializeField] private float bigRampMinAngle = 24f;
        [SerializeField] private float slowMoScale = 0.7f;
        [SerializeField] private float slowMoDuration = 0.2f;

        [Header("Trauma Shake")]
        [SerializeField] private float maxShakeOffset = 0.45f;
        [SerializeField] private float shakeDecay = 2.4f;

        private GamePhase _phase = GamePhase.Garage;
        private bool _isPaused;
        private float _trauma;
        private float _launchFovTimer;
        private float _garageOrbitAngle;
        private bool _snapNextFrame = true;

        private void Awake()
        {
            if (targetCamera == null) targetCamera = GetComponent<UnityEngine.Camera>();
        }

        private void OnEnable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged += HandlePhaseChanged;
                runEvents.PauseStateChanged += HandlePauseChanged;
                runEvents.LaunchExecuted += HandleLaunchExecuted;
                runEvents.CameraShakeRequested += AddTrauma;
                runEvents.RampLaunched += HandleRampLaunched;
            }
        }

        private void OnDisable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged -= HandlePhaseChanged;
                runEvents.PauseStateChanged -= HandlePauseChanged;
                runEvents.LaunchExecuted -= HandleLaunchExecuted;
                runEvents.CameraShakeRequested -= AddTrauma;
                runEvents.RampLaunched -= HandleRampLaunched;
            }
        }

        private void LateUpdate()
        {
            if (_isPaused || carController == null) return;

            float dt = Time.unscaledDeltaTime;
            Transform target = carController.transform;
            Vector3 targetPos = target.position;

            Vector3 desiredPos;
            Vector3 lookTarget;
            float desiredFov = baseFov;

            if (_phase == GamePhase.Garage)
            {
                _garageOrbitAngle = Mathf.Sin(Time.unscaledTime * 0.45f) * 22f;
                Quaternion orbit = Quaternion.Euler(0f, _garageOrbitAngle, 0f);
                desiredPos = targetPos + orbit * garageOffset;
                lookTarget = targetPos + garageLookOffset;
            }
            else if (_phase == GamePhase.Charging)
            {
                desiredPos = targetPos + chargeOffset;
                lookTarget = targetPos + new Vector3(0f, 1.3f, 4f);
            }
            else
            {
                float speed01 = carController.NormalizedSpeed01;
                float airLift = Mathf.Min(carController.Altitude * 0.45f, 4f);
                float pullback = speed01 * maxSpeedPullback + (carController.IsNitroActive ? 1.8f : 0f);

                desiredPos = new Vector3(
                    targetPos.x * 0.65f + driveOffset.x,
                    targetPos.y + driveOffset.y + airLift,
                    targetPos.z + driveOffset.z - pullback);

                lookTarget = new Vector3(
                    targetPos.x * 0.8f + driveLookOffset.x,
                    targetPos.y + driveLookOffset.y,
                    targetPos.z + driveLookOffset.z);

                desiredFov = baseFov + speed01 * 5f;
                if (_launchFovTimer > 0f)
                {
                    _launchFovTimer = Mathf.Max(0f, _launchFovTimer - dt);
                    desiredFov += launchFovBoost * (_launchFovTimer / 0.6f);
                }
                if (carController.IsNitroActive)
                {
                    desiredFov += nitroFovBoost;
                }
            }

            Vector3 shakeOffset = ComputeShakeOffset(dt);
            if (_snapNextFrame)
            {
                // Snap immediately on run reset so the camera never flies back thousands of meters (QA O-3).
                _snapNextFrame = false;
                transform.position = desiredPos + shakeOffset;
                if (targetCamera != null) targetCamera.fieldOfView = desiredFov;
            }
            else
            {
                float lerpFactor = 1f - Mathf.Exp(-followSmoothSpeed * dt);
                transform.position = Vector3.Lerp(transform.position, desiredPos + shakeOffset, lerpFactor);
                if (targetCamera != null)
                {
                    float fovLerp = 1f - Mathf.Exp(-fovSmoothSpeed * dt);
                    targetCamera.fieldOfView = Mathf.Lerp(targetCamera.fieldOfView, desiredFov, fovLerp);
                }
            }

            transform.LookAt(lookTarget);
        }

        private Vector3 ComputeShakeOffset(float dt)
        {
            if (_trauma <= 0.001f) return Vector3.zero;

            float amount = _trauma * _trauma * maxShakeOffset;
            float t = Time.unscaledTime * 35f;
            Vector3 offset = new Vector3(
                (Mathf.PerlinNoise(t, 0.3f) * 2f - 1f) * amount,
                (Mathf.PerlinNoise(0.7f, t) * 2f - 1f) * amount,
                0f);

            _trauma = Mathf.Max(0f, _trauma - shakeDecay * dt);
            return offset;
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            bool wasInRun = _phase == GamePhase.Driving || _phase == GamePhase.RollOut || _phase == GamePhase.Results;
            _phase = phase;
            if (phase == GamePhase.Garage || phase == GamePhase.Charging)
            {
                _launchFovTimer = 0f;
                _trauma = 0f;
                if (wasInRun)
                {
                    _snapNextFrame = true;
                }
            }
        }

        private void HandlePauseChanged(bool paused)
        {
            _isPaused = paused;
        }

        private void HandleLaunchExecuted(LaunchOutcome _)
        {
            _launchFovTimer = 0.6f;
        }

        private void HandleRampLaunched(float angleDegrees, float _)
        {
            if (angleDegrees >= bigRampMinAngle && !_isPaused)
            {
                runEvents?.RaiseSlowMoRequested(slowMoScale, slowMoDuration);
            }
        }

        private void AddTrauma(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }
    }
}
