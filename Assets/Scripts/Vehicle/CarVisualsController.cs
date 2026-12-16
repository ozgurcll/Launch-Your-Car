using UnityEngine;
using LaunchYourCar.Core;
using LaunchYourCar.Events;

namespace LaunchYourCar.Vehicle
{
    public class CarVisualsController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CarController carController;
        [SerializeField] private Transform bodyTransform;
        [SerializeField] private Transform blobShadowTransform;
        [SerializeField] private Transform[] wheelTransforms;
        [SerializeField] private GameObject wingLeft;
        [SerializeField] private GameObject wingRight;
        [SerializeField] private GameObject nitroLeft;
        [SerializeField] private GameObject nitroRight;

        [Header("Equipment Meshes")]
        [SerializeField] private Mesh stockWheelMesh;
        [SerializeField] private Mesh bigWheelMesh;

        [Header("VFX")]
        [SerializeField] private ParticleSystem exhaustSmokeVfx;
        [SerializeField] private ParticleSystem nitroFlameLeftVfx;
        [SerializeField] private ParticleSystem nitroFlameRightVfx;
        [SerializeField] private ParticleSystem landingDustVfx;

        [Header("Events")]
        [SerializeField] private RunEventsSO runEvents;
        [SerializeField] private EconomyEventsSO economyEvents;

        [Header("Visual Tuning")]
        [SerializeField] private float maxRollAngle = 10f;
        [SerializeField] private float maxAirPitchAngle = 24f;
        [SerializeField] private float wheelRadius = 0.56f;
        [SerializeField] private float chargeShakeAmplitude = 0.04f;
        [SerializeField] private float wingFoldedAngle = 45f;
        [SerializeField] private float blobShadowGroundY = 0.03f;

        private MeshFilter[] _wheelMeshFilters;
        private Vector3 _bodyRestLocalPos;
        private Vector3 _blobBaseScale;
        private GamePhase _phase;
        private bool _isHoldingCharge;
        private float _chargeNeedle01;
        private float _currentRoll;
        private float _currentPitch;
        private float _wingDeploy01;

        private void Awake()
        {
            if (carController == null) carController = GetComponent<CarController>();
            if (bodyTransform != null) _bodyRestLocalPos = bodyTransform.localPosition;
            if (blobShadowTransform != null) _blobBaseScale = blobShadowTransform.localScale;

            if (wheelTransforms != null && wheelTransforms.Length > 0)
            {
                _wheelMeshFilters = new MeshFilter[wheelTransforms.Length];
                for (int i = 0; i < wheelTransforms.Length; i++)
                {
                    if (wheelTransforms[i] != null)
                    {
                        _wheelMeshFilters[i] = wheelTransforms[i].GetComponent<MeshFilter>();
                    }
                }
            }
        }

