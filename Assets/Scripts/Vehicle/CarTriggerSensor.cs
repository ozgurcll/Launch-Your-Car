using UnityEngine;
using LaunchYourCar.World;

namespace LaunchYourCar.Vehicle
{
    [RequireComponent(typeof(CarController))]
    public class CarTriggerSensor : MonoBehaviour
    {
        private ICarInteractableReceiver _receiver;
        private Collider _collider;

        private void Awake()
        {
            _receiver = GetComponent<ICarInteractableReceiver>();
            _collider = GetComponent<Collider>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_receiver == null || other == null) return;

            WorldInteractable interactable = other.GetComponentInParent<WorldInteractable>();
            if (interactable != null)
            {
                interactable.TriggerInteraction(_receiver, _collider);
            }
        }
    }
}
