using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shal
{
    // Окно UI_NameSheep (MG_MarkSheep, уровень 1): игрок вводит номер овцы 1–99 и имя до 12 букв.
    // Вся логика — в MarkSheepGame (роль 3). Окно только показывает её состояние и вызывает
    // Submit() и Close(). Пустое имя логика заменит случайным, поэтому кнопка «Готово» доступна
    // только при правильном номере.
    public class NameSheepWindow : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_InputField numberField;
        [SerializeField] private TMP_InputField nameField;
        [SerializeField] private Button randomButton;
        [SerializeField] private Button doneButton;
        [SerializeField] private Button backButton;
        // Необязательно: если пусто, мини-игру найдём в сцене (она стоит на уровне, а не в SCN_Persistent).
        [SerializeField] private MarkSheepGame game;

        private const float SearchInterval = 0.5f;
        private float nextSearch;
        private bool wasOpen;
        private System.Action backAction;

        private void Awake()
        {
            backAction = CloseGame;

            // Номер — цифровая клавиатура на телефоне, имя — обычная с ограничением длины.
            numberField.contentType = TMP_InputField.ContentType.IntegerNumber;
            numberField.characterLimit = 2;
            nameField.contentType = TMP_InputField.ContentType.Standard;
            nameField.characterLimit = MarkSheepGame.MaxNameLength;

            numberField.onValueChanged.AddListener(_ => RefreshDoneButton());
            randomButton.onClick.AddListener(FillRandomName);
            doneButton.onClick.AddListener(Submit);
            backButton.onClick.AddListener(CloseGame);
        }

        private void Start()
        {
            UIManager.EnsureEventSystem(transform);
            panel.SetActive(false);
        }

        private void Update()
        {
            FindGameIfMissing();

            bool open = game != null && game.IsOpen;
            if (open == wasOpen)
            {
                return;
            }

            wasOpen = open;
            panel.SetActive(open);
            if (open)
            {
                ClearFields();
                // Android «Назад» закрывает окно мини-игры, а не открывает паузу.
                UIManager.Instance.SetBackAction(backAction);
            }
            else
            {
                UIManager.Instance.ClearBackAction(backAction);
            }
        }

        private void FindGameIfMissing()
        {
            if (game != null || Time.unscaledTime < nextSearch)
            {
                return;
            }
            nextSearch = Time.unscaledTime + SearchInterval;
            game = FindAnyObjectByType<MarkSheepGame>();
        }

        private void ClearFields()
        {
            numberField.text = "";
            nameField.text = "";
            RefreshDoneButton();
        }

        private bool HasValidNumber() =>
            int.TryParse(numberField.text, out int number)
            && number >= MarkSheepGame.MinNumber
            && number <= MarkSheepGame.MaxNumber;

        private void RefreshDoneButton() => doneButton.interactable = HasValidNumber();

        private void FillRandomName()
        {
            if (game != null)
            {
                nameField.text = game.RandomName();
            }
        }

        private void Submit()
        {
            if (game == null || !HasValidNumber())
            {
                return;
            }
            // Успех: логика сама закроет игру, Update спрячет окно.
            game.Submit(int.Parse(numberField.text), nameField.text);
        }

        private void CloseGame()
        {
            if (game != null)
            {
                game.Close();
            }
        }
    }
}
