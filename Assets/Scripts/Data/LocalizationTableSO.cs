using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using LaunchYourCar.Core;

namespace LaunchYourCar.Data
{
    [Serializable]
    public class LocalizedTextEntry
    {
        [Tooltip("The text exactly as code, prefabs or catalogs write it. Used as the lookup key.")]
        public string key;
        [Tooltip("Leave empty when the key already is the English text.")]
        public string english;
        [Tooltip("Leave empty when the key already is the Turkish text.")]
        public string turkish;
    }

    [CreateAssetMenu(fileName = "LocalizationTable", menuName = "LaunchYourCar/Config/Localization Table")]
    public class LocalizationTableSO : ScriptableObject
    {
        [Header("Texts (key = source text, one column per language)")]
        public List<LocalizedTextEntry> entries = new List<LocalizedTextEntry>();

        private Dictionary<string, LocalizedTextEntry> _lookup;

        public bool TryGet(string key, GameLanguage language, out string text)
        {
            text = null;
            if (string.IsNullOrEmpty(key)) return false;

            if (_lookup == null) RebuildLookup();
            if (!_lookup.TryGetValue(key, out LocalizedTextEntry entry)) return false;

            text = language == GameLanguage.Turkish ? entry.turkish : entry.english;
            return !string.IsNullOrEmpty(text);
        }

        private void RebuildLookup()
        {
            _lookup = new Dictionary<string, LocalizedTextEntry>(entries.Count);
            for (int i = 0; i < entries.Count; i++)
            {
                LocalizedTextEntry entry = entries[i];
                if (entry == null || string.IsNullOrEmpty(entry.key)) continue;
                _lookup[entry.key] = entry;
            }
        }

        private void OnEnable() => _lookup = null;
        private void OnValidate() => _lookup = null;
    }

    /// <summary>
    /// Active language and text lookup. Every text shown to the player goes through here, so the wording
    /// lives in the Localization Table asset instead of in code. A key without an entry is shown as it is.
    /// </summary>
    public static class Localization
    {
        public const string EnglishCode = "en";
        public const string TurkishCode = "tr";

        private static LocalizationTableSO _table;

        public static GameLanguage Language { get; private set; } = GameLanguage.English;

        public static event Action LanguageChanged;

        public static void Initialize(LocalizationTableSO table, GameLanguage language)
        {
            _table = table;
            Language = language;
            LanguageChanged?.Invoke();
        }

        public static void SetLanguage(GameLanguage language)
        {
            if (Language == language) return;
            Language = language;
            LanguageChanged?.Invoke();
        }

        public static string Get(string key)
        {
            if (_table != null && _table.TryGet(key, Language, out string text)) return text;
            return key;
        }

        public static string Format(string key, params object[] args)
        {
            try
            {
                return string.Format(Get(key), args);
            }
            catch (FormatException)
            {
                // A translation with a broken placeholder must not take the screen down with it.
                return string.Format(key, args);
            }
        }

        /// <summary>
        /// Translates a text that was saved already formatted (mission descriptions): the number is swapped
        /// back for "{0}" so the table can be keyed on the original template.
        /// </summary>
        public static string FormatBaked(string bakedText, int value)
        {
            if (string.IsNullOrEmpty(bakedText)) return bakedText;

            string valueText = value.ToString(CultureInfo.InvariantCulture);
            int index = bakedText.IndexOf(valueText, StringComparison.Ordinal);
            if (index < 0) return Get(bakedText);

            string key = bakedText.Remove(index, valueText.Length).Insert(index, "{0}");
            return Format(key, value);
        }

        public static string ToUpper(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;

            // Invariant casing turns "i" into "I"; Turkish needs the dotted capital and keeps "ı" for "I".
            if (Language == GameLanguage.Turkish) text = text.Replace('i', 'İ').Replace('ı', 'I');
            return text.ToUpperInvariant();
        }

        /// <summary>An empty saved code means the player never chose: follow the device language.</summary>
        public static GameLanguage ResolveLanguage(string savedCode, SystemLanguage deviceLanguage)
        {
            if (savedCode == TurkishCode) return GameLanguage.Turkish;
            if (savedCode == EnglishCode) return GameLanguage.English;
            return deviceLanguage == SystemLanguage.Turkish ? GameLanguage.Turkish : GameLanguage.English;
        }

        public static string GetCode(GameLanguage language)
        {
            return language == GameLanguage.Turkish ? TurkishCode : EnglishCode;
        }
    }
}
