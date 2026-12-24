using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using LaunchYourCar.Data;

namespace LaunchYourCar.UI
{
    public class HexNodeView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private string nodeId;
        [SerializeField] private Button button;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private GameObject frameMax;
        [SerializeField] private GameObject frameSelected;
        [SerializeField] private GameObject alertBadge;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private GameObject prestigeGatePill;
        [SerializeField] private TMP_Text gateText;

        [Header("Juice VFX Layers (GameFeel Spec §3.7)")]
        [SerializeField] private Image pulseGlowImage;
        [SerializeField] private RectTransform burstStarburstRect;
        [SerializeField] private GameObject maxShineRoot;
        [SerializeField] private RectTransform maxShineBarRect;

        private Action<string> _onClicked;
        private Color _originalBgColor = Color.white;
        private bool _capturedColor;
        private RectTransform _rectTransform;
        private RectTransform _alertRect;
        private Vector2 _alertRestPos;
        private RectTransform _lockRect;
        private RectTransform _gatePillRect;
        private Image _burstStarburstImage;

        // Live state flags
        private bool _isSelected;
        private bool _isMaxed;
        private bool _isAffordable;
        private bool _isPressed;
        private SkillBranch _branch;

        // Animation timers (all unscaledDeltaTime, zero GC)
        private float _selectedScale = 1.08f;
        private float _pressScale = 0.90f;
        private float _openDelayTimer;
        private float _openAnimTimer;
        private bool _isOpening;

        private float _popTimer;
        private float _popDuration = 0.18f;
        private float _popStartScale = 1.28f;
        private bool _popFromZero;

        private float _burstTimer;
        private float _rattleTimer;
        private float _rattleDuration = 0.22f;
        private float _rattleDeg = 8f;

        private float _badgeHopClock;
        private float _shineClock;
        private float _pulseClock;

        public string NodeId => nodeId;
        public SkillBranch Branch => _branch;
        public RectTransform RectTransform => _rectTransform != null ? _rectTransform : (RectTransform)transform;

        // Null while the node only carries the padlock placeholder (IMG_Icon switched off in the prefab).
        public Sprite IconSprite
        {
            get
            {
                Transform icon = transform.Find("IMG_Icon");
                if (icon == null || !icon.gameObject.activeSelf) return null;
                Image iconImg = icon.GetComponent<Image>();
                return iconImg != null ? iconImg.sprite : null;
            }
        }

        private void Awake()
        {
            _rectTransform = transform as RectTransform;
            if (button == null) button = GetComponent<Button>();
            if (backgroundImage == null) backgroundImage = GetComponent<Image>();
            if (backgroundImage != null)
            {
                _originalBgColor = backgroundImage.color;
                _capturedColor = true;
            }
            if (alertBadge != null)
            {
                _alertRect = alertBadge.transform as RectTransform;
                if (_alertRect != null) _alertRestPos = _alertRect.anchoredPosition;
            }
            if (lockIcon != null) _lockRect = lockIcon.transform as RectTransform;
            if (prestigeGatePill != null) _gatePillRect = prestigeGatePill.transform as RectTransform;
            if (burstStarburstRect != null) _burstStarburstImage = burstStarburstRect.GetComponent<Image>();
        }

        private void OnEnable()
        {
            if (button != null) button.onClick.AddListener(HandleClick);
            _isPressed = false;
            _pulseClock = UnityEngine.Random.Range(0f, 3.14f);
            _badgeHopClock = UnityEngine.Random.Range(0f, 1.5f);
            _shineClock = UnityEngine.Random.Range(0f, 2.0f);
        }

        private void OnDisable()
        {
            if (button != null) button.onClick.RemoveListener(HandleClick);
            _isPressed = false;
            _isOpening = false;
            _popTimer = 0f;
            _rattleTimer = 0f;
            _burstTimer = 0f;
            transform.localScale = Vector3.one;
            if (_lockRect != null) _lockRect.localRotation = Quaternion.identity;
            if (_alertRect != null) _alertRect.anchoredPosition = _alertRestPos;
            if (burstStarburstRect != null) burstStarburstRect.gameObject.SetActive(false);
        }

        public void Bind(string id, Action<string> onClicked)
        {
            nodeId = id;
            _onClicked = onClicked;
        }

        public void ConfigureJuice(SkillTreeJuiceSettings juice)
        {
            _selectedScale = juice.selectedNodeScale > 0.5f ? juice.selectedNodeScale : 1.08f;
            _pressScale = juice.buyPressScale > 0.5f ? juice.buyPressScale : 0.90f;
        }

