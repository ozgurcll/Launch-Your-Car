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

        private bool _holding;
        private bool _fired;
        private float _elapsed;

        private void OnDisable()
        {
            ResetState();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _holding = true;
            _fired = false;
            _elapsed = 0f;
            UpdateFill(0f);
        }

        public void OnPointerUp(PointerEventData eventData) => ResetState();
        public void OnPointerExit(PointerEventData eventData) => ResetState();

        private void Update()
        {
            if (!_holding || _fired) return;

            _elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(_elapsed / holdDurationSeconds);
            UpdateFill(progress);

            if (_elapsed >= holdDurationSeconds)
            {
                _fired = true;
                _holding = false;
                UpdateFill(0f);
                Confirmed?.Invoke();
            }
        }

        private void ResetState()
        {
            _holding = false;
            _fired = false;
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
