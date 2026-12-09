using System.Collections;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;

namespace Shal
{
    // Итог уровня. Один и тот же скрипт на двух префабах: UI_Win и UI_Lose.
    public class ResultScreen : MonoBehaviour
    {
        [SerializeField] private UIScreenId screen = UIScreenId.Lose; // Win или Lose
        [SerializeField] private GameObject window;
        [SerializeField] private Button button; // «Дальше» или «Попробовать снова»
        [SerializeField] private string menuScene = "SCN_Menu";

        private void Awake() => button.onClick.AddListener(HandleClick);

        private void OnEnable()
        {
            UIManager.Instance.Changed += Refresh;
            if (screen == UIScreenId.Win)
            {
                GameEvents.OnLevelComplete += HandleLevelComplete;
            }
            else
            {
                // Роль 3 сейчас сообщает о поражении своим событием LevelLost;
                // OnLevelFailed слушаем тоже, чтобы переход на него ничего не сломал.
                GameEvents.OnLevelFailed += HandleLevelFailed;
                LevelController.LevelLost += HandleLevelFailed;
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (UIManager.Exists)
            {
                UIManager.Instance.Changed -= Refresh;
            }
            GameEvents.OnLevelComplete -= HandleLevelComplete;
            GameEvents.OnLevelFailed -= HandleLevelFailed;
            LevelController.LevelLost -= HandleLevelFailed;
        }

        private void Start() => UIManager.EnsureEventSystem(transform);

        private void Refresh() => window.SetActive(UIManager.Instance.Current == screen);

        private void HandleLevelFailed(int level) => UIManager.Instance.Open(UIScreenId.Lose);

        private void HandleLevelComplete(int level) => StartCoroutine(ShowWin());

        // LevelController сразу после победы сам грузит следующий уровень (или сначала
        // играет катсцену). Ждём кадр и конец катсцены, и только потом ставим паузу:
        // так окно победы стоит поверх уже загружающегося следующего уровня.
        private IEnumerator ShowWin()
        {
            yield return null;
            while (IsCutscenePlaying())
            {
                yield return null;
            }
            yield return null;
            UIManager.Instance.Open(UIScreenId.Win);
        }

        private static bool IsCutscenePlaying()
        {
            foreach (PlayableDirector director in FindObjectsByType<PlayableDirector>(FindObjectsSortMode.None))
            {
                if (director.state == PlayState.Playing && director.extrapolationMode != DirectorWrapMode.Loop)
                {
                    return true;
                }
            }
            return false;
        }

        private void HandleClick()
        {
            LevelController level = FindAnyObjectByType<LevelController>();
            UIManager.Instance.Close();

            if (screen == UIScreenId.Lose)
            {
                if (level != null)
                {
                    level.Retry();
                }
                else
                {
                    GameEvents.RestorePlayer(); // тестовая сцена без LevelController
                }
            }
            // «Дальше»: следующий уровень уже загружен. Если всё ещё стоит пройденный
            // уровень, значит он последний — возвращаемся в меню.
            else if (level != null && level.IsFinished && GameManager.Instance != null)
            {
                GameManager.Instance.LoadScene(menuScene);
            }
        }
    }
}
