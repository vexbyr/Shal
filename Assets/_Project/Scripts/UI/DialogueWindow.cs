using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Shal
{
    // Окно диалога внизу экрана: портрет, имя, текст по буквам, «Дальше», два ответа.
    // Слушает GameEvents.OnShowDialogue, по окончании шлёт GameEvents.DialogueEnded(id, ответ).
    // Пока окно открыто, игра на паузе. Создаётся само при запуске игры
    // (префаб Resources/UI_Dialogue), сцены править не нужно.
    public class DialogueWindow : MonoBehaviour
    {
        private const string PrefabName = "UI_Dialogue";
        private const float LettersPerSecond = 40f;
        private const int LettersPerBeep = 3;
        private const float BeepPitchSpread = 0.1f; // высота ±10%, как у облачков
        private const int NoChoice = -1;

        public static DialogueWindow Instance { get; private set; }

        [SerializeField] private GameObject window;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text textLabel;
        [SerializeField] private GameObject nextHint;
        [SerializeField] private Button tapArea;          // весь экран
        [SerializeField] private GameObject choicePanel;
        [SerializeField] private Button[] choiceButtons;
        [SerializeField] private TMP_Text[] choiceLabels;
        [SerializeField] private BubbleLibrary beeps;     // пиканье лежит там же, где у облачков
        [SerializeField] private AudioSource audioSource;

        private readonly Queue<DialogueData> queue = new Queue<DialogueData>();
        private DialogueData current;
        private int lineIndex;
        private float letters;      // сколько букв уже «напечатано»
        private int letterCount;    // сколько букв в реплике
        private int nextBeepAt;
        private float volume;
        private bool wasPaused;     // игру уже держал на паузе кто-то другой (мини-игра)
        private bool tapPending;
        private int choicePending = NoChoice;
        private int openedFrame;
        private InputAction interact;

        public bool IsOpen => current != null;
        public bool IsTyping => IsOpen && letters < letterCount;
        public bool IsChoosing => IsOpen && choicePanel.activeSelf;
        public int LineIndex => lineIndex;
        public int BeepsPlayed { get; private set; } // для проверки в Play

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateOnStart()
        {
            if (Instance != null)
            {
                return;
            }
            GameObject prefab = Resources.Load<GameObject>(PrefabName);
            if (prefab == null)
            {
                Debug.LogWarning("DialogueWindow: нет префаба Resources/" + PrefabName);
                return;
            }
            GameObject go = Instantiate(prefab);
            go.name = PrefabName;
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Нажатия только запоминаем, а обрабатываем в LateUpdate (см. там).
            tapArea.onClick.AddListener(() => tapPending = true);
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                int number = i; // своя копия для каждой кнопки
                choiceButtons[i].onClick.AddListener(() => choicePending = number);
            }
            window.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.OnShowDialogue += HandleShowDialogue;
            GameEvents.OnLanguageChanged += HandleLanguageChanged;
            GameEvents.OnCutsceneEnd += HandleCutsceneEnd;
            SceneManager.sceneUnloaded += HandleSceneUnloaded;
        }

        private void OnDisable()
        {
            GameEvents.OnShowDialogue -= HandleShowDialogue;
            GameEvents.OnLanguageChanged -= HandleLanguageChanged;
            GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;
            SceneManager.sceneUnloaded -= HandleSceneUnloaded;
        }

        private void Start() => UIManager.EnsureEventSystem(transform);

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (!IsTyping)
            {
                return;
            }

            // unscaled: игра на паузе, а буквы всё равно печатаются.
            letters = Mathf.Min(letters + LettersPerSecond * Time.unscaledDeltaTime, letterCount);
            textLabel.maxVisibleCharacters = (int)letters;
            if (letters >= nextBeepAt)
            {
                nextBeepAt = (int)letters + LettersPerBeep;
                Beep();
            }
            if (!IsTyping)
            {
                ShowLineEnd();
            }
        }

        // LateUpdate идёт после всех Update: если окно закрывается по кнопке «Действие»,
        // Касым в этом кадре ещё на паузе и не начнёт тот же разговор заново.
        private void LateUpdate()
        {
            if (!IsOpen)
            {
                // Пока было открыто другое окно (пауза, победа), диалог ждал в очереди.
                OpenNextIfFree();
                return;
            }

            bool pressed = tapPending || KeyPressed();
            int choice = choicePending;
            tapPending = false;
            choicePending = NoChoice;

            if (choice != NoChoice)
            {
                Choose(choice);
            }
            else if (pressed && Time.frameCount != openedFrame)
            {
                // Нажатие, открывшее диалог, не должно его тут же пролистать.
                Advance();
            }
        }

        // Тап, клик, «Действие» или Пробел.
        public void Advance()
        {
            if (!IsOpen || IsChoosing)
            {
                return;
            }

            if (IsTyping)
            {
                letters = letterCount;
                textLabel.maxVisibleCharacters = letterCount;
                ShowLineEnd();
            }
            else if (lineIndex < current.Lines.Count - 1)
            {
                lineIndex++;
                ShowLine();
            }
            else
            {
                Finish(NoChoice);
            }
        }

        // Нажали ответ: 0 — первый, 1 — второй.
        public void Choose(int choice)
        {
            if (IsOpen && IsChoosing)
            {
                Finish(choice);
            }
        }

        // «Назад»/Esc: пропустить весь диалог. Если нужно выбрать ответ, пропустить нельзя.
        private void SkipAll()
        {
            if (IsOpen && !HasChoices)
            {
                Finish(NoChoice);
            }
        }

        private bool HasChoices => current.ChoiceKeys.Count >= choiceButtons.Length;

        private bool OnLastLine => lineIndex == current.Lines.Count - 1;

        private void HandleShowDialogue(DialogueData dialogue)
        {
            if (dialogue == null || dialogue.Lines.Count == 0)
            {
                Debug.LogWarning("DialogueWindow: пустой диалог, показывать нечего");
                return;
            }
            queue.Enqueue(dialogue);
            OpenNextIfFree();
        }

        private void OpenNextIfFree()
        {
            if (IsOpen || queue.Count == 0 || UIManager.Instance.Current != UIScreenId.None)
            {
                return;
            }

            wasPaused = GameManager.Instance != null && GameManager.Instance.IsPaused;
            UIManager.Instance.Open(UIScreenId.Dialogue); // пауза и спрятанный HUD
            StartDialogue(queue.Dequeue());
        }

        private void StartDialogue(DialogueData dialogue)
        {
            current = dialogue;
            lineIndex = 0;
            openedFrame = Time.frameCount;
            tapPending = false;
            choicePending = NoChoice;
            volume = SaveSystem.LoadSettings().sfxVolume;
            window.SetActive(true);

            if (HasChoices)
            {
                UIManager.Instance.ClearBackAction(SkipAll);
            }
            else
            {
                UIManager.Instance.SetBackAction(SkipAll);
            }
            ShowLine();
        }

        private void ShowLine()
        {
            DialogueLine line = current.Lines[lineIndex];
            DialogueSpeaker speaker = line.Speaker;

            portrait.enabled = speaker != null && speaker.Portrait != null;
            portrait.sprite = speaker != null ? speaker.Portrait : null;
            nameLabel.text = speaker != null ? LocKey.Get(speaker.NameKey, speaker.NameKey) : "";

            // Весь текст ставим сразу и открываем по буквам: так слова не прыгают между строками.
            textLabel.text = LocKey.Get(line.TextKey, line.TextKey);
            textLabel.maxVisibleCharacters = 0;
            textLabel.ForceMeshUpdate();
            letterCount = textLabel.textInfo.characterCount;
            letters = 0f;
            nextBeepAt = 1;

            choicePanel.SetActive(false);
            nextHint.SetActive(false);
        }

        // Реплика напечатана: после последней показываем ответы, иначе «Дальше».
        private void ShowLineEnd()
        {
            bool choose = OnLastLine && HasChoices;
            nextHint.SetActive(!choose);
            choicePanel.SetActive(choose);
            if (choose)
            {
                FillChoices();
            }
        }

        private void FillChoices()
        {
            for (int i = 0; i < choiceLabels.Length; i++)
            {
                string key = current.ChoiceKeys[i];
                choiceLabels[i].text = LocKey.Get(key, key);
            }
        }

        private void Finish(int choice)
        {
            string id = current.Id;
            current = null;

            if (queue.Count > 0)
            {
                StartDialogue(queue.Dequeue()); // пауза не снимается
            }
            else
            {
                Close();
            }
            // Событие в конце: тот, кто слушает, может сразу показать следующий диалог.
            GameEvents.DialogueEnded(id, choice);
        }

        private void Close()
        {
            window.SetActive(false);
            UIManager.Instance.ClearBackAction(SkipAll);
            if (UIManager.Instance.Current != UIScreenId.Dialogue)
            {
                return;
            }
            UIManager.Instance.Close();
            if (wasPaused && GameManager.Instance != null)
            {
                GameManager.Instance.SetPaused(true); // возвращаем чужую паузу
            }
        }

        private bool KeyPressed()
        {
            if (interact == null && InputSystem.actions != null)
            {
                interact = InputSystem.actions.FindAction("Player/Interact");
            }
            bool action = interact != null && interact.WasPressedThisFrame();
            bool space = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
            return action || space;
        }

        private void Beep()
        {
            DialogueSpeaker speaker = current.Lines[lineIndex].Speaker;
            if (speaker == null || beeps == null || string.IsNullOrEmpty(speaker.BeepId) ||
                !beeps.TryGetBeep(speaker.BeepId, out AudioClip clip))
            {
                return;
            }
            audioSource.pitch = 1f + Random.Range(-BeepPitchSpread, BeepPitchSpread);
            audioSource.PlayOneShot(clip, volume);
            BeepsPlayed++;
        }

        // Смена языка: текущая реплика печатается заново на новом языке.
        private void HandleLanguageChanged(string language)
        {
            if (IsOpen)
            {
                ShowLine();
            }
        }

        // Катсцену пропустили посреди разговора: её реплики больше не нужны.
        private void HandleCutsceneEnd(string cutsceneId) => CloseSilently();

        // Уровень выгрузили посреди разговора.
        private void HandleSceneUnloaded(Scene scene) => CloseSilently();

        // Закрыться без ответа и без DialogueEnded, очередь тоже забыть.
        private void CloseSilently()
        {
            queue.Clear();
            if (IsOpen)
            {
                current = null;
                wasPaused = false;
                Close();
            }
        }
    }
}
