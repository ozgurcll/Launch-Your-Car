using TMPro;
using UnityEngine;

namespace LaunchYourCar.World
{
    public class DistanceSignView : MonoBehaviour
    {
        [SerializeField] private TMP_Text distanceLabel;

        private int _lastMeters = -1;

        public void SetDistance(int meters)
        {
            if (distanceLabel == null || meters == _lastMeters) return;
            _lastMeters = meters;
            distanceLabel.SetText("{0}m", meters);
        }
    }
}
