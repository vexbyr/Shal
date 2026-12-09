using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shal
{
    // Решает, когда показывать HUD: только когда в игре есть Касым и не идёт катсцена.
    // Сами сердечки, холод и ячейки обновляют HealthView, ColdView и InventoryBar.
    public class HudController : MonoBehaviour
    {
        [SerializeField] private GameObject content; // SafeArea со всеми элементами HUD

        private bool hasPlayer;
        private bool inCutscene;

        private void Awake() => content.SetActive(false);

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            SceneManager.sceneUnloaded += HandleSceneUnloaded;
            GameEvents.OnCutsceneStart += HandleCutsceneStart;
            GameEvents.OnCutsceneEnd += HandleCutsceneEnd;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneUnloaded -= HandleSceneUnloaded;
            GameEvents.OnCutsceneStart -= HandleCutsceneStart;
            GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;
        }

        private void Start() => Refresh();

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => Refresh();

        private void HandleSceneUnloaded(Scene scene) => Refresh();

        // Список сцен изменился: заново ищем Касыма.
        private void Refresh()
        {
            hasPlayer = FindAnyObjectByType<PlayerController>() != null;

            // Уровень выгрузили посреди катсцены: события конца уже не будет.
            if (!hasPlayer)
            {
                inCutscene = false;
            }

            UpdateVisibility();
        }

        private void UpdateVisibility() => content.SetActive(hasPlayer && !inCutscene);

        private void HandleCutsceneStart(string cutsceneId)
        {
            inCutscene = true;
            UpdateVisibility();
        }

        private void HandleCutsceneEnd(string cutsceneId)
        {
            inCutscene = false;
            UpdateVisibility();
        }
    }
}
