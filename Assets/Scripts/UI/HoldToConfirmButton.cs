using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LaunchYourCar.UI
{
    public class HoldToConfirmButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField, Min(0.05f)] private float holdDurationSeconds = 0.4f;
        [SerializeField] private Image progressFillImage;

        public event Action Confirmed;

        public bool IsHolding => _holding && !_fired;
        public float HoldProgress01 => _holding && holdDurationSeconds > 0.001f
            ? Mathf.Clamp01(_elapsed / holdDurationSeconds)
            : 0f;

        private bool _holding;
        private bool _fired;
        private int _activePointerId = int.MinValue;
        private float _elapsed;

        private void OnDisable()
        {
            ResetState();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Time.timeScale <= 0f) return;
            if (_holding && _activePointerId != eventData.pointerId) return;

            _activePointerId = eventData.pointerId;
            _holding = true;
            _fired = false;
            _elapsed = 0f;
            UpdateFill(0f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _activePointerId) ResetState();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (eventData.pointerId == _activePointerId) ResetState();
        }

        private void Update()
        {
            if (!_holding || _fired) return;

            // Cancel hold immediately if the game gets paused mid-hold (QA O-5).
            if (Time.timeScale <= 0f)
            {
                ResetState();
                return;
            }

            _elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(_elapsed / holdDurationSeconds);
            UpdateFill(progress);

            if (_elapsed >= holdDurationSeconds)
            {
                _fired = true;
                _holding = false;
                _activePointerId = int.MinValue;
                UpdateFill(0f);
                Confirmed?.Invoke();
            }
        }

        private void ResetState()
        {
            _holding = false;
            _fired = false;
            _activePointerId = int.MinValue;
            _elapsed = 0f;
            UpdateFill(0f);
        }

        private void UpdateFill(float value)
        {
            if (progressFillImage != null)
            {
                progressFillImage.fillAmount = value;
            }
        }
    }
}
