using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace LaunchYourCar.UI
{
    public class SkillTreeMapPanZoom : MonoBehaviour, IDragHandler, IScrollHandler
    {
        [SerializeField] private RectTransform mapContent;
        [SerializeField] private float minZoom = 0.55f;
        [SerializeField] private float maxZoom = 1.45f;
        [SerializeField] private float panLimitX = 950f;
        [SerializeField] private float panLimitY = 950f;
        [SerializeField] private float scrollZoomSpeed = 0.12f;

        private float _currentZoom = 0.85f;
        private float _lastPinchDist;

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
        }

        private void OnDisable()
        {
            EnhancedTouchSupport.Disable();
            _lastPinchDist = 0f;
        }

        public void CenterMap()
        {
            if (mapContent == null) return;
            _currentZoom = 0.85f;
            mapContent.anchoredPosition = Vector2.zero;
            mapContent.localScale = new Vector3(_currentZoom, _currentZoom, 1f);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (mapContent == null) return;
            if (Touch.activeTouches.Count >= 2) return;

            Vector2 pos = mapContent.anchoredPosition + eventData.delta;
            pos.x = Mathf.Clamp(pos.x, -panLimitX, panLimitX);
            pos.y = Mathf.Clamp(pos.y, -panLimitY, panLimitY);
            mapContent.anchoredPosition = pos;
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (mapContent == null) return;
            float delta = eventData.scrollDelta.y * scrollZoomSpeed;
            ApplyZoom(_currentZoom + delta);
        }

        private void Update()
        {
            if (mapContent == null) return;

            var touches = Touch.activeTouches;
            if (touches.Count == 2)
            {
                float dist = Vector2.Distance(touches[0].screenPosition, touches[1].screenPosition);
                if (_lastPinchDist > 1f)
                {
                    float delta = (dist - _lastPinchDist) * 0.0025f;
                    ApplyZoom(_currentZoom + delta);
                }
                _lastPinchDist = dist;
            }
            else
            {
                _lastPinchDist = 0f;
            }
        }

        private void ApplyZoom(float nextZoom)
        {
            _currentZoom = Mathf.Clamp(nextZoom, minZoom, maxZoom);
            mapContent.localScale = new Vector3(_currentZoom, _currentZoom, 1f);
        }
    }
}
