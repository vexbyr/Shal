using UnityEngine;
using UnityEngine.UI;

namespace Shal
{
    // Кнопка паузы в правом верхнем углу и само окно паузы.
    public class PauseScreen : MonoBehaviour
    {
        [SerializeField] private GameObject window;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button checkpointButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private SettingsScreen settings;
        [SerializeField] private string menuScene = "SCN_Menu";

        private void Awake()
        {
            pauseButton.onClick.AddListener(() => UIManager.Instance.Open(UIScreenId.Pause));
            resumeButton.onClick.AddListener(() => UIManager.Instance.Close());
            checkpointButton.onClick.AddListener(ToCheckpoint);
            menuButton.onClick.AddListener(ToMenu);
            settingsButton.onClick.AddListener(() => settings.Show());
        }

        private void OnEnable()
        {
            UIManager.Instance.AddPauseScreen();
            UIManager.Instance.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (!UIManager.Exists)
            {
                return;
            }
            UIManager.Instance.RemovePauseScreen();
            UIManager.Instance.Changed -= Refresh;
        }

        private void Start() => UIManager.EnsureEventSystem(transform);

        // Кнопка паузы видна только когда паузу действительно можно открыть.
        private void Update() => pauseButton.gameObject.SetActive(UIManager.Instance.CanPause);

        private void Refresh()
        {
            bool paused = UIManager.Instance.Current == UIScreenId.Pause;
            window.SetActive(paused);
            if (!paused)
            {
                settings.Hide();
            }
        }

        private void ToCheckpoint()
        {
            UIManager.Instance.Close();
            LevelController level = FindAnyObjectByType<LevelController>();
            if (level != null)
            {
                level.Retry();
            }
            else
            {
                GameEvents.RestorePlayer(); // тестовая сцена без LevelController
            }
        }

        private void ToMenu()
        {
            UIManager.Instance.Close();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.LoadScene(menuScene);
            }
        }
    }
}
