using System.Collections.Generic;
using UnityEngine;
using LaunchYourCar.Core;
using LaunchYourCar.Data;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;

namespace LaunchYourCar.Vehicle
{
    // Hosts and caches instantiated 3D vehicle models under PlayerVehicleRoot so swapping cars never breaks scene references.
    public class VehicleVisualHost : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private VehicleCatalogSO vehicleCatalog;
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private CarVisualsController visualsController;
        [SerializeField] private BoxCollider rootCollider;
        [SerializeField] private Transform modelAnchor;

        [Header("Events")]
        [SerializeField] private RunEventsSO runEvents;
        [SerializeField] private EconomyEventsSO economyEvents;

        private readonly Dictionary<string, GameObject> _cachedModels = new Dictionary<string, GameObject>(12);
        private string _activeModelCarId;

        private void Awake()
        {
            if (visualsController == null) visualsController = GetComponent<CarVisualsController>();
            if (rootCollider == null) rootCollider = GetComponent<BoxCollider>();
            if (modelAnchor == null) modelAnchor = transform;
        }

        private void OnEnable()
        {
            if (economyEvents != null)
            {
                economyEvents.VehicleEquipped += HandleVehicleEquipped;
            }

            if (runEvents != null)
            {
                runEvents.PhaseChanged += HandlePhaseChanged;
            }
        }

        private void OnDisable()
        {
            if (economyEvents != null)
            {
                economyEvents.VehicleEquipped -= HandleVehicleEquipped;
            }

            if (runEvents != null)
            {
                runEvents.PhaseChanged -= HandlePhaseChanged;
            }
        }

        private void Start()
        {
            string carId = upgradeManager != null ? upgradeManager.SelectedCarId : "starter_truck";
            ShowVehicle(carId);
        }

        public void PreviewVehicle(string carId)
        {
            ShowVehicle(carId);
        }

        public void RestoreEquippedVehicle()
        {
            string carId = upgradeManager != null ? upgradeManager.SelectedCarId : "starter_truck";
            ShowVehicle(carId);
        }

        private void HandleVehicleEquipped(string carId)
        {
            ShowVehicle(carId);
            visualsController?.PlayGarageDropBounce();
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.Charging)
            {
                RestoreEquippedVehicle();
            }
        }

        private void ShowVehicle(string carId)
        {
            if (vehicleCatalog == null || string.IsNullOrEmpty(carId)) return;
            if (_activeModelCarId == carId && _cachedModels.ContainsKey(carId)) return;

            VehicleDefinition def = vehicleCatalog.FindById(carId);
            if (def == null || def.prefab == null) return;

            foreach (var kvp in _cachedModels)
            {
                if (kvp.Value != null) kvp.Value.SetActive(false);
            }

            if (!_cachedModels.TryGetValue(def.id, out GameObject modelGo) || modelGo == null)
            {
                modelGo = Instantiate(def.prefab, modelAnchor);
                modelGo.name = def.prefabName;
                modelGo.transform.localPosition = Vector3.zero;
                modelGo.transform.localRotation = Quaternion.identity;
                modelGo.transform.localScale = Vector3.one;

                // Copy collider bounds to the root collider and disable the child collider to prevent duplicate hits.
                BoxCollider childCol = modelGo.GetComponent<BoxCollider>();
                if (childCol != null)
                {
                    childCol.enabled = false;
                }

                _cachedModels[def.id] = modelGo;
            }

            modelGo.SetActive(true);
            _activeModelCarId = def.id;

            BoxCollider modelBox = modelGo.GetComponent<BoxCollider>();
            if (rootCollider != null && modelBox != null)
            {
                rootCollider.center = modelBox.center;
                rootCollider.size = modelBox.size;
            }

            if (visualsController != null)
            {
                visualsController.BindVehicleModel(modelGo);
                if (upgradeManager != null)
                {
                    visualsController.ApplyEquipmentVisuals(upgradeManager.CurrentStats);
                }
            }
        }
    }
}
