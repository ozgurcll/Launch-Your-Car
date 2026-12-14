using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LaunchYourCar.UI
{
    [RequireComponent(typeof(RectTransform))]
    public class UIButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private float pressedScale = 0.94f;
        [SerializeField] private float animSpeed = 18f;

        private Selectable _selectable;
        private Vector3 _baseScale = Vector3.one;
        private float _targetScale = 1f;
        private float _currentScale = 1f;
        private bool _animating;

        private void Awake()
        {
            _selectable = GetComponent<Selectable>();
            _baseScale = transform.localScale;
        }

        private void OnDisable()
        {
            _currentScale = 1f;
            _targetScale = 1f;
            _animating = false;
            transform.localScale = _baseScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_selectable != null && !_selectable.interactable) return;
            _targetScale = pressedScale;
            _animating = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _targetScale = 1f;
            _animating = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _targetScale = 1f;
            _animating = true;
        }

        private void Update()
        {
            if (!_animating) return;

            _currentScale = Mathf.MoveTowards(_currentScale, _targetScale, animSpeed * Time.unscaledDeltaTime);
            transform.localScale = _baseScale * _currentScale;

            if (Mathf.Approximately(_currentScale, _targetScale))
            {
                _animating = false;
            }
        }
    }
}
