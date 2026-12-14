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
        [Header("Touch / Drag Tuning")]
        [SerializeField, Min(10f)] private float dragPixelsForFullSteer = 140f;
        [SerializeField, Min(0.05f)] private float doubleTapMaxInterval = 0.30f;
        [SerializeField, Min(20f)] private float swipeUpMinPixels = 90f;
        [SerializeField, Range(0.5f, 4f)] private float swipeUpVerticalRatio = 1.5f;

        [Header("Optional Charge Raycast")]
        [SerializeField] private bool requireCarHitForCharge;
        [SerializeField] private LayerMask carRaycastMask = ~0;

        public bool IsHolding { get; private set; }
        public float SteerInput { get; private set; }
        public event Action NitroGestureTriggered;

        private bool _pointerActive;
        private bool _pointerStartedOverUI;
        private int _activeTouchId = -1;
        private Vector2 _pointerStartPos;
        private Vector2 _lastPointerPos;
        private bool _swipeUpConsumedThisPress;
        private float _lastTapTime = -10f;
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
                    EndPointer();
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
                EndPointer();
            }
        }

        private void BeginPointer(Vector2 screenPos, int pointerId)
        {
            _pointerStartedOverUI = IsPointerOverUI(pointerId);
            if (_pointerStartedOverUI)
            {
                _pointerActive = false;
                IsHolding = false;
                SteerInput = 0f;
                return;
            }

            _pointerActive = true;
            _pointerStartPos = screenPos;
            _lastPointerPos = screenPos;
            _swipeUpConsumedThisPress = false;
            SteerInput = 0f;

            IsHolding = !requireCarHitForCharge || HitCar(screenPos);

            float now = Time.unscaledTime;
            if (now - _lastTapTime <= doubleTapMaxInterval)
            {
                _lastTapTime = -10f;
                NitroGestureTriggered?.Invoke();
            }
            else
            {
                _lastTapTime = now;
            }
        }

        private void ContinuePointer(Vector2 screenPos)
        {
            if (!_pointerActive) return;

            Vector2 totalDelta = screenPos - _pointerStartPos;
            float deltaX = screenPos.x - _lastPointerPos.x;
            _lastPointerPos = screenPos;

            // Blend direct offset from press anchor with active drag movement for responsive one-handed steering.
            float normalizedOffset = Mathf.Clamp(totalDelta.x / dragPixelsForFullSteer, -1f, 1f);
            float normalizedStep = Mathf.Clamp(deltaX / (dragPixelsForFullSteer * 0.25f), -1f, 1f);
            SteerInput = Mathf.Clamp(normalizedOffset * 0.75f + normalizedStep * 0.25f, -1f, 1f);

            if (!_swipeUpConsumedThisPress &&
                totalDelta.y >= swipeUpMinPixels &&
                totalDelta.y >= Mathf.Abs(totalDelta.x) * swipeUpVerticalRatio)
            {
                _swipeUpConsumedThisPress = true;
                NitroGestureTriggered?.Invoke();
            }
        }

        private void EndPointer()
        {
            ResetPointerState();
        }

        private void ResetPointerState()
        {
            _pointerActive = false;
            _pointerStartedOverUI = false;
            _activeTouchId = -1;
            _swipeUpConsumedThisPress = false;
            IsHolding = false;
            SteerInput = 0f;
        }

        private bool IsPointerOverUI(int pointerId)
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
