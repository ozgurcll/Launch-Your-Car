using UnityEngine;

namespace LaunchYourCar.World
{
    public class FollowZTarget : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float zOffset;

        private Vector3 _initialPosition;

        private void Awake()
        {
            _initialPosition = transform.position;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            transform.position = new Vector3(_initialPosition.x, _initialPosition.y, target.position.z + zOffset);
        }
    }
}
