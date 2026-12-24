using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.EnhancedTouch;
using LaunchYourCar.Data;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace LaunchYourCar.UI
{
    public class SkillTreeMapPanZoom : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
    {
        [SerializeField] private RectTransform mapContent;
        [SerializeField] private GameFeelConfigSO feelConfig;
        [SerializeField] private float minZoom = 0.65f;
        [SerializeField] private float maxZoom = 1.45f;
        [SerializeField] private float panLimitX = 950f;
        [SerializeField] private float panLimitY = 950f;
        [SerializeField] private float rubberBandMargin = 140f;
        [SerializeField] private float scrollZoomSpeed = 0.12f;
        [SerializeField] private float framePadding = 48f;

        private float _currentZoom = 0.85f;
        private float _lastPinchDist;

        // Drag inertia & elastic rubber-band state (GameFeel Spec §3.7-A).
        private bool _isDragging;
        private Vector2 _velocity;
        private float _inertiaTimer;

        // Smooth camera focus tween state (auto-focus on open & Rebirth lock-break).
        private bool _isFocusing;
        private Vector2 _focusStartPos;
        private Vector2 _focusTargetPos;
        private float _focusElapsed;
        private float _focusDuration = 0.28f;

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
            if (feelConfig != null)
            {
                minZoom = feelConfig.SkillTreeJuice.minZoom;
                maxZoom = feelConfig.SkillTreeJuice.maxZoom;
            }
        }

        private void OnDisable()
        {
            EnhancedTouchSupport.Disable();
            _lastPinchDist = 0f;
            _isDragging = false;
            _velocity = Vector2.zero;
            _inertiaTimer = 0f;
            _isFocusing = false;
        }

        public void CenterMap(bool instant = false)
        {
            if (mapContent == null) return;
            _currentZoom = Mathf.Clamp(0.85f, minZoom, maxZoom);
            mapContent.localScale = new Vector3(_currentZoom, _currentZoom, 1f);
            _velocity = Vector2.zero;
            _inertiaTimer = 0f;

            if (instant)
            {
                _isFocusing = false;
                mapContent.anchoredPosition = Vector2.zero;
            }
            else
            {
                float dur = feelConfig != null ? feelConfig.SkillTreeJuice.openFocusDurationSec : 0.28f;
                FocusOnAnchoredPosition(Vector2.zero, dur);
            }
        }

        // Fits a MapContent-space area inside the viewport (never above authored size) and glides to its center.
        public void FrameArea(Rect area)
        {
            if (mapContent == null) return;
            float dur = feelConfig != null ? feelConfig.SkillTreeJuice.openFocusDurationSec : 0.28f;

            Vector2 viewSize = ((RectTransform)transform).rect.size - Vector2.one * (framePadding * 2f);
            float fit = Mathf.Min(viewSize.x / Mathf.Max(1f, area.width), viewSize.y / Mathf.Max(1f, area.height));
            ApplyZoom(Mathf.Min(fit, 1f));
            FocusOnAnchoredPosition(-area.center * _currentZoom, dur);
        }

        public void FocusOnNode(RectTransform nodeRect, float durationSec = -1f)
        {
            if (mapContent == null || nodeRect == null) return;
            float dur = durationSec > 0f
                ? durationSec
                : (feelConfig != null ? feelConfig.SkillTreeJuice.openFocusDurationSec : 0.28f);

            // Convert node local position inside MapContent to target MapContent anchoredPosition.
            Vector2 targetPos = -nodeRect.anchoredPosition * _currentZoom;
            targetPos.x = Mathf.Clamp(targetPos.x, -panLimitX, panLimitX);
            targetPos.y = Mathf.Clamp(targetPos.y, -panLimitY, panLimitY);
            FocusOnAnchoredPosition(targetPos, dur);
        }

        private void FocusOnAnchoredPosition(Vector2 targetPos, float durationSec)
        {
            _isDragging = false;
            _velocity = Vector2.zero;
            _inertiaTimer = 0f;
            _focusStartPos = mapContent.anchoredPosition;
            _focusTargetPos = targetPos;
            _focusElapsed = 0f;
            _focusDuration = Mathf.Max(0.05f, durationSec);
            _isFocusing = true;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _isDragging = true;
            _isFocusing = false;
            _velocity = Vector2.zero;
            _inertiaTimer = 0f;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (mapContent == null) return;
            if (Touch.activeTouches.Count >= 2) return;

            Vector2 pos = mapContent.anchoredPosition;
            Vector2 delta = eventData.delta;

            // Elastic rubber-band resistance beyond pan limits (GameFeel Spec §3.7-A).
            if (Mathf.Abs(pos.x) > panLimitX) delta.x *= 0.35f;
            if (Mathf.Abs(pos.y) > panLimitY) delta.y *= 0.35f;

            pos += delta;
            pos.x = Mathf.Clamp(pos.x, -(panLimitX + rubberBandMargin), panLimitX + rubberBandMargin);
            pos.y = Mathf.Clamp(pos.y, -(panLimitY + rubberBandMargin), panLimitY + rubberBandMargin);
            mapContent.anchoredPosition = pos;

            float dt = Mathf.Max(0.004f, Time.unscaledDeltaTime);
            _velocity = Vector2.Lerp(_velocity, delta / dt, 0.55f);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            _isDragging = false;
            _inertiaTimer = feelConfig != null ? feelConfig.SkillTreeJuice.panInertiaSec : 0.22f;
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
            float dt = Time.unscaledDeltaTime;

            // Pinch zoom
            var touches = Touch.activeTouches;
            if (touches.Count == 2)
            {
                _isDragging = false;
                _isFocusing = false;
                _velocity = Vector2.zero;
                float dist = Vector2.Distance(touches[0].screenPosition, touches[1].screenPosition);
                if (_lastPinchDist > 1f)
                {
                    float delta = (dist - _lastPinchDist) * 0.0025f;
                    ApplyZoom(_currentZoom + delta);
                }
                _lastPinchDist = dist;
                return;
            }
            _lastPinchDist = 0f;

            // Smooth camera focus
            if (_isFocusing)
            {
                _focusElapsed += dt;
                float t = Mathf.Clamp01(_focusElapsed / _focusDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f); // EaseOutCubic
                mapContent.anchoredPosition = Vector2.LerpUnclamped(_focusStartPos, _focusTargetPos, eased);
                if (t >= 1f)
                {
                    mapContent.anchoredPosition = _focusTargetPos;
                    _isFocusing = false;
                }
                return;
            }

            if (_isDragging) return;

            Vector2 pos = mapContent.anchoredPosition;
            bool dirty = false;

            // 0.22s glide inertia after drag release
            if (_inertiaTimer > 0f && _velocity.sqrMagnitude > 1f)
            {
                float maxInertia = feelConfig != null ? feelConfig.SkillTreeJuice.panInertiaSec : 0.22f;
                _inertiaTimer = Mathf.Max(0f, _inertiaTimer - dt);
                float damp = _inertiaTimer / Mathf.Max(0.01f, maxInertia);
                pos += _velocity * (damp * dt);
                dirty = true;
            }
            else
            {
                _velocity = Vector2.zero;
            }

            // Elastic rubber-band snap back inside pan limits
            Vector2 clamped = new Vector2(
                Mathf.Clamp(pos.x, -panLimitX, panLimitX),
                Mathf.Clamp(pos.y, -panLimitY, panLimitY));
            if ((pos - clamped).sqrMagnitude > 0.25f)
            {
                float snap = 1f - Mathf.Exp(-14f * dt);
                pos = Vector2.Lerp(pos, clamped, snap);
                _velocity *= 0.8f;
                dirty = true;
            }
            else if (dirty)
            {
                pos = clamped;
            }

            if (dirty)
            {
                mapContent.anchoredPosition = pos;
            }
        }

        private void ApplyZoom(float nextZoom)
        {
            _currentZoom = Mathf.Clamp(nextZoom, minZoom, maxZoom);
            mapContent.localScale = new Vector3(_currentZoom, _currentZoom, 1f);
        }
    }
}
