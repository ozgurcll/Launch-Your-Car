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
        [SerializeField] private float defaultRollAngle = 9f;
        [SerializeField] private float maxAirPitchAngle = 24f;
        [SerializeField] private float wheelRadius = 0.56f;
        [SerializeField] private float chargeShakeAmplitude = 0.04f;
        [SerializeField] private float wingFoldedAngle = 45f;
        [SerializeField] private float blobShadowGroundY = 0.03f;
        [SerializeField] private float landingSquashDuration = 0.16f;

        [Header("Nitro Flame Visual Tier Colors (GDD v1.0 §5.2)")]
        [SerializeField] private Color nitroTier1Color = new Color(1.0f, 0.45f, 0.1f, 1f);
        [SerializeField] private Color nitroTier2Color = new Color(0.1f, 0.9f, 1.0f, 1f);
        [SerializeField] private Color nitroTier3Color = new Color(0.85f, 0.35f, 1.0f, 1f);

        private MeshFilter[] _wheelMeshFilters;
        private Vector3 _bodyRestLocalPos;
        private Vector3 _bodyRestLocalScale = Vector3.one;
        private Vector3 _blobBaseScale = Vector3.one;
        private GamePhase _phase;
        private bool _isHoldingCharge;
        private float _chargeNeedle01;
        private float _currentRoll;
        private float _currentPitch;
        private float _wingDeploy01;
        private float _squashTimer;
        private float _activeRollAngle = 9f;
        private float _activeLandingSquash = 0.9f;

        // Launch anticipation -> stretch, Clutch Save pop, and Garage drop-bounce visual states.
        private float _launchAnimTimer;
        private float _clutchPopTimer;
        private float _garageDropTimer;
        private Vector3 _targetSquashScale = Vector3.one;

        private void Awake()
        {
            if (carController == null) carController = GetComponent<CarController>();
            CacheBodyAndWheels();
        }

        public void BindVehicleModel(GameObject modelRoot)
        {
            if (modelRoot == null) return;

            Transform root = modelRoot.transform;
            bodyTransform = root.Find("Body");
            blobShadowTransform = root.Find("BlobShadow");

            wheelTransforms = new[]
            {
                root.Find("Wheel_FL"),
                root.Find("Wheel_FR"),
                root.Find("Wheel_RL"),
                root.Find("Wheel_RR")
            };

            Transform wL = root.Find("Slot_Wing_L");
            Transform wR = root.Find("Slot_Wing_R");
            Transform nL = root.Find("Slot_Nitro_L");
            Transform nR = root.Find("Slot_Nitro_R");
            wingLeft = wL != null ? wL.gameObject : null;
            wingRight = wR != null ? wR.gameObject : null;
            nitroLeft = nL != null ? nL.gameObject : null;
            nitroRight = nR != null ? nR.gameObject : null;

            exhaustSmokeVfx = FindDeepParticle(root, "VFX_ExhaustSmoke");
            nitroFlameLeftVfx = FindDeepParticle(root, "VFX_NitroFlame_L");
            nitroFlameRightVfx = FindDeepParticle(root, "VFX_NitroFlame_R");
            landingDustVfx = FindDeepParticle(root, "VFX_LandingDust");

            CacheBodyAndWheels();
        }

        private void CacheBodyAndWheels()
        {
            if (bodyTransform != null)
            {
                _bodyRestLocalPos = bodyTransform.localPosition;
                _bodyRestLocalScale = bodyTransform.localScale;
            }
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
                runEvents.LaunchExecuted += HandleLaunchExecuted;
                runEvents.NitroStateChanged += HandleNitroStateChanged;
                runEvents.CarLanded += HandleCarLanded;
                runEvents.ClutchSaveTriggered += HandleClutchSaveTriggered;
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
                runEvents.LaunchExecuted -= HandleLaunchExecuted;
                runEvents.NitroStateChanged -= HandleNitroStateChanged;
                runEvents.CarLanded -= HandleCarLanded;
                runEvents.ClutchSaveTriggered -= HandleClutchSaveTriggered;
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
                _squashTimer = 0f;
                _launchAnimTimer = 0f;
                _clutchPopTimer = 0f;
            }
        }

        public void PlayGarageDropBounce()
        {
            _garageDropTimer = 0.38f;
            _squashTimer = 0f;
        }

        private void HandleLaunchExecuted(LaunchOutcome _)
        {
            // 0.08s anticipation squash + 0.22s launch stretch (GameFeel Spec §3.1).
            _launchAnimTimer = 0.30f;
            _squashTimer = 0f;
        }

        private void HandleClutchSaveTriggered()
        {
            _clutchPopTimer = 0.24f;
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

        private void HandleCarLanded(float impactSpeed)
        {
            if (landingDustVfx != null) landingDustVfx.Play();
            if (impactSpeed > 2.5f) _squashTimer = landingSquashDuration;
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
            _activeRollAngle = stats.RollAngleDeg > 0.1f ? stats.RollAngleDeg : defaultRollAngle;
            _activeLandingSquash = stats.LandingSquash > 0.1f ? stats.LandingSquash : 0.9f;

            bool hasWings = stats.WingsLevel > 0 || stats.PerkType == VehiclePerkType.AfterburnerWings;
            if (wingLeft != null) wingLeft.SetActive(hasWings);
            if (wingRight != null) wingRight.SetActive(hasWings);

            bool hasNitro = stats.NitroLevel > 0 || stats.NitroMaxCharges > 0;
            if (nitroLeft != null) nitroLeft.SetActive(hasNitro);
            if (nitroRight != null) nitroRight.SetActive(hasNitro);

            // Apply Nitro flame color tier (Lv.1 orange, Lv.5 blue plasma, Lv.10 purple-gold).
            Color flameColor = stats.NitroVisualTier >= 3 ? nitroTier3Color
                : (stats.NitroVisualTier >= 2 ? nitroTier2Color : nitroTier1Color);
            ApplyFlameColor(nitroFlameLeftVfx, flameColor);
            ApplyFlameColor(nitroFlameRightVfx, flameColor);

            if (wheelTransforms != null)
            {
                bool useBig = stats.BigTiresLevel > 0;
                float tierBonus = stats.BigTiresVisualTier >= 2 ? 0.08f : 0f;
                float tireScale = useBig ? 1f + stats.BigTiresLevel * 0.025f + tierBonus : 1f;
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

        private static void ApplyFlameColor(ParticleSystem ps, Color color)
        {
            if (ps == null) return;
            var main = ps.main;
            main.startColor = color;
        }

        private void UpdateBodyPose(float dt)
        {
            if (bodyTransform == null) return;

            float targetRoll = (_phase == GamePhase.Driving || _phase == GamePhase.RollOut)
                ? -carController.SteerValue * _activeRollAngle
                : 0f;

            float targetPitch = 0f;
            if (!carController.IsGrounded)
            {
                targetPitch = Mathf.Clamp(-carController.VerticalVelocity * 1.4f, -maxAirPitchAngle, maxAirPitchAngle);
            }
            else if (_launchAnimTimer > 0.22f)
            {
                // First 0.08s anticipation pitch back (-6 deg) before launch explosion.
                targetPitch = -6f;
            }

            _currentRoll = Mathf.Lerp(_currentRoll, targetRoll, Mathf.Clamp01(dt * 10f));
            _currentPitch = Mathf.Lerp(_currentPitch, targetPitch, Mathf.Clamp01(dt * 8f));
            bodyTransform.localRotation = Quaternion.Euler(_currentPitch, 0f, _currentRoll);

            Vector3 scaleMult = Vector3.one;
            Vector3 posOffset = Vector3.zero;

            if (_launchAnimTimer > 0f)
            {
                _launchAnimTimer = Mathf.Max(0f, _launchAnimTimer - Time.unscaledDeltaTime);
                if (_launchAnimTimer > 0.22f)
                {
                    // Anticipation squash (0.00 - 0.08s): (1.14, 0.84, 0.90)
                    float t = 1f - ((_launchAnimTimer - 0.22f) / 0.08f);
                    scaleMult = Vector3.Lerp(Vector3.one, new Vector3(1.14f, 0.84f, 0.90f), t);
                }
                else
                {
                    // Launch stretch (0.08 - 0.30s): (0.90, 1.08, 1.18) -> (1, 1, 1) with EaseOutBack
                    float t = 1f - (_launchAnimTimer / 0.22f);
                    scaleMult = Vector3.LerpUnclamped(new Vector3(0.90f, 1.08f, 1.18f), Vector3.one, EaseOutBack(t));
                }
            }
            else if (_squashTimer > 0f)
            {
                _squashTimer = Mathf.Max(0f, _squashTimer - dt);
                float t = 1f - (_squashTimer / landingSquashDuration);
                float wave = Mathf.Sin(t * Mathf.PI);
                float yScale = Mathf.Lerp(1f, _activeLandingSquash, wave);
                float xzScale = Mathf.Lerp(1f, 1f + (1f - _activeLandingSquash) * 0.65f, wave);
                scaleMult = new Vector3(xzScale, yScale, xzScale);
            }
            else if (_clutchPopTimer > 0f)
            {
                _clutchPopTimer = Mathf.Max(0f, _clutchPopTimer - Time.unscaledDeltaTime);
                float t = 1f - (_clutchPopTimer / 0.24f);
                float s = Mathf.LerpUnclamped(1.12f, 1f, EaseOutBack(t));
                scaleMult = new Vector3(s, s, s);
            }
            else if (_garageDropTimer > 0f && _phase == GamePhase.Garage)
            {
                _garageDropTimer = Mathf.Max(0f, _garageDropTimer - Time.unscaledDeltaTime);
                float t = 1f - (_garageDropTimer / 0.38f);
                if (t < 0.55f)
                {
                    float fallT = t / 0.55f;
                    posOffset.y = Mathf.Lerp(1.2f, 0f, fallT * fallT);
                }
                else
                {
                    float bounceT = (t - 0.55f) / 0.45f;
                    float wave = Mathf.Sin(bounceT * Mathf.PI);
                    scaleMult = new Vector3(1f + wave * 0.14f, 1f - wave * 0.18f, 1f + wave * 0.10f);
                }
            }

            bodyTransform.localScale = new Vector3(
                _bodyRestLocalScale.x * scaleMult.x,
                _bodyRestLocalScale.y * scaleMult.y,
                _bodyRestLocalScale.z * scaleMult.z);

            if (_phase == GamePhase.Charging && _isHoldingCharge)
            {
                float shake = chargeShakeAmplitude * (0.3f + _chargeNeedle01 * 0.7f);
                float t = Time.time * 48f;
                posOffset += new Vector3(
                    Mathf.Sin(t) * shake,
                    Mathf.Cos(t * 1.3f) * shake * 0.6f,
                    0f);
            }

            bodyTransform.localPosition = _bodyRestLocalPos + posOffset;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float x = Mathf.Clamp01(t) - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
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

        private static ParticleSystem FindDeepParticle(Transform root, string targetName)
        {
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].name == targetName)
                {
                    return children[i].GetComponent<ParticleSystem>();
                }
            }
            return null;
        }
    }
}
