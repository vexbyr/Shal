using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace Shal
{
    // Один на всю игру. Помнит, какой экран открыт, ставит игру на паузу
    // и слушает кнопку «Назад» на Android (в Input System это Escape).
    // В сцены его ставить не нужно: он создаётся сам, когда его спросит первый экран.
    public class UIManager : MonoBehaviour
    {
        private static UIManager instance;

        public static UIManager Instance
        {
            get
            {
                if (instance == null)
                {
                    var holder = new GameObject("UIManager");
                    DontDestroyOnLoad(holder);
                    instance = holder.AddComponent<UIManager>();
                }
                return instance;
            }
        }

        // Для OnDisable экранов: при выходе из игры UIManager уже могли удалить,
        // и обращение к Instance создало бы новый объект на пустом месте.
        public static bool Exists => instance != null;

        public UIScreenId Current { get; private set; }

        // Экраны подписываются и по этому событию показывают или прячут себя.
        public event Action Changed;

        private bool hasPlayer;
        private bool inCutscene;
        private int pauseScreens;
        private Action backAction; // окно поверх паузы или меню (настройки, подтверждение)

        // Можно ли сейчас открыть паузу: идёт уровень, Касым жив, не катсцена
        // и игру не остановил кто-то другой (мини-игра).
        public bool CanPause =>
            Current == UIScreenId.None && hasPlayer && !inCutscene && GameEvents.GetPlayerHealth() > 0 &&
            !(GameManager.Instance != null && GameManager.Instance.IsPaused);

        private void Awake()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            SceneManager.sceneUnloaded += HandleSceneUnloaded;
            GameEvents.OnCutsceneStart += HandleCutsceneStart;
            GameEvents.OnCutsceneEnd += HandleCutsceneEnd;
            FindPlayer();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneUnloaded -= HandleSceneUnloaded;
            GameEvents.OnCutsceneStart -= HandleCutsceneStart;
            GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            // Сначала закрывается самое верхнее окошко, а не вся пауза.
            if (backAction != null)
            {
                backAction();
            }
            else if (Current == UIScreenId.Pause)
            {
                Close();
            }
            else if (pauseScreens > 0 && CanPause)
            {
                Open(UIScreenId.Pause);
            }
        }

        // Без экрана паузы в игре «Назад» ничего не делает, чтобы игра не замерла без кнопок.
        public void AddPauseScreen() => pauseScreens++;

        public void RemovePauseScreen() => pauseScreens--;

        // Что сделает «Назад», пока открыто окошко поверх меню или паузы.
        public void SetBackAction(Action close) => backAction = close;

        public void ClearBackAction(Action close)
        {
            if (backAction == close)
            {
                backAction = null;
            }
        }

        public void Open(UIScreenId screen)
        {
            Current = screen;
            SetPaused(true);
            ShowGameplayUi(false);
            Changed?.Invoke();
        }

        public void Close()
        {
            if (Current == UIScreenId.None)
            {
                return;
            }
            Current = UIScreenId.None;
            SetPaused(false);
            ShowGameplayUi(true);
            Changed?.Invoke();
        }

        // Без EventSystem нажатия на кнопки не доходят. Обычно его уже создали
        // экранные кнопки (TouchControls), это запасной вариант.
        public static void EnsureEventSystem(Transform parent)
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var holder = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                holder.transform.SetParent(parent, false);
            }
        }

        private static void SetPaused(bool paused)
        {
            // Нажатая кнопка остаётся «выбранной», и пробел (атака) нажал бы её ещё раз.
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetPaused(paused);
            }
            else
            {
                Time.timeScale = paused ? 0f : 1f; // тестовая сцена без GameManager
            }
        }

        // HUD и экранные кнопки прячем, выключая только их Canvas:
        // их собственная логика «когда показываться» остаётся нетронутой.
        private static void ShowGameplayUi(bool visible)
        {
            foreach (HudController hud in FindObjectsByType<HudController>(FindObjectsSortMode.None))
            {
                ShowCanvases(hud, visible);
            }
            foreach (TouchControls touch in FindObjectsByType<TouchControls>(FindObjectsSortMode.None))
            {
                ShowCanvases(touch, visible);
            }
        }

        // Все Canvas внутри: у ячеек инвентаря свой вложенный Canvas, он не прячется вместе с корневым.
        private static void ShowCanvases(Component root, bool visible)
        {
            foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
            {
                canvas.enabled = visible;
            }
        }

        private void FindPlayer() => hasPlayer = FindAnyObjectByType<PlayerController>() != null;

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            FindPlayer();
            ShowGameplayUi(Current == UIScreenId.None);
        }

        private void HandleSceneUnloaded(Scene scene)
        {
            FindPlayer();
            if (!hasPlayer)
            {
                inCutscene = false;
            }

            // Уровень выгрузили, пока была открыта пауза или поражение: экран больше не нужен.
            // Экран победы остаётся: за ним как раз грузится следующий уровень.
            if (Current == UIScreenId.Pause || Current == UIScreenId.Lose)
            {
                Close();
            }
        }

        private void HandleCutsceneStart(string cutsceneId) => inCutscene = true;

        private void HandleCutsceneEnd(string cutsceneId) => inCutscene = false;
    }
}