        private void OnEnable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged += HandlePhaseChanged;
                runEvents.ChargeUpdated += HandleChargeUpdated;
                runEvents.NitroStateChanged += HandleNitroStateChanged;
                runEvents.CarLanded += HandleCarLanded;
            }

            if (economyEvents != null)
            {
                economyEvents.StatsRecalculated += ApplyEquipmentVisuals;
            }
        }

        private void OnDisable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged -= HandlePhaseChanged;
                runEvents.ChargeUpdated -= HandleChargeUpdated;
                runEvents.NitroStateChanged -= HandleNitroStateChanged;
                runEvents.CarLanded -= HandleCarLanded;
            }

            if (economyEvents != null)
            {
                economyEvents.StatsRecalculated -= ApplyEquipmentVisuals;
            }
        }

        private void Start()
        {
            if (carController != null)
            {
                ApplyEquipmentVisuals(carController.ActiveStats);
            }
        }

        private void LateUpdate()
        {
            if (carController == null) return;

            float dt = Time.deltaTime;
            UpdateBodyPose(dt);
            UpdateWheelSpin(dt);
            UpdateWings(dt);
            UpdateBlobShadow();
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            _phase = phase;
            if (phase != GamePhase.Charging)
            {
                _isHoldingCharge = false;
                _chargeNeedle01 = 0f;
                SetParticlePlaying(exhaustSmokeVfx, false);
            }

            if (phase == GamePhase.Garage || phase == GamePhase.Charging || phase == GamePhase.Results)
            {
                SetParticlePlaying(nitroFlameLeftVfx, false);
                SetParticlePlaying(nitroFlameRightVfx, false);
            }
        }

        private void HandleChargeUpdated(float needle01, float _, bool __, bool ___, bool holding)
        {
            _chargeNeedle01 = needle01;
            _isHoldingCharge = holding;
            SetParticlePlaying(exhaustSmokeVfx, _phase == GamePhase.Charging && holding);
        }

        private void HandleNitroStateChanged(int _, int __, bool isActive)
        {
            SetParticlePlaying(nitroFlameLeftVfx, isActive);
            SetParticlePlaying(nitroFlameRightVfx, isActive);
        }

        private void HandleCarLanded(float _)
        {
            if (landingDustVfx != null)
            {
                landingDustVfx.Play();
            }
        }

        private static void SetParticlePlaying(ParticleSystem ps, bool shouldPlay)
        {
            if (ps == null) return;
            if (shouldPlay)
            {
                if (!ps.isPlaying) ps.Play();
            }
            else
            {
                if (ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        public void ApplyEquipmentVisuals(PlayerStats stats)
        {
            bool hasWings = stats.WingsLevel > 0;
            if (wingLeft != null) wingLeft.SetActive(hasWings);
            if (wingRight != null) wingRight.SetActive(hasWings);

            bool hasNitro = stats.NitroLevel > 0;
            if (nitroLeft != null) nitroLeft.SetActive(hasNitro);
            if (nitroRight != null) nitroRight.SetActive(hasNitro);

            if (wheelTransforms != null)
            {
                bool useBig = stats.BigTiresLevel > 0;
                float tireScale = useBig ? 1f + stats.BigTiresLevel * 0.03f : 1f;
                Vector3 scaleVec = new Vector3(tireScale, tireScale, tireScale);

                for (int i = 0; i < wheelTransforms.Length; i++)
                {
                    if (wheelTransforms[i] == null) continue;
                    wheelTransforms[i].localScale = scaleVec;

                    if (_wheelMeshFilters != null && _wheelMeshFilters[i] != null)
                    {
                        Mesh targetMesh = useBig && bigWheelMesh != null ? bigWheelMesh : stockWheelMesh;
                        if (targetMesh != null)
                        {
                            _wheelMeshFilters[i].sharedMesh = targetMesh;
                        }
                    }
                }
            }
        }

        private void UpdateBodyPose(float dt)
        {
            if (bodyTransform == null) return;

            float targetRoll = (_phase == GamePhase.Driving || _phase == GamePhase.RollOut)
                ? -carController.SteerValue * maxRollAngle
                : 0f;

            float targetPitch = 0f;
            if (!carController.IsGrounded)
            {
                targetPitch = Mathf.Clamp(-carController.VerticalVelocity * 1.4f, -maxAirPitchAngle, maxAirPitchAngle);
            }

            _currentRoll = Mathf.Lerp(_currentRoll, targetRoll, Mathf.Clamp01(dt * 10f));
            _currentPitch = Mathf.Lerp(_currentPitch, targetPitch, Mathf.Clamp01(dt * 8f));
            bodyTransform.localRotation = Quaternion.Euler(_currentPitch, 0f, _currentRoll);

            if (_phase == GamePhase.Charging && _isHoldingCharge)
            {
                float shake = chargeShakeAmplitude * (0.3f + _chargeNeedle01 * 0.7f);
                float t = Time.time * 48f;
                bodyTransform.localPosition = _bodyRestLocalPos + new Vector3(
                    Mathf.Sin(t) * shake,
                    Mathf.Cos(t * 1.3f) * shake * 0.6f,
                    0f);
            }
            else
            {
                bodyTransform.localPosition = _bodyRestLocalPos;
            }
        }

        private void UpdateWheelSpin(float dt)
        {
            if (wheelTransforms == null || wheelRadius <= 0.01f) return;

            float spinSpeed = carController.ForwardSpeed;
            if (_phase == GamePhase.Charging && _isHoldingCharge)
            {
                spinSpeed = 12f + _chargeNeedle01 * 24f;
            }

            if (spinSpeed <= 0.01f) return;

            float degDelta = (spinSpeed / wheelRadius) * Mathf.Rad2Deg * dt;
            for (int i = 0; i < wheelTransforms.Length; i++)
            {
                if (wheelTransforms[i] != null)
                {
                    wheelTransforms[i].Rotate(Vector3.right, degDelta, Space.Self);
                }
            }
        }

        private void UpdateWings(float dt)
        {
            if (wingLeft == null && wingRight == null) return;

            bool shouldDeploy = !carController.IsGrounded && carController.ForwardSpeed > 8f;
            float targetDeploy = shouldDeploy ? 1f : 0f;
            _wingDeploy01 = Mathf.MoveTowards(_wingDeploy01, targetDeploy, dt * 5f);

            float zAngle = Mathf.Lerp(wingFoldedAngle, 0f, _wingDeploy01);
            if (wingLeft != null && wingLeft.activeSelf)
            {
                wingLeft.transform.localRotation = Quaternion.Euler(0f, 0f, -zAngle);
            }
            if (wingRight != null && wingRight.activeSelf)
            {
                wingRight.transform.localRotation = Quaternion.Euler(0f, 0f, zAngle);
            }
        }

        private void UpdateBlobShadow()
        {
            if (blobShadowTransform == null) return;

            Vector3 worldPos = transform.position;
            blobShadowTransform.position = new Vector3(worldPos.x, blobShadowGroundY, worldPos.z);

            float altFactor = Mathf.Clamp(1f - carController.Altitude * 0.04f, 0.35f, 1f);
            blobShadowTransform.localScale = new Vector3(_blobBaseScale.x * altFactor, _blobBaseScale.y * altFactor, _blobBaseScale.z);
        }
    }
}