        public void Refresh(
            SkillNodeDefinition def,
            int level,
            SkillNodeState state,
            bool canAfford,
            bool isSelected,
            Color? lockedColor = null)
        {
            if (def == null) return;
            _branch = def.branch;
            _isSelected = isSelected;

            if (levelText != null)
            {
                levelText.SetText("{0}/{1}", level, def.maxLevel);
            }

            _isMaxed = state == SkillNodeState.Maxed;
            bool isPrestigeLocked = state == SkillNodeState.PrestigeLocked;
            bool isParentLocked = state == SkillNodeState.ParentLocked;
            bool isLocked = isPrestigeLocked || isParentLocked;
            _isAffordable = !_isMaxed && !isLocked && canAfford;

            if (frameMax != null) frameMax.SetActive(_isMaxed);
            if (frameSelected != null) frameSelected.SetActive(isSelected);
            if (alertBadge != null) alertBadge.SetActive(_isAffordable);
            if (lockIcon != null) lockIcon.SetActive(isLocked);
            if (pulseGlowImage != null) pulseGlowImage.gameObject.SetActive(_isAffordable);
            if (maxShineRoot != null) maxShineRoot.SetActive(_isMaxed);

            if (prestigeGatePill != null)
            {
                prestigeGatePill.SetActive(isPrestigeLocked);
                if (isPrestigeLocked && gateText != null)
                {
                    gateText.SetText(Localization.Get("Rebirth {0}"), def.minPrestige);
                }
            }

            if (backgroundImage != null && _capturedColor)
            {
                backgroundImage.color = isLocked
                    ? (lockedColor ?? UIPaletteTheme.Standard.hexNodeLocked)
                    : _originalBgColor;
            }
        }

        public void PlayOpenPopIn(float delaySec)
        {
            _openDelayTimer = Mathf.Max(0f, delaySec);
            _openAnimTimer = 0.22f;
            _isOpening = true;
            transform.localScale = Vector3.zero;
        }

        public void PlayBuyPop(bool showStarburst, float popScale = 1.28f, float durationSec = 0.18f)
        {
            _isOpening = false;
            _popFromZero = false;
            _popStartScale = popScale;
            _popDuration = Mathf.Max(0.06f, durationSec);
            _popTimer = _popDuration;

            if (showStarburst && burstStarburstRect != null)
            {
                burstStarburstRect.gameObject.SetActive(true);
                burstStarburstRect.localScale = Vector3.one * 0.6f;
                _burstTimer = 0.45f;
            }
        }

        // Progressive tree sprout: grows from 0 -> overshoot -> restScale when parent reaches Lv.1.
        public void PlaySproutReveal(float durationSec = 0.28f)
        {
            _isOpening = false;
            _popFromZero = true;
            _popDuration = Mathf.Max(0.08f, durationSec);
            _popTimer = _popDuration;
            transform.localScale = Vector3.zero;

            if (burstStarburstRect != null)
            {
                burstStarburstRect.gameObject.SetActive(true);
                burstStarburstRect.localScale = Vector3.one * 0.65f;
                _burstTimer = 0.45f;
            }
        }

        public void PlayWakePop(float popScale = 1.15f)
        {
            PlayBuyPop(showStarburst: true, popScale: popScale, durationSec: 0.22f);
        }

        public void PlayLockRattle(float deg = 8f, float durationSec = 0.22f)
        {
            _rattleDeg = deg;
            _rattleDuration = Mathf.Max(0.08f, durationSec);
            _rattleTimer = _rattleDuration;
        }

        public void PlayLockBreak()
        {
            PlayLockRattle(14f, 0.30f);
            PlayBuyPop(showStarburst: true, popScale: 1.32f, durationSec: 0.26f);
        }

        public void OnPointerDown(PointerEventData eventData) => _isPressed = true;
        public void OnPointerUp(PointerEventData eventData) => _isPressed = false;
        public void OnPointerExit(PointerEventData eventData) => _isPressed = false;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float restScale = _isSelected ? _selectedScale : 1f;

