using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shal
{
    // Подсказка над инвентарём: что сделает кнопка «Действие», если нажать её сейчас.
    // На компьютере перед словом показываем клавишу: «[E] Взять». На телефоне — просто «Взять».
    // PlayerInteractor присылает ключ перевода через GameEvents.OnInteractTargetChanged,
    // пустой ключ значит «цели нет». Сам скрипт стоит на корне HUD и слушает события всегда,
    // а плашку (panel) включает и выключает: так мы не пропустим событие, пока HUD спрятан.
    public class InteractPrompt : MonoBehaviour
    {
        [SerializeField] private GameObject panel; // плашка с текстом
        [SerializeField] private TMP_Text label;

        private string key = "";
        private bool inCutscene;
        private string keyName;      // «E», берём из настроек ввода один раз
        private bool keyNameLoaded;

        private void OnEnable()
        {
            GameEvents.OnInteractTargetChanged += HandleTargetChanged;
            GameEvents.OnLanguageChanged += HandleLanguageChanged;
            GameEvents.OnCutsceneStart += HandleCutsceneStart;
            GameEvents.OnCutsceneEnd += HandleCutsceneEnd;
            Refresh();
        }

        private void OnDisable()
        {
            GameEvents.OnInteractTargetChanged -= HandleTargetChanged;
            GameEvents.OnLanguageChanged -= HandleLanguageChanged;
            GameEvents.OnCutsceneStart -= HandleCutsceneStart;
            GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;
        }

        // Пауза и окна меняют UIManager.Current без события, поэтому проверяем каждый кадр (это дёшево).
        private void Update()
        {
            bool show = !string.IsNullOrEmpty(key) && !inCutscene && UIManager.Instance.Current == UIScreenId.None;
            if (panel.activeSelf != show)
            {
                panel.SetActive(show);
                if (show)
                {
                    ShowText();
                }
            }
        }

        private void HandleTargetChanged(string promptKey)
        {
            key = promptKey ?? "";
            Refresh();
        }

        private void HandleLanguageChanged(string language) => ShowText();

        private void HandleCutsceneStart(string cutsceneId)
        {
            inCutscene = true;
            Refresh();
        }

        private void HandleCutsceneEnd(string cutsceneId)
        {
            inCutscene = false;
            Refresh();
        }

        private void Refresh()
        {
            if (!string.IsNullOrEmpty(key))
            {
                ShowText();
            }
            Update();
        }

        private void ShowText()
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            string text = LocKey.Get(key, key);
            string keyboardKey = Application.isMobilePlatform ? null : GetKeyboardKeyName();
            label.text = string.IsNullOrEmpty(keyboardKey) ? text : $"[{keyboardKey}] {text}";
        }

        // Название клавиши берём из действия Player/Interact, а не пишем «E» вручную:
        // если клавишу поменяют в настройках ввода, подсказка поменяется сама.
        private string GetKeyboardKeyName()
        {
            if (keyNameLoaded)
            {
                return keyName;
            }
            keyNameLoaded = true;
            keyName = "E";

            InputAction action = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Interact") : null;
            if (action == null)
            {
                return keyName;
            }

            foreach (InputBinding binding in action.bindings)
            {
                if (!binding.isComposite && binding.effectivePath.StartsWith("<Keyboard>"))
                {
                    keyName = InputControlPath.ToHumanReadableString(
                        binding.effectivePath, InputControlPath.HumanReadableStringOptions.OmitDevice);
                    break;
                }
            }
            return keyName;
        }
    }
}
