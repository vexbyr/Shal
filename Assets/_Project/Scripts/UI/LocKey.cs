using System;
using TMPro;
using UnityEngine;

namespace Shal
{
    // Ключ перевода на тексте. Пока перевода нет, показывается временный русский текст.
    // Роль 4: один раз назначить LocKey.Translator (ключ → строка на выбранном языке)
    // и вызывать GameEvents.LanguageChanged — префабы менять не нужно.
    [RequireComponent(typeof(TMP_Text))]
    public class LocKey : MonoBehaviour
    {
        [SerializeField] private string key;
        [SerializeField] private string russianText;

        public static Func<string, string> Translator;

        public string Key => key;

        private void OnEnable()
        {
            GameEvents.OnLanguageChanged += HandleLanguageChanged;
            Apply();
        }

        private void OnDisable() => GameEvents.OnLanguageChanged -= HandleLanguageChanged;

        // Для текста, который меняется из кода (название уровня).
        public void SetKey(string newKey, string newRussianText)
        {
            key = newKey;
            russianText = newRussianText;
            Apply();
        }

        private void HandleLanguageChanged(string language) => Apply();

        private void Apply() => GetComponent<TMP_Text>().text = Get(key, russianText);

        // Для текста, который собирают скрипты окон (например, «Оставить {0}»).
        public static string Get(string key, string fallback)
        {
            string translated = Translator?.Invoke(key);
            return string.IsNullOrEmpty(translated) ? fallback : translated;
        }

        public static string Format(string key, string fallback, params object[] args) =>
            string.Format(Get(key, fallback), args);
    }
}
