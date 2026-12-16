using System.Collections.Generic;
using UnityEngine;
using LaunchYourCar.Core;
using LaunchYourCar.Data;
using LaunchYourCar.Vehicle;

namespace LaunchYourCar.World
{
    public class WorldInteractable : MonoBehaviour, IWorldInteractable
    {
        [SerializeField] private string objectId;
        [SerializeField] private float pickupSpinSpeed = 120f;
        [SerializeField] private float obstacleKnockSpeed = 18f;
        [SerializeField] private float staticShakeDuration = 0.22f;
        [SerializeField] private float staticShakeAmplitude = 0.14f;
        [SerializeField] private ParticleSystem impactVfx;

        private WorldObjectDefinition _definition;
        private Renderer[] _meshRenderers;
        private bool _triggered;
        private bool _knockAnimating;
        private bool _staticShakeAnimating;
        private float _animTimer;
        private Vector3 _knockVelocity;
        private Vector3 _knockAngular;
        private Vector3 _restPosition;

        public string ObjectId => _definition != null ? _definition.id : objectId;

        private void Awake()
        {
            CacheMeshRenderers();
            if (impactVfx == null)
            {
                impactVfx = GetComponentInChildren<ParticleSystem>(true);
            }
            enabled = false;
        }

        private void CacheMeshRenderers()
        {
            Renderer[] all = GetComponentsInChildren<Renderer>(true);
            var list = new List<Renderer>(all.Length);
            for (int i = 0; i < all.Length; i++)
            {
                // Exclude ParticleSystemRenderer so hiding broken meshes never hides VFX_CrateBreak/VFX_WallImpact.
                if (all[i] != null && !(all[i] is ParticleSystemRenderer))
                {
                    list.Add(all[i]);
                }
            }
            _meshRenderers = list.ToArray();
        }

        public void Configure(WorldObjectDefinition definition)
        {
            _definition = definition;
            if (definition != null)
            {
                objectId = definition.id;
            }
        }

        public void ResetInteractable()
        {
            _triggered = false;
            _knockAnimating = false;
            _staticShakeAnimating = false;
            _animTimer = 0f;
            _restPosition = transform.position;
            SetRenderersVisible(true);

            if (impactVfx != null)
            {
                impactVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            // Disable Update() on static objects (ramps, boosters, obstacles until hit) to eliminate empty per-frame calls (QA O-2).
            enabled = _definition != null && _definition.category == WorldObjectCategory.Pickup;
        }

        private void Update()
        {
            if (_definition == null)
            {
                enabled = false;
                return;
            }

            if (_definition.category == WorldObjectCategory.Pickup && !_triggered)
            {
                transform.Rotate(Vector3.up, pickupSpinSpeed * Time.deltaTime, Space.World);
                return;
            }

            if (_staticShakeAnimating)
            {
                _animTimer += Time.deltaTime;
                if (_animTimer >= staticShakeDuration)
                {
                    _staticShakeAnimating = false;
                    transform.position = _restPosition;
                    enabled = false;
                }
                else
                {
                    float decay = 1f - (_animTimer / staticShakeDuration);
                    float amp = staticShakeAmplitude * decay;
                    float t = _animTimer * 65f;
                    transform.position = _restPosition + new Vector3(
                        Mathf.Sin(t) * amp,
                        0f,
                        Mathf.Cos(t * 1.3f) * amp * 0.6f);
                }
                return;
            }

            if (_knockAnimating)
            {
                float dt = Time.deltaTime;
                _animTimer += dt;
                _knockVelocity.y -= 28f * dt;
                transform.position += _knockVelocity * dt;
                transform.Rotate(_knockAngular * dt, Space.Self);

                if (_animTimer >= 0.65f)
                {
                    _knockAnimating = false;
                    SetRenderersVisible(false);
                    enabled = false;
                }
                return;
            }

            enabled = false;
        }

        public void TriggerInteraction(ICarInteractableReceiver receiver)
        {
            if (_triggered || receiver == null || _definition == null) return;
            _triggered = true;

            switch (_definition.category)
            {
                case WorldObjectCategory.Obstacle:
                    receiver.ApplyObstacleSlowdown(_definition.speedLossPercent, _definition.id);
                    HandleObstacleImpact();
                    break;

                case WorldObjectCategory.Ramp:
                    receiver.ApplyRampLaunch(_definition.launchAngleDegrees, _definition.speedMultiplier);
                    break;

                case WorldObjectCategory.Booster:
                    receiver.ApplyBoost(_definition.speedMultiplier, _definition.durationSeconds, _definition.consumesFuel);
                    break;

                case WorldObjectCategory.Launcher:
                    receiver.ApplyLaunchStation(
                        _definition.speedMultiplier,
                        _definition.durationSeconds,
                        _definition.launchAngleDegrees);
                    break;

                case WorldObjectCategory.Pickup:
                    if (_definition.fuelSeconds > 0f)
                    {
                        receiver.AddFuel(_definition.fuelSeconds);
                    }
                    if (_definition.coinValue > 0)
                    {
                        receiver.CollectCoin(_definition.coinValue);
                    }
                    SetRenderersVisible(false);
                    enabled = false;
                    break;

                case WorldObjectCategory.StuntRing:
                    if (impactVfx != null) impactVfx.Play();
                    receiver.TriggerStuntRing();
                    break;
            }
        }

        private void HandleObstacleImpact()
        {
            if (impactVfx != null)
            {
                impactVfx.Play();
            }

            // Static/heavy obstacles (e.g., wall_low with obstacleKnockSpeed <= 0) stay grounded and shake in place.
            if (obstacleKnockSpeed <= 0f)
            {
                _restPosition = transform.position;
                _staticShakeAnimating = true;
                _animTimer = 0f;
                enabled = true;
                return;
            }

            // Breakable obstacles with a dedicated break VFX (e.g., crate) shatter immediately so VFX plays cleanly.
            if (impactVfx != null)
            {
                SetRenderersVisible(false);
                enabled = false;
                return;
            }

            // Light knockable obstacles without break VFX (e.g., cone) tumble away.
            _knockAnimating = true;
            _animTimer = 0f;
            float side = (transform.position.x >= 0f) ? 1f : -1f;
            _knockVelocity = new Vector3(side * obstacleKnockSpeed * 0.45f, obstacleKnockSpeed * 0.55f, obstacleKnockSpeed);
            _knockAngular = new Vector3(360f, 240f * side, 300f);
            enabled = true;
        }

        private void SetRenderersVisible(bool visible)
        {
            if (_meshRenderers == null) return;
            for (int i = 0; i < _meshRenderers.Length; i++)
            {
                if (_meshRenderers[i] != null)
                {
                    _meshRenderers[i].enabled = visible;
                }
            }
        }
    }
}
