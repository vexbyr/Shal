using System;
using UnityEngine;

namespace Shal
{
    // Настройки игрока (экран UI_Settings). SaveSystem хранит их отдельно от прохождения,
    // чтобы «Новая игра» не сбрасывала громкость и язык.
    [Serializable]
    public class SettingsData
    {
        public float musicVolume = 1f;   // 0..1
        public float sfxVolume = 1f;     // 0..1
        public string language = "";     // kz / ru / en; пусто — взять язык телефона
        public bool vibration = true;
        public float buttonScale = 1f;   // размер тач-кнопок, 1 = обычный

        // По GDD: язык телефона, иначе русский. Казахского в SystemLanguage нет.
        public static string DefaultLanguage()
        {
            return Application.systemLanguage == SystemLanguage.English ? "en" : "ru";
        }

        // Приводит значения из файла в допустимые границы (файл могли испортить).
        public void Fix()
        {
            musicVolume = Mathf.Clamp01(musicVolume);
            sfxVolume = Mathf.Clamp01(sfxVolume);
            buttonScale = Mathf.Clamp(buttonScale, 0.5f, 2f);
            if (language != "kz" && language != "ru" && language != "en")
            {
                language = DefaultLanguage();
            }
        }
    }
}
