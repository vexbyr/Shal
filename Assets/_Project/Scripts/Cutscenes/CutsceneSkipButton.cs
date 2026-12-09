using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Shal
{
    // Кнопка «Пропустить» в правом нижнем углу — видна во время любой катсцены (GDD: есть всегда).
    // Одна на всю игру: создаётся сама из Resources/UI_CutsceneSkip при первой катсцене,
    // в сцены её ставить не нужно. На клавиатуре пропуск — Esc (на Android — кнопка «Назад»).
    public class CutsceneSkipButton : MonoBehaviour
    {
        private const string PrefabName = "UI_CutsceneSkip";

        [SerializeField] private GameObject content;
        [SerializeField] private Button button;

        private static CutsceneSkipButton instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        // Зовёт CutsceneDirector в начале катсцены.
        public static void EnsureExists()
        {
            if (instance != null)
            {
                return;
            }
            GameObject prefab = Resources.Load<GameObject>(PrefabName);
            if (prefab == null)
            {
                Debug.LogWarning("CutsceneSkipButton: нет префаба Resources/" + PrefabName);
                return;
            }
            GameObject go = Instantiate(prefab);
            go.name = PrefabName;
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            button.onClick.AddListener(CutsceneDirector.SkipCurrent);
            // Создались посреди уже начатой катсцены — сразу показываемся.
            content.SetActive(CutsceneDirector.Current != null);
        }

        private void OnEnable()
        {
            GameEvents.OnCutsceneStart += HandleCutsceneStart;
            GameEvents.OnCutsceneEnd += HandleCutsceneEnd;
        }

        private void OnDisable()
        {
            GameEvents.OnCutsceneStart -= HandleCutsceneStart;
            GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;
        }

        private void Start() => UIManager.EnsureEventSystem(transform);

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (content.activeSelf && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                CutsceneDirector.SkipCurrent();
            }
        }

        private void HandleCutsceneStart(string cutsceneId) => content.SetActive(true);

        private void HandleCutsceneEnd(string cutsceneId) => content.SetActive(false);
    }
}
