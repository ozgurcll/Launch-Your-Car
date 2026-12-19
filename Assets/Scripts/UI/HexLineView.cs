using System;
using UnityEngine;
using UnityEngine.UI;

namespace LaunchYourCar.UI
{
    // Animates PF_UI_HexLine/IMG_LineEnergy fill (0 -> 1 in 0.28s) when a parent node reaches Lv.1 (GameFeel Spec §3.7-C).
    public class HexLineView : MonoBehaviour
    {
        [SerializeField] private string childNodeId;
        [SerializeField] private Image energyFillImage;

        private bool _isFlowing;
        private float _elapsed;
        private float _duration = 0.28f;
        private Action _onComplete;
        private Color _brightColor = Color.white;
        private bool _capturedColor;

        public string ChildNodeId => childNodeId;

        private void Awake()
        {
            if (energyFillImage == null) energyFillImage = GetComponent<Image>();
            if (energyFillImage != null)
            {
                _brightColor = energyFillImage.color;
                _capturedColor = true;
            }
        }

        public void SetVisibleAndUnlocked(bool visible, bool unlocked, Color? lockedColor = null)
        {
            _isFlowing = false;
            _onComplete = null;
            gameObject.SetActive(visible);
            if (!visible || energyFillImage == null) return;

            bool isChildLayer = energyFillImage.transform != transform;
            if (isChildLayer)
            {
                energyFillImage.gameObject.SetActive(unlocked);
                energyFillImage.fillAmount = unlocked ? 1f : 0f;
            }
            else
            {
                if (!_capturedColor)
                {
                    _brightColor = energyFillImage.color;
                    _capturedColor = true;
                }
                energyFillImage.color = unlocked
                    ? _brightColor
                    : (lockedColor ?? LaunchYourCar.Data.UIPaletteTheme.Standard.hexLineLocked);
            }
        }

        public void SetUnlockedImmediate(bool unlocked)
        {
            SetVisibleAndUnlocked(true, unlocked);
        }

        public void PlayEnergyFlow(float durationSec, Action onComplete = null)
        {
            gameObject.SetActive(true);
            if (energyFillImage == null)
            {
                onComplete?.Invoke();
                return;
            }

            if (!_capturedColor)
            {
                _brightColor = energyFillImage.color;
                _capturedColor = true;
            }

            bool isChildLayer = energyFillImage.transform != transform;
            if (isChildLayer)
            {
                energyFillImage.gameObject.SetActive(true);
                energyFillImage.fillAmount = 0f;
            }
            else if (energyFillImage.sprite != null)
            {
                energyFillImage.type = Image.Type.Filled;
                energyFillImage.fillMethod = Image.FillMethod.Horizontal;
                energyFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
                energyFillImage.fillAmount = 0f;
                energyFillImage.color = _brightColor;
            }
            else
            {
                // Fallback when Line_* uses a solid Image without a sprite: scale X from 0 -> 1 smoothly.
                energyFillImage.color = _brightColor;
                transform.localScale = new Vector3(0f, 1f, 1f);
            }

            _duration = Mathf.Max(0.06f, durationSec);
            _elapsed = 0f;
            _onComplete = onComplete;
            _isFlowing = true;
        }

        private void OnDisable()
        {
            if (_isFlowing && energyFillImage != null)
            {
                energyFillImage.fillAmount = 1f;
                transform.localScale = Vector3.one;
            }
            _isFlowing = false;
            _onComplete = null;
        }

        private void Update()
        {
            if (!_isFlowing || energyFillImage == null) return;

            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            // Smooth ease-out energy surge
            float eased = 1f - (1f - t) * (1f - t);

            if (energyFillImage.sprite != null || energyFillImage.transform != transform)
            {
                energyFillImage.fillAmount = eased;
            }
            else
            {
                transform.localScale = new Vector3(eased, 1f, 1f);
            }

            if (t >= 1f)
            {
                energyFillImage.fillAmount = 1f;
                transform.localScale = Vector3.one;
                _isFlowing = false;
                Action cb = _onComplete;
                _onComplete = null;
                cb?.Invoke();
            }
        }
    }
}
