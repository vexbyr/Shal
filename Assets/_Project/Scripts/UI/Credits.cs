using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shal
{
    // Титры (задача B9, GDD «Финал»): после катсцены CS_10_Found снизу вверх едут название игры,
    // «В ролях» — Касым, Орлик и ВСЕ овцы с именами, которые дал игрок (потерянные — серым), затем команда.
    // В сцены ставить не нужно: префаб Resources/UI_Credits создаётся сам, когда закончилась CS_10.
    // Кнопка «В меню» (и «Назад» / Esc) — в главное меню.
    public class Credits : MonoBehaviour
    {
        private const string PrefabName = "UI_Credits";
        private const string FinalCutscene = "CS_10_Found";
        private const string MenuScene = "SCN_Menu";

        [SerializeField] private RectTransform viewport;
        [SerializeField] private RectTransform content;
        [SerializeField] private TMP_Text lineTemplate;
        [SerializeField] private Button menuButton;
        [SerializeField] private float speed = 90f; // сколько точек холста в секунду
        [SerializeField] private string teamName = "Daniel Game Corporation";
        [SerializeField] private string[] teamMembers =
            { "Балтабай Алмасбек", "Мейрам Даниял", "Айтқали Ұлықпан", "Zhogibek Dariya" }; // как в README;
        [SerializeField] private Color headerColor = new Color(1f, 0.878f, 0.541f);    // #FFE08A
        [SerializeField] private Color textColor = new Color(0.957f, 0.965f, 0.973f);  // #F4F6F8
        [SerializeField] private Color lostColor = new Color(0.541f, 0.541f, 0.561f);  // серый: овца погибла

        private static Credits instance;
        private bool finished;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;
            instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init() => GameEvents.OnCutsceneEnd += HandleCutsceneEnd;

        private static void HandleCutsceneEnd(string cutsceneId)
        {
            if (cutsceneId == FinalCutscene)
            {
                Show();
            }
        }

        // Показать титры. Можно вызвать и вручную (например, из меню «Титры»).
        public static void Show()
        {
            if (instance != null)
            {
                return;
            }
            GameObject prefab = Resources.Load<GameObject>(PrefabName);
            if (prefab == null)
            {
                Debug.LogWarning("Credits: нет префаба Resources/" + PrefabName);
                return;
            }
            GameObject go = Instantiate(prefab);
            go.name = PrefabName;
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (instance != null)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            lineTemplate.gameObject.SetActive(false);
        }

        private void Start()
        {
            UIManager.EnsureEventSystem(transform);
            menuButton.onClick.AddListener(GoToMenu);
            Fill();

            // Игра на паузе, HUD спрятан, Esc / «Назад» = «В меню».
            UIManager.Instance.Changed += KeepOnTop;
            UIManager.Instance.Open(UIScreenId.Credits);
            UIManager.Instance.SetBackAction(GoToMenu);

            // Content прицеплен верхним краем к низу экрана: y = 0 — титры ещё под экраном.
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            content.anchoredPosition = Vector2.zero;
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
            if (UIManager.Exists)
            {
                UIManager.Instance.Changed -= KeepOnTop;
            }
        }

        // После CS_10 окно «Победа» открывается на кадр позже титров (ResultScreen ждёт конец катсцены)
        // и встало бы поверх них. Возвращаем экран титров — окно победы само спрячется (ResultScreen.Refresh).
        private void KeepOnTop()
        {
            if (UIManager.Instance.Current == UIScreenId.Win)
            {
                UIManager.Instance.Open(UIScreenId.Credits);
            }
        }

        // Время «настоящее»: игра на паузе (timeScale = 0), а титры едут.
        private void Update()
        {
            if (finished)
            {
                return;
            }
            // Стоп, когда последняя строка поднялась до середины экрана.
            float end = content.rect.height + viewport.rect.height * 0.5f;
            Vector2 position = content.anchoredPosition;
            position.y = Mathf.Min(position.y + speed * Time.unscaledDeltaTime, end);
            content.anchoredPosition = position;
            finished = position.y >= end;
        }

        private void Fill()
        {
            Line(LocKey.Get("LOC_Menu_Title", "ҚАРТ"), 96, headerColor);
            Line(LocKey.Get("LOC_Credits_Based", "По мотивам фильма \"Шал\""), 32, textColor);
            Gap();

            Line(LocKey.Get("LOC_Credits_Cast", "В ролях"), 56, headerColor);
            Line(LocKey.Get("LOC_Credits_Kasym", "Касым"), 44, textColor);
            Line(LocKey.Get("LOC_Credits_Orlik", "Орлик"), 44, textColor);
            Gap();

            // Овцы — с номером на боку, как игрок их пометил в уровне 1.
            GameData data = GameManager.Instance != null ? GameManager.Instance.Data : null;
            if (data != null && data.sheep.Count > 0)
            {
                Line(LocKey.Get("LOC_Credits_Flock", "Отара"), 56, headerColor);
                foreach (SheepRecord sheep in data.sheep)
                {
                    if (string.IsNullOrEmpty(sheep.name))
                    {
                        continue;
                    }
                    string text = sheep.number > 0 ? sheep.number + ". " + sheep.name : sheep.name;
                    Line(text, 44, sheep.isAlive ? textColor : lostColor);
                }
                Gap();
            }

            Line(LocKey.Get("LOC_Credits_Team", "Команда"), 56, headerColor);
            Line(teamName, 40, textColor);
            foreach (string member in teamMembers)
            {
                Line(member, 40, textColor);
            }
            Gap();
            Line(LocKey.Get("LOC_Credits_Thanks", "Спасибо!"), 56, headerColor);
        }

        private void Line(string text, float size, Color color)
        {
            TMP_Text line = Instantiate(lineTemplate, content);
            line.text = text;
            line.fontSize = size;
            line.color = color;
            line.gameObject.SetActive(true);
        }

        private void Gap() => Line(".", 64, Color.clear); // невидимая строка-отступ между блоками

        private void GoToMenu()
        {
            UIManager.Instance.ClearBackAction(GoToMenu);
            UIManager.Instance.Close();
            Destroy(gameObject);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.LoadScene(MenuScene);
            }
            else
            {
                // Так бывает, только если уровень запущен прямо из редактора без SCN_Persistent.
                Debug.LogWarning("Credits: нет GameManager — меню не загрузить");
            }
        }
    }
}
