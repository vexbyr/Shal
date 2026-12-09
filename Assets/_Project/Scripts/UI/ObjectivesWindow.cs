using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shal
{
    // Окно «Цели» по кнопке-значку: весь список целей уровня, игра на паузе.
    // Выполненные — с галочкой и зачёркнуты, текущая — обычным текстом,
    // будущие спрятаны за «???», чтобы не раскрывать сюжет заранее.
    public class ObjectivesWindow : MonoBehaviour
    {
        [SerializeField] private GameObject window;
        [SerializeField] private Button closeButton;
        [SerializeField] private ObjectiveRowView rowTemplate; // образец строки, сам не показывается

        private readonly List<ObjectiveRowView> rows = new List<ObjectiveRowView>();

        private void Awake()
        {
            closeButton.onClick.AddListener(Close);
            rowTemplate.Hide();
        }

        private void OnEnable()
        {
            UIManager.Instance.Changed += Refresh;
            GameEvents.OnLanguageChanged += HandleLanguageChanged;
            Refresh();
        }

        private void OnDisable()
        {
            GameEvents.OnLanguageChanged -= HandleLanguageChanged;
            if (!UIManager.Exists)
            {
                return;
            }
            UIManager.Instance.Changed -= Refresh;
            UIManager.Instance.ClearBackAction(Close);
        }

        private void Start() => UIManager.EnsureEventSystem(transform);

        // Вызывает кнопка-значок (ObjectivesLine). Открываем только тогда, когда можно и паузу.
        public void Open()
        {
            if (!UIManager.Instance.CanPause)
            {
                return;
            }
            UIManager.Instance.Open(UIScreenId.Objectives); // ставит игру на паузу и прячет HUD
            UIManager.Instance.SetBackAction(Close);         // «Назад» на Android закрывает окно
        }

        private void Close()
        {
            UIManager.Instance.ClearBackAction(Close);
            UIManager.Instance.Close();
        }

        private bool IsOpen => UIManager.Instance.Current == UIScreenId.Objectives;

        private void Refresh()
        {
            window.SetActive(IsOpen);
            if (IsOpen)
            {
                Fill();
            }
        }

        private void HandleLanguageChanged(string language)
        {
            if (IsOpen)
            {
                Fill();
            }
        }

        // Строки берём заново при каждом открытии: цели могли выполниться за это время.
        private void Fill()
        {
            ObjectiveManager manager = FindAnyObjectByType<ObjectiveManager>();
            Objective current = ObjectivesText.Current(manager);
            int count = manager != null ? manager.Objectives.Count : 0;

            for (int i = 0; i < count; i++)
            {
                Objective objective = manager.Objectives[i];
                ObjectiveRowView row = GetRow(i);

                if (objective.done)
                {
                    row.Show(ObjectivesText.Crossed(objective), true);
                }
                else if (objective == current)
                {
                    row.Show(ObjectivesText.Line(objective), false);
                }
                else
                {
                    // Текущая — первая невыполненная, значит, все остальные невыполненные идут после неё.
                    row.Show(ObjectivesText.Hidden, false);
                }
            }

            // Лишние строки от прошлого уровня прячем.
            for (int i = count; i < rows.Count; i++)
            {
                rows[i].Hide();
            }
        }

        // Строки создаются один раз из образца и потом используются снова.
        private ObjectiveRowView GetRow(int index)
        {
            while (rows.Count <= index)
            {
                rows.Add(Instantiate(rowTemplate, rowTemplate.transform.parent));
            }
            return rows[index];
        }
    }
}
