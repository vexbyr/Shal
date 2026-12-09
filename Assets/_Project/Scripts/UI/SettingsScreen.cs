using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Shal
{
    // Окно настроек. Лежит готовым (выключенным) внутри главного меню и паузы:
    // «Настройки» его включает, «Назад» выключает, и снова видно то окно, что было под ним.
    // Каждое изменение сразу сохраняется через SaveSystem.
    public class SettingsScreen : MonoBehaviour
    {
        [SerializeField] private Slider musicSlider;       // 0–10 делений
        [SerializeField] private Slider sfxSlider;         // 0–10 делений
        [SerializeField] private Slider buttonScaleSlider; // 8–13 делений = размер 0,8–1,3
        [SerializeField] private Toggle vibrationToggle;
        [SerializeField] private Button[] languageButtons; // в порядке kz, ru, en
        [SerializeField] private Button backButton;
        [SerializeField] private Color normalColor = new Color32(0x5A, 0x3A, 0x2A, 0xFF);
        [SerializeField] private Color selectedColor = new Color32(0xC9, 0x7B, 0x2D, 0xFF);

        // Больше 1,3 нельзя: «Уклон» заезжает под ячейки инвентаря.
        private const float MinButtonScale = 0.8f;
        private const float MaxButtonScale = 1.3f;

        private static readonly string[] Languages = { "kz", "ru", "en" };

        private SettingsData settings;

        private void Awake()
        {
            musicSlider.onValueChanged.AddListener(value =>
            {
                settings.musicVolume = value / 10f;
                Save();
            });
            sfxSlider.onValueChanged.AddListener(value =>
            {
                settings.sfxVolume = value / 10f;
                Save();
            });
            buttonScaleSlider.onValueChanged.AddListener(value =>
            {
                settings.buttonScale = value / 10f;
                Save();
                ApplyButtonScale(settings.buttonScale);
            });
            vibrationToggle.onValueChanged.AddListener(on =>
            {
                settings.vibration = on;
                Save();
            });

            for (int i = 0; i < languageButtons.Length && i < Languages.Length; i++)
            {
                string language = Languages[i]; // своя копия для каждой кнопки
                languageButtons[i].onClick.AddListener(() => ChooseLanguage(language));
            }

            backButton.onClick.AddListener(Hide);
        }

        // Каждый раз при открытии показываем то, что сохранено.
        private void OnEnable()
        {
            settings = SaveSystem.LoadSettings();
            musicSlider.SetValueWithoutNotify(Mathf.Round(settings.musicVolume * 10f));
            sfxSlider.SetValueWithoutNotify(Mathf.Round(settings.sfxVolume * 10f));
            buttonScaleSlider.SetValueWithoutNotify(Mathf.Round(settings.buttonScale * 10f));
            vibrationToggle.SetIsOnWithoutNotify(settings.vibration);
            HighlightLanguage();
            UIManager.Instance.SetBackAction(Hide); // «Назад» на Android закрывает настройки
        }

        private void OnDisable()
        {
            if (UIManager.Exists)
            {
                UIManager.Instance.ClearBackAction(Hide);
            }
        }

        public void Show() => gameObject.SetActive(true);

        public void Hide() => gameObject.SetActive(false);

        private void ChooseLanguage(string language)
        {
            settings.language = language;
            Save();
            HighlightLanguage();
            GameEvents.LanguageChanged(language);
        }

        private void HighlightLanguage()
        {
            for (int i = 0; i < languageButtons.Length && i < Languages.Length; i++)
            {
                languageButtons[i].image.color = Languages[i] == settings.language ? selectedColor : normalColor;
            }
        }

        private void Save() => SaveSystem.SaveSettings(settings);

        // Экранных кнопок в сцене может не быть (меню): тогда значение просто сохранено.
        private static void ApplyButtonScale(float scale)
        {
            foreach (TouchControls touch in FindObjectsByType<TouchControls>(FindObjectsSortMode.None))
            {
                touch.SetButtonScale(Mathf.Clamp(scale, MinButtonScale, MaxButtonScale));
            }
        }

        // Сохранённый размер кнопок применяется сам: при запуске и после загрузки каждой сцены.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ApplyOnStart()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            ApplyButtonScale(SaveSystem.LoadSettings().buttonScale);
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode) =>
            ApplyButtonScale(SaveSystem.LoadSettings().buttonScale);
    }
}
