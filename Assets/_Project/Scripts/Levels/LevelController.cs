using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

namespace Shal
{
    // Один на сцену уровня. Решает, выиграл игрок или проиграл,
    // и переводит на следующий уровень.
    public class LevelController : MonoBehaviour
    {
        [SerializeField] private int levelNumber = 1;
        [SerializeField] private string nextScene = "";          // например SCN_L2_Mazar
        [SerializeField] private WeatherType startWeather = WeatherType.Calm;
        [SerializeField] private ObjectiveManager objectives;
        [SerializeField] private BalanceConfig balance;
        // Катсцена после победы (например CS_05_Sleep, префаб роли 4). Пусто — сразу следующий уровень.
        [SerializeField] private PlayableDirector endCutscene;

        [Header("Поражение")]
        // Галочка только в уровне 3: там balance.sheepDeathsToLose погибших овец = поражение.
        [SerializeField] private bool loseOnSheepDeaths = false;

        private readonly HashSet<int> sacrificedSheep = new HashSet<int>();
        private int sheepDeaths;

        public bool IsFinished { get; private set; }
        public bool IsLost { get; private set; }

        // Пока в GameEvents нет события поражения, экран «Попробовать снова» слушает это.
        public static event Action<int> LevelLost;

        private void OnEnable()
        {
            GameEvents.OnPlayerDied += HandlePlayerDied;
            GameEvents.OnSheepDied += HandleSheepDied;
            if (objectives != null)
            {
                objectives.AllDone += Win;
            }
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerDied -= HandlePlayerDied;
            GameEvents.OnSheepDied -= HandleSheepDied;
            if (objectives != null)
            {
                objectives.AllDone -= Win;
            }
        }

        private void Start()
        {
            // Погоду задаём в Start, а не раньше: так ColdSystem уже подписан.
            GameEvents.WeatherChanged(startWeather);
            MovePlayerToSavedCheckpoint();
        }

        // После «Попробовать снова» Касым появляется у последнего чекпоинта этого уровня.
        // Если чекпоинт из другого уровня или его нет — Касым стоит там, где его поставили в сцене.
        private void MovePlayerToSavedCheckpoint()
        {
            string savedId = GameManager.Instance != null ? GameManager.Instance.Data.checkpointId : "";
            if (string.IsNullOrEmpty(savedId))
            {
                return;
            }

            GameObject player = GameObject.FindWithTag("Player");
            if (player == null)
            {
                return;
            }

            foreach (Checkpoint checkpoint in FindObjectsByType<Checkpoint>(FindObjectsSortMode.None))
            {
                if (checkpoint.Id != savedId)
                {
                    continue;
                }

                Vector2 position = checkpoint.transform.position;
                if (player.TryGetComponent(out Rigidbody2D body))
                {
                    body.position = position;
                }
                player.transform.position = position;
                return;
            }
        }

        // Хромая овца из уровня 3 не считается погибшей.
        // Вызвать ДО того, как овца вызовет SheepDied.
        public void MarkSacrificed(int sheepIndex) => sacrificedSheep.Add(sheepIndex);

        public void Win()
        {
            if (IsFinished)
            {
                return;
            }
            IsFinished = true;

            GameEvents.LevelComplete(levelNumber);

            // GameManager уже открыл следующий уровень; чекпоинт нового уровня ещё не пройден.
            if (GameManager.Instance != null)
            {
                GameManager.Instance.Data.checkpointId = "";
                SaveSystem.SaveGame(GameManager.Instance.Data);
            }

            if (endCutscene != null)
            {
                // Следующий уровень — когда катсцена доиграет (или её пропустят).
                endCutscene.stopped += HandleEndCutsceneStopped;
                endCutscene.Play();
            }
            else
            {
                LoadNextScene();
            }
        }

        private void HandleEndCutsceneStopped(PlayableDirector director)
        {
            director.stopped -= HandleEndCutsceneStopped;
            LoadNextScene();
        }

        private void LoadNextScene()
        {
            if (!string.IsNullOrEmpty(nextScene) && GameManager.Instance != null)
            {
                GameManager.Instance.LoadScene(nextScene);
            }
        }

        public void Lose()
        {
            if (IsFinished)
            {
                return;
            }
            IsFinished = true;
            IsLost = true;

            GameEvents.LevelFailed(levelNumber);
            LevelLost?.Invoke(levelNumber);
        }

        // Кнопки «Попробовать снова» и «С чекпоинта»: вернуть данные на момент
        // последнего чекпоинта (живые овцы и т.д.) и загрузить уровень заново.
        // Касым в новой сцене снова здоров и появится у чекпоинта (см. Start).
        public void Retry()
        {
            if (GameManager.Instance != null && !string.IsNullOrEmpty(GameManager.Instance.CurrentScene))
            {
                if (SaveSystem.HasSave)
                {
                    GameManager.Instance.Data = SaveSystem.LoadGame();
                }
                GameManager.Instance.LoadScene(GameManager.Instance.CurrentScene);
            }
            else
            {
                GameEvents.RestorePlayer();
            }
        }

        private void HandlePlayerDied() => Lose();

        private void HandleSheepDied(int sheepIndex)
        {
            if (sacrificedSheep.Contains(sheepIndex))
            {
                return;
            }

            sheepDeaths++;
            if (loseOnSheepDeaths && sheepDeaths >= balance.sheepDeathsToLose)
            {
                Lose();
            }
        }
    }
}
