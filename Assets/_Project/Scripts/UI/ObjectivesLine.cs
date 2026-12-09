using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Shal
{
    // Одна строка в правом верхнем углу — только ТЕКУЩАЯ цель уровня.
    // Цель выполнена → галочка и звук, через 1,5 с появляется следующая.
    // Рядом кнопка-значок, она открывает окно со всем списком (ObjectivesWindow).
    // Цели сами не считаем: только читаем ObjectiveManager роли 3 и слушаем GameEvents.OnObjectiveDone.
    public class ObjectivesLine : MonoBehaviour
    {
        [SerializeField] private GameObject content;   // строка цели с фоном
        [SerializeField] private TMP_Text label;
        [SerializeField] private GameObject check;      // галочка слева от текста
        [SerializeField] private Button openButton;     // значок «список целей»
        [SerializeField] private ObjectivesWindow window;
        [SerializeField] private float nextDelay = 1.5f;

        [Header("Звук SFX_UI_Objective (пока AudioManager не в main)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip doneSound;

        private ObjectiveManager manager;
        private Objective shown;      // цель, которая сейчас в строке
        private int shownProgress;    // чтобы заметить «3/6» → «4/6»
        private bool inCutscene;
        private Coroutine switching;  // идёт пауза «галочка → следующая цель»

        private void Awake() => openButton.onClick.AddListener(() => window.Open());

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            SceneManager.sceneUnloaded += HandleSceneUnloaded;
            GameEvents.OnObjectiveDone += HandleObjectiveDone;
            GameEvents.OnCutsceneStart += HandleCutsceneStart;
            GameEvents.OnCutsceneEnd += HandleCutsceneEnd;
            GameEvents.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneUnloaded -= HandleSceneUnloaded;
            GameEvents.OnObjectiveDone -= HandleObjectiveDone;
            GameEvents.OnCutsceneStart -= HandleCutsceneStart;
            GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;
            GameEvents.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void Start() => FindManager();

        private void Update()
        {
            bool playing = UIManager.Instance.Current == UIScreenId.None && !inCutscene;
            content.SetActive(playing && shown != null);
            openButton.gameObject.SetActive(manager != null && UIManager.Instance.CanPause);

            // Счётчик «3/6» меняется без отдельного события — проверяем каждый кадр (это дёшево).
            if (shown != null && switching == null && shown.progress != shownProgress)
            {
                ShowText();
            }
        }

        // Список сцен изменился: заново ищем ObjectiveManager нового уровня.
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => FindManager();

        private void HandleSceneUnloaded(Scene scene) => FindManager();

        private void FindManager()
        {
            ObjectiveManager found = FindAnyObjectByType<ObjectiveManager>();
            if (found == null)
            {
                inCutscene = false; // уровень выгрузили посреди катсцены — конца уже не будет
            }
            if (found == manager)
            {
                return;
            }

            manager = found;
            if (switching != null)
            {
                StopCoroutine(switching);
                switching = null;
            }
            ShowCurrent();
        }

        private void ShowCurrent()
        {
            shown = ObjectivesText.Current(manager);
            check.SetActive(false);
            ShowText();
        }

        private void ShowText()
        {
            if (shown == null)
            {
                return;
            }
            label.text = ObjectivesText.Line(shown);
            shownProgress = shown.progress;
        }

        private void HandleObjectiveDone(string id)
        {
            PlayDoneSound();

            // Галочку ставим, только если выполнили ту цель, что сейчас в строке.
            // Цель «не по порядку» (например, палки собраны заранее) просто засчитается в окне.
            if (shown != null && shown.id == id && switching == null)
            {
                switching = StartCoroutine(ShowNextAfterDelay());
            }
        }

        private IEnumerator ShowNextAfterDelay()
        {
            ShowText(); // уже без счётчика: цель выполнена
            check.SetActive(true);

            // Время считаем «настоящее» и только пока строку видно (не пауза, не катсцена).
            float left = nextDelay;
            while (left > 0f)
            {
                yield return null;
                if (content.activeSelf)
                {
                    left -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                }
            }

            switching = null;
            ShowCurrent();
        }

        private void PlayDoneSound()
        {
            if (audioSource == null || doneSound == null)
            {
                return;
            }
            audioSource.PlayOneShot(doneSound, SaveSystem.LoadSettings().sfxVolume);
        }

        private void HandleCutsceneStart(string cutsceneId) => inCutscene = true;

        private void HandleCutsceneEnd(string cutsceneId) => inCutscene = false;

        private void HandleLanguageChanged(string language) => ShowText();
    }
}
