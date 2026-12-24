using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LaunchYourCar.Data;

namespace LaunchYourCar.UI
{
    public class PrestigePerkCardView : MonoBehaviour
    {
        [SerializeField] private string perkId;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descText;
        [SerializeField] private Button buyButton;
        [SerializeField] private TMP_Text costPPText;
        [SerializeField] private Image cosmicWaveImage;

        private Action<string> _onBuyClicked;
        private float _waveTimer;
        private float _popTimer;

        public string PerkId => perkId;

        private void OnEnable()
        {
            if (buyButton != null) buyButton.onClick.AddListener(HandleClick);
            if (cosmicWaveImage != null) cosmicWaveImage.gameObject.SetActive(false);
            transform.localScale = Vector3.one;
        }

        private void OnDisable()
        {
            if (buyButton != null) buyButton.onClick.RemoveListener(HandleClick);
            _waveTimer = 0f;
            _popTimer = 0f;
            transform.localScale = Vector3.one;
            if (cosmicWaveImage != null) cosmicWaveImage.gameObject.SetActive(false);
        }

        public void Bind(string id, Action<string> onBuyClicked)
        {
            perkId = id;
            _onBuyClicked = onBuyClicked;
        }

        public void Refresh(PermanentPerkDefinition def, int level, int costPP, bool canAfford)
        {
            if (def == null) return;

            bool isMaxed = level >= def.maxLevel || costPP < 0;
            if (nameText != null) nameText.text = Localization.Format("{0}  Lv.{1}/{2}", Localization.Get(def.displayName), level, def.maxLevel);
            if (descText != null) descText.text = Localization.Get(def.description);

            if (buyButton != null) buyButton.interactable = !isMaxed && canAfford;
            if (costPPText != null)
            {
                if (isMaxed) costPPText.SetText(Localization.Get("MAX"));
                else costPPText.SetText("{0} PP", costPP);
            }
        }

        public void PlayCosmicWave()
        {
            _popTimer = 0.22f;
            if (cosmicWaveImage != null)
            {
                cosmicWaveImage.gameObject.SetActive(true);
                cosmicWaveImage.rectTransform.localScale = Vector3.one * 0.65f;
                Color c = cosmicWaveImage.color;
                c.a = 0.90f;
                cosmicWaveImage.color = c;
                _waveTimer = 0.44f;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_popTimer > 0f)
            {
                _popTimer = Mathf.Max(0f, _popTimer - dt);
                float t = 1f - (_popTimer / 0.22f);
                float s = Mathf.LerpUnclamped(1.06f, 1f, EaseOutBack(t));
                transform.localScale = new Vector3(s, s, 1f);
                if (_popTimer <= 0f) transform.localScale = Vector3.one;
            }

            if (_waveTimer > 0f && cosmicWaveImage != null)
            {
                _waveTimer = Mathf.Max(0f, _waveTimer - dt);
                float t = 1f - (_waveTimer / 0.44f);
                float s = Mathf.Lerp(0.65f, 1.85f, 1f - (1f - t) * (1f - t));
                cosmicWaveImage.rectTransform.localScale = new Vector3(s, s, 1f);
                Color c = cosmicWaveImage.color;
                c.a = (1f - t) * 0.90f;
                cosmicWaveImage.color = c;
                if (_waveTimer <= 0f) cosmicWaveImage.gameObject.SetActive(false);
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
            _onBuyClicked?.Invoke(perkId);
        }
    }
}
