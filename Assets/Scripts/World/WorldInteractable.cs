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

        private WorldObjectDefinition _definition;
        private Renderer[] _renderers;
        private bool _triggered;
        private bool _knockAnimating;
        private float _knockTimer;
        private Vector3 _knockVelocity;
        private Vector3 _knockAngular;
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;

        public string ObjectId => _definition != null ? _definition.id : objectId;

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
        }

        public void Configure(WorldObjectDefinition definition)
        {
            _definition = definition;
            if (definition != null)
            {
                objectId = definition.id;
            }
        }

        public void CaptureSpawnPose()
        {
            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;
        }

        public void ResetInteractable()
        {
            _triggered = false;
            _knockAnimating = false;
            _knockTimer = 0f;
            SetRenderersVisible(true);
        }

        private void Update()
        {
            if (_definition == null) return;

            if (_definition.category == WorldObjectCategory.Pickup && !_triggered)
            {
                transform.Rotate(Vector3.up, pickupSpinSpeed * Time.deltaTime, Space.World);
                return;
            }

            if (_knockAnimating)
            {
                float dt = Time.deltaTime;
                _knockTimer += dt;
                _knockVelocity.y -= 28f * dt;
                transform.position += _knockVelocity * dt;
                transform.Rotate(_knockAngular * dt, Space.Self);

                if (_knockTimer >= 0.65f)
                {
                    _knockAnimating = false;
                    SetRenderersVisible(false);
                }
            }
        }

        public void TriggerInteraction(ICarInteractableReceiver receiver)
        {
            if (_triggered || receiver == null || _definition == null) return;
            _triggered = true;

            switch (_definition.category)
            {
                case WorldObjectCategory.Obstacle:
                    receiver.ApplyObstacleSlowdown(_definition.speedLossPercent);
                    StartObstacleKnock();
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
                    break;
            }
        }

        private void StartObstacleKnock()
        {
            _knockAnimating = true;
            _knockTimer = 0f;
            float side = (transform.position.x >= 0f) ? 1f : -1f;
            _knockVelocity = new Vector3(side * obstacleKnockSpeed * 0.45f, obstacleKnockSpeed * 0.55f, obstacleKnockSpeed);
            _knockAngular = new Vector3(360f, 240f * side, 300f);
        }

        private void SetRenderersVisible(bool visible)
        {
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null)
                {
                    _renderers[i].enabled = visible;
                }
            }
        }
    }
}
