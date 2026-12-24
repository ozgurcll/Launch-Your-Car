using TMPro;
using UnityEngine;
using LaunchYourCar.Data;

namespace LaunchYourCar.UI
{
    /// <summary>
    /// Translates the labels authored in prefabs (titles, button captions, hints) under this object.
    /// A label that a view has rewritten since is left alone: the view translates that one itself.
    /// </summary>
    public class LocalizedTextGroup : MonoBehaviour
    {
        private TMP_Text[] _texts;
        private string[] _sourceTexts;
        private string[] _appliedTexts;

        private void Awake()
        {
            _texts = GetComponentsInChildren<TMP_Text>(true);
            _sourceTexts = new string[_texts.Length];
            _appliedTexts = new string[_texts.Length];

            for (int i = 0; i < _texts.Length; i++)
            {
                _sourceTexts[i] = _texts[i].text;
                _appliedTexts[i] = _sourceTexts[i];
            }
        }

        private void OnEnable()
        {
            Localization.LanguageChanged += Apply;
            Apply();
        }

        private void OnDisable()
        {
            Localization.LanguageChanged -= Apply;
        }

        private void Apply()
        {
            if (_texts == null) return;

            for (int i = 0; i < _texts.Length; i++)
            {
                TMP_Text label = _texts[i];
                if (label == null || label.text != _appliedTexts[i]) continue;

                string translated = Localization.Get(_sourceTexts[i]);
                if (translated == _appliedTexts[i]) continue;

                _appliedTexts[i] = translated;
                label.text = translated;
            }
        }
    }
}
