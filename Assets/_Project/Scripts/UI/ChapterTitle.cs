using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shal
{
    // Название уровня на 2 секунды, когда загружается сцена SCN_L1_…, SCN_L2_… и т.д.
    public class ChapterTitle : MonoBehaviour
    {
        [SerializeField] private GameObject window;
        [SerializeField] private LocKey title;
        [SerializeField] private float seconds = 2f;
        [SerializeField] private string[] russianTitles =
            { "1. Аул", "2. Мазар", "3. Месть", "4. Огненный круг" };

        private const string ScenePrefix = "SCN_L";

        private Coroutine showing;

        private void Awake() => window.SetActive(false);

        private void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;

        private void OnDisable() => SceneManager.sceneLoaded -= HandleSceneLoaded;

        public void Show(int level)
        {
            if (level < 1 || level > russianTitles.Length)
            {
                return;
            }

            title.SetKey("LOC_Level_" + level, russianTitles[level - 1]);
            if (showing != null)
            {
                StopCoroutine(showing);
            }
            showing = StartCoroutine(ShowForAWhile());
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name.StartsWith(ScenePrefix) && scene.name.Length > ScenePrefix.Length)
            {
                Show(scene.name[ScenePrefix.Length] - '0');
            }
        }

        // Время считаем «настоящее» и только пока нет паузы или окна победы.
        private IEnumerator ShowForAWhile()
        {
            float left = seconds;
            while (left > 0f)
            {
                bool visible = UIManager.Instance.Current == UIScreenId.None;
                window.SetActive(visible);
                yield return null;
                if (visible)
                {
                    // Первый кадр после загрузки сцены бывает очень длинным — не даём ему съесть весь титр.
                    left -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                }
            }
            window.SetActive(false);
            showing = null;
        }
    }
}
