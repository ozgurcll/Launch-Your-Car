using System.Collections.Generic;
using UnityEngine;
using LaunchYourCar.Core;
using LaunchYourCar.Data;
using LaunchYourCar.Vehicle;

namespace LaunchYourCar.World
{
    // Measured on obs_stunt_ring.fbx: ring frame around the hole, a base slab under it and two posts holding it.
    [System.Serializable]
    public struct StuntRingShape
    {
        public Vector3 centerOffset;
        [Min(0.1f)] public float holeRadius;
        [Min(0.1f)] public float outerRadius;
        [Min(0f)] public float grazeTolerance;
        [Min(0f)] public float baseHalfWidth;
        [Min(0f)] public float baseHeight;
        [Min(0f)] public float postInnerX;
        [Min(0f)] public float postOuterX;
        [Min(0f)] public float postHeight;

        public static StuntRingShape Default => new StuntRingShape
        {
            centerOffset = new Vector3(0f, 5.2f, 0f),
            holeRadius = 3.64f,
            outerRadius = 4.11f,
            grazeTolerance = 0.35f,
            baseHalfWidth = 3.2f,
            baseHeight = 0.7f,
            postInnerX = 2.22f,
            postOuterX = 2.78f,
            postHeight = 2.65f
        };
    }

    public static class ObstacleImpactUtility
    {
        // The car is shoved away from the obstacle center. A dead-center hit goes toward the middle of the road.
        public static float GetSidePushDirection(float obstacleX, float carX)
        {
            float offset = carX - obstacleX;
            if (Mathf.Abs(offset) > 0.05f) return Mathf.Sign(offset);
            return obstacleX > 0f ? -1f : 1f;
        }
    }

    public static class StuntRingUtility
    {
        // Pass: the whole car body fits through the hole. Hit: it overlaps the frame, the base or a post. Miss: neither.
        public static StuntRingContact Evaluate(StuntRingShape shape, Vector3 ringOrigin, Vector3 carCenter, Vector3 carExtents)
        {
            Vector3 ringCenter = ringOrigin + shape.centerOffset;
            float dx = Mathf.Abs(carCenter.x - ringCenter.x);
            float dy = Mathf.Abs(carCenter.y - ringCenter.y);

            // Car body as a rectangle in the ring plane: farthest and nearest point from the ring center.
            float farX = dx + carExtents.x;
            float farY = dy + carExtents.y;
            float passRadius = shape.holeRadius + shape.grazeTolerance;
            if (farX * farX + farY * farY <= passRadius * passRadius) return StuntRingContact.Pass;

            float nearX = Mathf.Max(0f, dx - carExtents.x);
            float nearY = Mathf.Max(0f, dy - carExtents.y);
            if (nearX * nearX + nearY * nearY <= shape.outerRadius * shape.outerRadius) return StuntRingContact.Hit;

            float offsetX = Mathf.Abs(carCenter.x - ringOrigin.x);
            float carBottom = carCenter.y - carExtents.y - ringOrigin.y;
            float carTop = carCenter.y + carExtents.y - ringOrigin.y;
            if (carTop < 0f) return StuntRingContact.Miss;

            bool hitsBase = carBottom <= shape.baseHeight && offsetX <= shape.baseHalfWidth + carExtents.x;
            bool hitsPost = carBottom <= shape.postHeight
                && offsetX + carExtents.x >= shape.postInnerX
                && offsetX - carExtents.x <= shape.postOuterX;
            return hitsBase || hitsPost ? StuntRingContact.Hit : StuntRingContact.Miss;
        }
    }

    public class WorldInteractable : MonoBehaviour, IWorldInteractable
    {
        [SerializeField] private string objectId;
        [SerializeField] private float pickupSpinSpeed = 120f;
        [SerializeField] private float obstacleKnockSpeed = 18f;
        [SerializeField] private float staticShakeDuration = 0.22f;
        [SerializeField] private float staticShakeAmplitude = 0.14f;
        [SerializeField] private ParticleSystem impactVfx;

        [Header("Stunt Ring")]
        [SerializeField] private StuntRingShape ringShape = StuntRingShape.Default;

        private WorldObjectDefinition _definition;
        private Renderer[] _meshRenderers;
        private bool _triggered;
        private bool _knockAnimating;
        private bool _staticShakeAnimating;
        private float _animTimer;
        private Vector3 _knockVelocity;
        private Vector3 _knockAngular;
        private Vector3 _restPosition;
        private ICarInteractableReceiver _ringReceiver;
        private Collider _ringCarCollider;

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
            _ringReceiver = null;
            _ringCarCollider = null;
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

            if (_ringReceiver != null)
            {
                // Wait until the car center reaches the ring plane.
                if (_ringCarCollider != null && _ringCarCollider.bounds.center.z < transform.position.z) return;
                ResolveStuntRing();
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
            TriggerInteraction(receiver, null);
        }

        public void TriggerInteraction(ICarInteractableReceiver receiver, Collider carCollider)
        {
            if (_triggered || receiver == null || _definition == null) return;
            _triggered = true;

            switch (_definition.category)
            {
                case WorldObjectCategory.Obstacle:
                    receiver.ApplyObstacleSlowdown(_definition.speedLossPercent, _definition.id);
                    ApplyObstacleSideEffects(receiver, carCollider);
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
                    // The trigger is entered a car length early: the ring is judged in Update when the car reaches its plane,
                    // so the result matches what the player sees.
                    _ringReceiver = receiver;
                    _ringCarCollider = carCollider;
                    enabled = true;
                    break;
            }
        }

        private void ResolveStuntRing()
        {
            ICarInteractableReceiver receiver = _ringReceiver;
            Bounds carBounds = _ringCarCollider != null
                ? _ringCarCollider.bounds
                : new Bounds(transform.position + ringShape.centerOffset, Vector3.zero);
            _ringReceiver = null;
            _ringCarCollider = null;
            enabled = false;

            StuntRingContact contact = StuntRingUtility.Evaluate(ringShape, transform.position, carBounds.center, carBounds.extents);
            if (contact == StuntRingContact.Miss) return;

            if (impactVfx != null) impactVfx.Play();
            if (contact == StuntRingContact.Hit)
            {
                // The ring frame is solid: clipping it costs speed and the ring shakes in place.
                receiver.ApplyObstacleSlowdown(_definition.speedLossPercent, _definition.id);
                StartStaticShake();
                return;
            }

            receiver.TriggerStuntRing();
        }

        // On top of the speed loss each obstacle family has its own bite: crates pay coins, oil slips, walls shove the car aside.
        private void ApplyObstacleSideEffects(ICarInteractableReceiver receiver, Collider carCollider)
        {
            if (_definition.coinValue > 0)
            {
                receiver.CollectCoin(_definition.coinValue);
            }

            if (_definition.slipSeconds > 0f)
            {
                receiver.ApplySlip(_definition.slipSeconds);
            }

            if (_definition.sidePushSpeed > 0f)
            {
                float carX = carCollider != null ? carCollider.bounds.center.x : 0f;
                receiver.ApplySidePush(ObstacleImpactUtility.GetSidePushDirection(transform.position.x, carX) * _definition.sidePushSpeed);
            }
        }

        private void StartStaticShake()
        {
            _restPosition = transform.position;
            _staticShakeAnimating = true;
            _animTimer = 0f;
            enabled = true;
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
