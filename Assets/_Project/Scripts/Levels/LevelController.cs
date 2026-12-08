using System;
using System.Collections.Generic;
using UnityEngine;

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

            LevelLost?.Invoke(levelNumber);
        }

        // Кнопка «Попробовать снова»: уровень заново, Касым здоров.
        // Позже здесь будет загрузка чекпоинта (SaveSystem).
        public void Retry()
        {
            if (GameManager.Instance != null && !string.IsNullOrEmpty(GameManager.Instance.CurrentScene))
            {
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
