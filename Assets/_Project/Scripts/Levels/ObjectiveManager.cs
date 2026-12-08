using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shal
{
    // Список целей уровня. Один на сцену уровня.
    // Когда цель выполнена — GameEvents.ObjectiveDone(id).
    // Когда выполнены все — событие AllDone (его слушает LevelController).
    public class ObjectiveManager : MonoBehaviour
    {
        [SerializeField] private List<Objective> objectives = new List<Objective>();

        public IReadOnlyList<Objective> Objectives => objectives;
        public bool AllObjectivesDone { get; private set; }

        public event Action AllDone;

        private void OnEnable()
        {
            GameEvents.OnSheepMarked += HandleSheepMarked;
            GameEvents.OnFireLit += HandleFireLit;
            GameEvents.OnInventoryChanged += HandleInventoryChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnSheepMarked -= HandleSheepMarked;
            GameEvents.OnFireLit -= HandleFireLit;
            GameEvents.OnInventoryChanged -= HandleInventoryChanged;
        }

        // Продвинуть цель на amount шагов (вызывают ObjectiveTrigger, мини-игры).
        public void AddProgress(string id, int amount = 1)
        {
            Objective objective = Find(id);
            if (objective == null)
            {
                Debug.LogWarning($"ObjectiveManager: цели {id} нет в списке");
                return;
            }
            SetProgress(objective, objective.progress + amount);
        }

        // Сразу выполнить цель целиком.
        public void Complete(string id)
        {
            Objective objective = Find(id);
            if (objective != null)
            {
                SetProgress(objective, objective.required);
            }
        }

        public bool IsDone(string id) => Find(id)?.done ?? false;

        private Objective Find(string id) => objectives.Find(o => o.id == id);

        private void SetProgress(Objective objective, int value)
        {
            // Выполненная цель больше не меняется (выбросил палку — цель всё равно засчитана).
            if (objective.done)
            {
                return;
            }

            objective.progress = Mathf.Clamp(value, 0, objective.required);
            if (objective.progress < objective.required)
            {
                return;
            }

            objective.done = true;
            GameEvents.ObjectiveDone(objective.id);
            CheckAllDone();
        }

        private void CheckAllDone()
        {
            if (AllObjectivesDone || !objectives.TrueForAll(o => o.done))
            {
                return;
            }

            AllObjectivesDone = true;
            AllDone?.Invoke();
        }

        // Автоматические цели: сами слушают события других ролей.
        private void HandleSheepMarked(int index, string sheepName) => AddProgressBySource(ObjectiveSource.SheepMarked);

        private void HandleFireLit(Vector2 position) => AddProgressBySource(ObjectiveSource.FireLit);

        private void AddProgressBySource(ObjectiveSource source)
        {
            foreach (Objective objective in objectives)
            {
                if (objective.source == source)
                {
                    SetProgress(objective, objective.progress + 1);
                }
            }
        }

        private void HandleInventoryChanged()
        {
            foreach (Objective objective in objectives)
            {
                if (objective.source == ObjectiveSource.ItemCount)
                {
                    SetProgress(objective, GameEvents.GetItemCount(objective.itemId));
                }
            }
        }
    }
}
