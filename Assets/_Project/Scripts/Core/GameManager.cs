using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shal
{
    // Живёт в SCN_Persistent. Эта сцена не выгружается,
    // а меню и уровни загружаются поверх неё (Additive).
    public class GameManager : MonoBehaviour
    {
        private const string PersistentScene = "SCN_Persistent";
        private const string MenuScene = "SCN_Menu";

        public static GameManager Instance { get; private set; }

        public GameData Data { get; set; } = new GameData();
        public string CurrentScene { get; private set; }
        public bool IsPaused { get; private set; }

        private bool isLoading;

        private void Awake()
        {
            // Синглтон: GameManager в игре только один.
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            GameEvents.OnSheepMarked += HandleSheepMarked;
            GameEvents.OnSheepNumbered += HandleSheepNumbered;
            GameEvents.OnSheepDied += HandleSheepDied;
            GameEvents.OnLevelComplete += HandleLevelComplete;
        }

        private void OnDisable()
        {
            GameEvents.OnSheepMarked -= HandleSheepMarked;
            GameEvents.OnSheepNumbered -= HandleSheepNumbered;
            GameEvents.OnSheepDied -= HandleSheepDied;
            GameEvents.OnLevelComplete -= HandleLevelComplete;
        }

        private void Start()
        {
            // Если открыта только SCN_Persistent, показываем меню.
            if (SceneManager.sceneCount == 1 && SceneManager.GetActiveScene().name == PersistentScene)
            {
                LoadScene(MenuScene);
            }
        }

        public void LoadScene(string sceneName)
        {
            if (!isLoading)
            {
                StartCoroutine(SwitchScene(sceneName));
            }
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
        }

        private IEnumerator SwitchScene(string sceneName)
        {
            isLoading = true;
            SetPaused(false);

            if (!string.IsNullOrEmpty(CurrentScene))
            {
                yield return SceneManager.UnloadSceneAsync(CurrentScene);
            }

            yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(sceneName));

            CurrentScene = sceneName;
            isLoading = false;
        }

        private void HandleSheepMarked(int index, string sheepName) => Data.MarkSheep(index, sheepName);

        private void HandleSheepNumbered(int index, int number) => Data.SetSheepNumber(index, number);

        private void HandleSheepDied(int index) => Data.KillSheep(index);

        private void HandleLevelComplete(int level)
        {
            Data.unlockedLevel = Mathf.Max(Data.unlockedLevel, level + 1);
        }
    }
}