            // 1. Scale animation priority: Opening Stagger > Buy/Wake Pop > Press Squash > Rest/Selected
            if (_isOpening)
            {
                if (_openDelayTimer > 0f)
                {
                    _openDelayTimer -= dt;
                }
                else
                {
                    _openAnimTimer = Mathf.Max(0f, _openAnimTimer - dt);
                    float t = 1f - (_openAnimTimer / 0.22f);
                    float s = Mathf.LerpUnclamped(0f, restScale, EaseOutBack(t));
                    transform.localScale = new Vector3(s, s, 1f);
                    if (_openAnimTimer <= 0f)
                    {
                        _isOpening = false;
                        transform.localScale = new Vector3(restScale, restScale, 1f);
                    }
                }
            }
            else if (_popTimer > 0f)
            {
                _popTimer = Mathf.Max(0f, _popTimer - dt);
                float t = 1f - (_popTimer / _popDuration);
                float s = _popFromZero
                    ? Mathf.LerpUnclamped(0f, restScale, EaseOutBack(t))
                    : Mathf.LerpUnclamped(_popStartScale, restScale, EaseOutBack(t));
                transform.localScale = new Vector3(s, s, 1f);
                if (_popTimer <= 0f)
                {
                    _popFromZero = false;
                    transform.localScale = new Vector3(restScale, restScale, 1f);
                }
            }
            else
            {
                float targetScale = _isPressed ? restScale * _pressScale : restScale;
                float cur = transform.localScale.x;
                if (!Mathf.Approximately(cur, targetScale))
                {
                    float next = Mathf.Lerp(cur, targetScale, 1f - Mathf.Exp(-18f * dt));
                    if (Mathf.Abs(next - targetScale) < 0.002f) next = targetScale;
                    transform.localScale = new Vector3(next, next, 1f);
                }
            }

            // 2. Affordable breathing pulse + 2.5s Alert Badge mini hop (§3.7-B)
            if (_isAffordable)
            {
                _pulseClock += dt;
                if (pulseGlowImage != null)
                {
                    Color c = pulseGlowImage.color;
                    c.a = 0.28f + 0.38f * (0.5f + 0.5f * Mathf.Sin(_pulseClock * 3.0f));
                    pulseGlowImage.color = c;
                }

                if (_alertRect != null)
                {
                    _badgeHopClock = (_badgeHopClock + dt) % 2.5f;
                    float hopY = _badgeHopClock < 0.28f
                        ? Mathf.Sin((_badgeHopClock / 0.28f) * Mathf.PI) * 9f
                        : 0f;
                    _alertRect.anchoredPosition = _alertRestPos + new Vector2(0f, hopY);
                }
            }

            // 3. MAX diagonal shine sweep every 4.0s (§3.7-B)
            if (_isMaxed && maxShineBarRect != null)
            {
                _shineClock = (_shineClock + dt) % 4.0f;
                if (_shineClock < 0.55f)
                {
                    float t = _shineClock / 0.55f;
                    float x = Mathf.Lerp(-125f, 125f, t);
                    maxShineBarRect.anchoredPosition = new Vector2(x, 0f);
                }
                else
                {
                    maxShineBarRect.anchoredPosition = new Vector2(-140f, 0f);
                }
            }

            // 4. Starburst burst pop fade
            if (_burstTimer > 0f && burstStarburstRect != null)
            {
                _burstTimer = Mathf.Max(0f, _burstTimer - dt);
                float t = 1f - (_burstTimer / 0.45f);
                float s = Mathf.Lerp(0.75f, 1.35f, t);
                burstStarburstRect.localScale = new Vector3(s, s, 1f);
                burstStarburstRect.Rotate(0f, 0f, -120f * dt);
                if (_burstStarburstImage != null)
                {
                    Color c = _burstStarburstImage.color;
                    c.a = 1f - t;
                    _burstStarburstImage.color = c;
                }
                if (_burstTimer <= 0f)
                {
                    burstStarburstRect.gameObject.SetActive(false);
                }
            }

            // 5. Prestige lock rattle ±8° + purple pill pulse (§3.7-B)
            if (_rattleTimer > 0f)
            {
                _rattleTimer = Mathf.Max(0f, _rattleTimer - dt);
                float t = 1f - (_rattleTimer / _rattleDuration);
                float damper = 1f - t;
                float angle = Mathf.Sin(t * Mathf.PI * 6f) * _rattleDeg * damper;
                if (_lockRect != null) _lockRect.localRotation = Quaternion.Euler(0f, 0f, angle);
                if (_gatePillRect != null)
                {
                    float pillScale = 1f + Mathf.Sin(t * Mathf.PI) * 0.14f;
                    _gatePillRect.localScale = new Vector3(pillScale, pillScale, 1f);
                }
                if (_rattleTimer <= 0f)
                {
                    if (_lockRect != null) _lockRect.localRotation = Quaternion.identity;
                    if (_gatePillRect != null) _gatePillRect.localScale = Vector3.one;
                }
            }
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float x = Mathf.Clamp01(t) - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        private void HandleClick()
        {
            _onClicked?.Invoke(nodeId);
        }
    }
}
