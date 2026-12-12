using UnityEngine;
using UnityEngine.UI;

namespace Shal
{
    // Главное меню (SCN_Menu): новая игра, продолжить, выход.
    public class MainMenuScreen : MonoBehaviour
    {
        [SerializeField] private Button playButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private SettingsScreen settings;

        // Окошко «Начать заново?», чтобы не стереть прогресс случайным нажатием.
        [SerializeField] private GameObject confirmWindow;
        [SerializeField] private Button confirmYesButton;
        [SerializeField] private Button confirmNoButton;

        // По порядку: уровень 1, 2, 3. Уровень 4 добавить сюда, когда он будет готов.
        [SerializeField] private string[] levelScenes = { "SCN_L1_Aul", "SCN_L2_Mazar", "SCN_L3_Revenge" };
        // B6: новая игра начинается с пролога (CS_01, CS_02), он сам грузит уровень 1.
        // «Продолжить» пролог пропускает.
        [SerializeField] private string prologueScene = "SCN_Prologue";

        private void Awake()
        {
            playButton.onClick.AddListener(Play);
            confirmYesButton.onClick.AddListener(NewGame);
            confirmNoButton.onClick.AddListener(HideConfirm);
            settingsButton.onClick.AddListener(() => settings.Show());
            continueButton.onClick.AddListener(ContinueGame);
            quitButton.onClick.AddListener(Application.Quit);
        }

        private void Start()
        {
            UIManager.EnsureEventSystem(transform);
            UIManager.Instance.ClearBackAction(HideConfirm); // заодно создаёт UIManager для «Назад»
            continueButton.gameObject.SetActive(SaveSystem.HasSave);
        }

        private void Play()
        {
            if (SaveSystem.HasSave)
            {
                confirmWindow.SetActive(true);
                UIManager.Instance.SetBackAction(HideConfirm); // «Назад» = «Нет»
            }
            else
            {
                NewGame();
            }
        }

        private void HideConfirm()
        {
            confirmWindow.SetActive(false);
            UIManager.Instance.ClearBackAction(HideConfirm);
        }

        private void NewGame()
        {
            if (confirmWindow.activeSelf)
            {
                HideConfirm();
            }
            SaveSystem.DeleteGame();
            Load(new GameData(), prologueScene);
        }

        private void ContinueGame()
        {
            GameData data = SaveSystem.LoadGame();
            Load(data, levelScenes[Mathf.Clamp(data.unlockedLevel - 1, 0, levelScenes.Length - 1)]);
        }

        private void Load(GameData data, string sceneName)
        {
            if (GameManager.Instance == null)
            {
                Debug.LogWarning("MainMenuScreen: в сцене нет GameManager, запускать игру нужно из SCN_Persistent");
                return;
            }
            GameManager.Instance.Data = data;
            GameManager.Instance.LoadScene(sceneName);
        }
    }
}
