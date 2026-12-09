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

        // По порядку: уровень 1, 2, 3. Уровень 4 добавить сюда, когда он будет готов.
        [SerializeField] private string[] levelScenes = { "SCN_L1_Aul", "SCN_L2_Mazar", "SCN_L3_Revenge" };

        private void Awake()
        {
            playButton.onClick.AddListener(NewGame);
            continueButton.onClick.AddListener(ContinueGame);
            quitButton.onClick.AddListener(Application.Quit);
            settingsButton.interactable = false; // окно настроек — следующая задача
        }

        private void Start()
        {
            UIManager.EnsureEventSystem(transform);
            continueButton.gameObject.SetActive(SaveSystem.HasSave);
        }

        private void NewGame()
        {
            SaveSystem.DeleteGame();
            Load(new GameData(), 0);
        }

        private void ContinueGame()
        {
            GameData data = SaveSystem.LoadGame();
            Load(data, Mathf.Clamp(data.unlockedLevel - 1, 0, levelScenes.Length - 1));
        }

        private void Load(GameData data, int level)
        {
            if (GameManager.Instance == null)
            {
                Debug.LogWarning("MainMenuScreen: в сцене нет GameManager, запускать игру нужно из SCN_Persistent");
                return;
            }
            GameManager.Instance.Data = data;
            GameManager.Instance.LoadScene(levelScenes[level]);
        }
    }
}
