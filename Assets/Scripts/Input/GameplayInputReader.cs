using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace LaunchYourCar.Input
{
    public class GameplayInputReader : MonoBehaviour
    {
        [Header("Resolution-Normalized Touch / Drag Tuning (QA Y-8)")]
        [SerializeField, Range(0.05f, 0.5f)] private float dragWidthRatioForFullSteer = 0.16f;
        [SerializeField, Range(0.03f, 0.25f)] private float swipeUpHeightRatio = 0.06f;
        [SerializeField, Range(0.5f, 4f)] private float swipeUpVerticalRatio = 1.5f;

        [Header("Double-Tap Nitro Guard")]
        [SerializeField, Min(0.05f)] private float doubleTapMaxInterval = 0.30f;
        [SerializeField, Range(0.03f, 0.25f)] private float doubleTapMaxDistanceWidthRatio = 0.14f;
        [SerializeField, Min(0.05f)] private float maxTapHoldDuration = 0.22f;

        [Header("Optional Charge Raycast")]
        [SerializeField] private bool requireCarHitForCharge;
        [SerializeField] private LayerMask carRaycastMask = ~0;

        public bool IsHolding { get; private set; }
        public float SteerInput { get; private set; }
        public event Action NitroGestureTriggered;

        private bool _pointerActive;
        private int _activeTouchId = -1;
        private Vector2 _pointerStartPos;
        private Vector2 _lastPointerPos;
        private float _pointerPressTime;
        private float _pointerMaxMoveSqr;
        private bool _swipeUpConsumedThisPress;

        private float _lastTapReleaseTime = -10f;
        private Vector2 _lastTapPos;
        private UnityEngine.Camera _mainCamera;

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
        }

        private void OnDisable()
        {
            EnhancedTouchSupport.Disable();
            ResetPointerState();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) ResetPointerState();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ResetPointerState();
        }

        private void Update()
        {
            float keyboardSteer = ReadKeyboardSteer();
            bool keyboardHold = ReadKeyboardHold();
            CheckKeyboardNitro();

            bool touchProcessed = ProcessTouchInput();
            if (!touchProcessed)
            {
                ProcessMousePointerInput();
            }

            if (Mathf.Abs(keyboardSteer) > 0.01f)
            {
                SteerInput = keyboardSteer;
            }
            else if (!_pointerActive)
            {
                SteerInput = 0f;
            }

            if (keyboardHold)
            {
                IsHolding = true;
            }
            else if (!_pointerActive)
            {
                IsHolding = false;
            }
        }

        private bool ProcessTouchInput()
        {
            var touches = Touch.activeTouches;
            if (touches.Count == 0)
            {
                if (_activeTouchId != -1)
                {
                    ResetPointerState();
                }
                return false;
            }

            Touch? tracked = null;
            for (int i = 0; i < touches.Count; i++)
            {
                if (_activeTouchId == -1 || touches[i].touchId == _activeTouchId)
                {
                    tracked = touches[i];
                    break;
                }
            }

            if (!tracked.HasValue) return false;

            Touch t = tracked.Value;
            switch (t.phase)
            {
                case UnityEngine.InputSystem.TouchPhase.Began:
                    _activeTouchId = t.touchId;
                    BeginPointer(t.screenPosition, t.touchId);
                    break;

                case UnityEngine.InputSystem.TouchPhase.Moved:
                case UnityEngine.InputSystem.TouchPhase.Stationary:
                    ContinuePointer(t.screenPosition);
                    break;

                case UnityEngine.InputSystem.TouchPhase.Ended:
                case UnityEngine.InputSystem.TouchPhase.Canceled:
                    EndPointer(t.screenPosition, t.phase == UnityEngine.InputSystem.TouchPhase.Ended);
                    break;
            }

            return true;
        }

        private void ProcessMousePointerInput()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 pos = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                BeginPointer(pos, -1);
            }
            else if (mouse.leftButton.isPressed && _pointerActive)
            {
                ContinuePointer(pos);
            }
            else if (mouse.leftButton.wasReleasedThisFrame)
            {
                EndPointer(pos, true);
            }
        }

        private void BeginPointer(Vector2 screenPos, int pointerId)
        {
            if (IsPointerOverUI(pointerId))
            {
                _pointerActive = false;
                IsHolding = false;
                SteerInput = 0f;
                return;
            }

            _pointerActive = true;
            _pointerStartPos = screenPos;
            _lastPointerPos = screenPos;
            _pointerPressTime = Time.unscaledTime;
            _pointerMaxMoveSqr = 0f;
            _swipeUpConsumedThisPress = false;
            SteerInput = 0f;

            IsHolding = !requireCarHitForCharge || HitCar(screenPos);
        }

        private void ContinuePointer(Vector2 screenPos)
        {
            if (!_pointerActive) return;

            Vector2 totalDelta = screenPos - _pointerStartPos;
            float sqrMag = totalDelta.sqrMagnitude;
            if (sqrMag > _pointerMaxMoveSqr) _pointerMaxMoveSqr = sqrMag;

            float deltaX = screenPos.x - _lastPointerPos.x;
            _lastPointerPos = screenPos;

            float dragFullPx = Mathf.Max(40f, Screen.width * dragWidthRatioForFullSteer);
            float swipeUpPx = Mathf.Max(36f, Screen.height * swipeUpHeightRatio);

            float normalizedOffset = Mathf.Clamp(totalDelta.x / dragFullPx, -1f, 1f);
            float normalizedStep = Mathf.Clamp(deltaX / (dragFullPx * 0.25f), -1f, 1f);
            SteerInput = Mathf.Clamp(normalizedOffset * 0.75f + normalizedStep * 0.25f, -1f, 1f);

            if (!_swipeUpConsumedThisPress &&
                totalDelta.y >= swipeUpPx &&
                totalDelta.y >= Mathf.Abs(totalDelta.x) * swipeUpVerticalRatio)
            {
                _swipeUpConsumedThisPress = true;
                NitroGestureTriggered?.Invoke();
            }
        }

        private void EndPointer(Vector2 screenPos, bool completedNormally)
        {
            if (_pointerActive && completedNormally)
            {
                float now = Time.unscaledTime;
                float holdDur = now - _pointerPressTime;
                float maxDistPx = Mathf.Max(32f, Screen.width * doubleTapMaxDistanceWidthRatio);
                float maxDistSqr = maxDistPx * maxDistPx;

                // Only count brief, stationary taps in the same screen area so left/right steering never misfires nitro (QA Y-8 / E-04).
                bool wasShortTap = holdDur <= maxTapHoldDuration && _pointerMaxMoveSqr <= maxDistSqr * 0.25f;
                if (wasShortTap)
                {
                    bool closeInTime = (now - _lastTapReleaseTime) <= doubleTapMaxInterval;
                    bool closeInSpace = (screenPos - _lastTapPos).sqrMagnitude <= maxDistSqr;
                    if (closeInTime && closeInSpace)
                    {
                        _lastTapReleaseTime = -10f;
                        NitroGestureTriggered?.Invoke();
                    }
                    else
                    {
                        _lastTapReleaseTime = now;
                        _lastTapPos = screenPos;
                    }
                }
            }

            ResetPointerState();
        }

        private void ResetPointerState()
        {
            _pointerActive = false;
            _activeTouchId = -1;
            _swipeUpConsumedThisPress = false;
            IsHolding = false;
            SteerInput = 0f;
        }

        private static bool IsPointerOverUI(int pointerId)
        {
            EventSystem es = EventSystem.current;
            if (es == null) return false;
            return pointerId >= 0 ? es.IsPointerOverGameObject(pointerId) : es.IsPointerOverGameObject();
        }

        private bool HitCar(Vector2 screenPos)
        {
            if (_mainCamera == null) _mainCamera = UnityEngine.Camera.main;
            if (_mainCamera == null) return true;

            Ray ray = _mainCamera.ScreenPointToRay(screenPos);
            return Physics.Raycast(ray, 100f, carRaycastMask);
        }

        private static float ReadKeyboardSteer()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return 0f;

            float steer = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 1f;
            return steer;
        }

        private static bool ReadKeyboardHold()
        {
            Keyboard kb = Keyboard.current;
            return kb != null && kb.spaceKey.isPressed;
        }

        private void CheckKeyboardNitro()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.wKey.wasPressedThisFrame ||
                kb.upArrowKey.wasPressedThisFrame ||
                kb.leftShiftKey.wasPressedThisFrame)
            {
                NitroGestureTriggered?.Invoke();
            }
        }
    }
}
