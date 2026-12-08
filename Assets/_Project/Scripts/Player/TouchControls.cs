using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Shal
{
    // Решает, когда показывать экранные кнопки. Сами нажатия делают компоненты
    // OnScreenStick и OnScreenButton: они притворяются геймпадом.
    public class TouchControls : MonoBehaviour
    {
        [SerializeField] private GameObject content;      // SafeArea со всеми кнопками
        [SerializeField] private RectTransform buttons;   // группа из трёх кнопок
        [SerializeField] private GameObject actionButton;
        [SerializeField] private Image holdFill;          // шкала удержания на «Действие»
        [SerializeField] private bool forceShowInEditor;
        [SerializeField] private float minButtonScale = 0.8f;
        [SerializeField] private float maxButtonScale = 1.5f;

        private bool hasPlayer;
        private bool inCutscene;
        private EventSystem ownEventSystem;

        private void Awake()
        {
            actionButton.SetActive(false);
            holdFill.fillAmount = 0f;
            content.SetActive(false);
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            SceneManager.sceneUnloaded += HandleSceneUnloaded;
            GameEvents.OnInteractTargetChanged += HandleTargetChanged;
            GameEvents.OnInteractHoldProgress += HandleHoldProgress;
            GameEvents.OnCutsceneStart += HandleCutsceneStart;
            GameEvents.OnCutsceneEnd += HandleCutsceneEnd;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneUnloaded -= HandleSceneUnloaded;
            GameEvents.OnInteractTargetChanged -= HandleTargetChanged;
            GameEvents.OnInteractHoldProgress -= HandleHoldProgress;
            GameEvents.OnCutsceneStart -= HandleCutsceneStart;
            GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;
        }

        private void Start() => Refresh();

        // Настройка «размер кнопок». Группа прижата к углу, поэтому растёт от угла.
        public void SetButtonScale(float scale)
        {
            float clamped = Mathf.Clamp(scale, minButtonScale, maxButtonScale);
            buttons.localScale = new Vector3(clamped, clamped, 1f);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => Refresh();

        private void HandleSceneUnloaded(Scene scene) => Refresh();

        // Список сцен изменился: заново ищем Касыма и EventSystem.
        private void Refresh()
        {
            EnsureEventSystem();
            hasPlayer = FindAnyObjectByType<PlayerController>() != null;

            // Уровень выгрузили посреди катсцены: события конца уже не будет.
            if (!hasPlayer)
            {
                inCutscene = false;
            }

            UpdateVisibility();
        }

        private void UpdateVisibility()
        {
            bool touchDevice = Application.isMobilePlatform || (Application.isEditor && forceShowInEditor);
            content.SetActive(touchDevice && hasPlayer && !inCutscene);
        }

        // Без EventSystem нажатия на кнопки не доходят. Если в какой-то сцене
        // уже есть свой, наш убираем: двух сразу быть не должно.
        private void EnsureEventSystem()
        {
            bool otherExists = false;
            foreach (EventSystem system in FindObjectsByType<EventSystem>(FindObjectsSortMode.None))
            {
                if (system != ownEventSystem)
                {
                    otherExists = true;
                }
            }

            if (otherExists && ownEventSystem != null)
            {
                ownEventSystem.gameObject.SetActive(false); // Destroy сработает только в конце кадра
                Destroy(ownEventSystem.gameObject);
                ownEventSystem = null;
            }
            else if (!otherExists && ownEventSystem == null)
            {
                var holder = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                holder.transform.SetParent(transform, false);
                ownEventSystem = holder.GetComponent<EventSystem>();
            }
        }

        private void HandleTargetChanged(string promptKey)
        {
            actionButton.SetActive(!string.IsNullOrEmpty(promptKey));
        }

        private void HandleHoldProgress(float progress) => holdFill.fillAmount = progress;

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
