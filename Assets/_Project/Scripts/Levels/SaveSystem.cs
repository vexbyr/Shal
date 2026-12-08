using System;
using UnityEngine;

namespace Shal
{
    // Сохранение в PlayerPrefs в виде JSON (данные остаются только на телефоне).
    // Два отдельных ключа: прохождение (GameData) и настройки (SettingsData).
    // Если сохранение пустое или испорчено — игра не падает, а начинает с нуля
    // и пишет предупреждение в лог (требование курса).
    public static class SaveSystem
    {
        private const string GameKey = "shal_game";
        private const string SettingsKey = "shal_settings";
        private const int MaxLevel = 4;

        public static bool HasSave => PlayerPrefs.HasKey(GameKey);

        public static void SaveGame(GameData data)
        {
            if (data == null)
            {
                return;
            }
            PlayerPrefs.SetString(GameKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static GameData LoadGame()
        {
            GameData data = Read<GameData>(GameKey);
            if (data == null)
            {
                return new GameData();
            }

            // Защита от испорченных чисел и пустых полей.
            data.unlockedLevel = Mathf.Clamp(data.unlockedLevel, 1, MaxLevel);
            data.checkpointId ??= "";
            data.sheep ??= new System.Collections.Generic.List<SheepRecord>();
            data.sheep.RemoveAll(s => s == null);
            return data;
        }

        // «Новая игра»: стереть прохождение, настройки оставить.
        public static void DeleteGame()
        {
            PlayerPrefs.DeleteKey(GameKey);
            PlayerPrefs.Save();
        }

        public static void SaveSettings(SettingsData settings)
        {
            if (settings == null)
            {
                return;
            }
            PlayerPrefs.SetString(SettingsKey, JsonUtility.ToJson(settings));
            PlayerPrefs.Save();
        }

        public static SettingsData LoadSettings()
        {
            SettingsData settings = Read<SettingsData>(SettingsKey) ?? new SettingsData();
            settings.Fix();
            return settings;
        }

        // Читает JSON по ключу. Нет ключа → null. Битый JSON → предупреждение, ключ стирается, null.
        private static T Read<T>(string key) where T : class
        {
            string json = PlayerPrefs.GetString(key, "");
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            try
            {
                T result = JsonUtility.FromJson<T>(json);
                if (result != null)
                {
                    return result;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"SaveSystem: сохранение {key} повреждено ({e.Message}), начинаем заново");
                PlayerPrefs.DeleteKey(key);
                return null;
            }

            Debug.LogWarning($"SaveSystem: сохранение {key} пустое или повреждено, начинаем заново");
            PlayerPrefs.DeleteKey(key);
            return null;
        }

        // При запуске игры сразу подгружаем прохождение в GameManager,
        // чтобы кнопка «Продолжить» и список овец работали.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void LoadOnStart()
        {
            if (GameManager.Instance != null && HasSave)
            {
                GameManager.Instance.Data = LoadGame();
            }
        }
    }
}
