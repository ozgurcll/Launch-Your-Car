using UnityEngine;
using LaunchYourCar.Core;
using LaunchYourCar.Data;
using LaunchYourCar.Events;
using LaunchYourCar.Vehicle;

namespace LaunchYourCar.World
{
    public class ZoneTracker : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private ZoneCatalogSO zoneCatalog;
        [SerializeField] private CarController carController;

        [Header("Events")]
        [SerializeField] private RunEventsSO runEvents;

        private ZoneDefinition _currentZone;

        public ZoneDefinition CurrentZone => _currentZone;
        public float CurrentFrictionMultiplier => _currentZone != null ? _currentZone.frictionMultiplier : 1f;

        private void OnEnable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged += HandlePhaseChanged;
                runEvents.DistanceChanged += HandleDistanceChanged;
            }
        }

        private void OnDisable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged -= HandlePhaseChanged;
                runEvents.DistanceChanged -= HandleDistanceChanged;
            }
        }

        private void Start()
        {
            ResetToStartZone(notify: false);
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.Garage || phase == GamePhase.Charging)
            {
                ResetToStartZone(notify: false);
            }
        }

        private void HandleDistanceChanged(int meters)
        {
            if (zoneCatalog == null) return;

            ZoneDefinition zone = zoneCatalog.GetZoneForDistance(meters);
            if (zone == null) return;

            if (_currentZone == null || _currentZone.id != zone.id)
            {
                bool isInitial = _currentZone == null;
                _currentZone = zone;
                carController?.SetZoneFrictionMultiplier(_currentZone.frictionMultiplier);

                if (!isInitial)
                {
                    runEvents?.RaiseZoneEntered(_currentZone.id, _currentZone.displayName, _currentZone.firstEnterReward);
                }
            }
        }

        private void ResetToStartZone(bool notify)
        {
            if (zoneCatalog == null) return;

            _currentZone = zoneCatalog.GetZoneForDistance(0f);
            if (_currentZone != null)
            {
                carController?.SetZoneFrictionMultiplier(_currentZone.frictionMultiplier);
                if (notify)
                {
                    runEvents?.RaiseZoneEntered(_currentZone.id, _currentZone.displayName, _currentZone.firstEnterReward);
                }
            }
        }
    }
}
