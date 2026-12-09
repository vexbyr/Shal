using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shal
{
    // MG_MarkSheep (уровень 1): дать овце номер и имя.
    // Окно UI_NameSheep (роль 4): поле «№», поле «Имя», кнопки «Случайное имя» и «Готово».
    // Проиграть нельзя: пустое имя заменяется случайным.
    public class MarkSheepGame : MiniGameBase
    {
        public const int MinNumber = 1;
        public const int MaxNumber = 99;
        public const int MaxNameLength = 12;

        private static readonly string[] RandomNames =
        {
            "Пеле", "Гарринча", "Ривелино", "Сантос", "Зико", "Кака", "Ромарио", "Бебето"
        };

        // На сцене одна такая мини-игра. Овцы — префабы, ссылку на объект сцены им не дать,
        // поэтому они находят её через Current.
        public static MarkSheepGame Current { get; private set; }

        [SerializeField] private string paintItemId = "ITEM_Paint";

        // Помеченные на этом уровне. Нужно, когда сцена запущена без GameManager (проверка в редакторе).
        private readonly HashSet<int> markedHere = new HashSet<int>();

        // Какую овцу сейчас метим (её Index из SheepAgent).
        public int SheepIndex { get; private set; }

        // Всё сразу одним событием — удобно окну; остальные слушают GameEvents.
        public event Action<int, int, string> SheepNamed; // индекс, номер, имя

        private void OnEnable() => Current = this;

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Current == this)
            {
                Current = null;
            }
        }

        // Вызывает овца, когда Касым нажал «Действие» рядом с ней.
        public void OpenFor(int sheepIndex)
        {
            if (IsOpen || IsMarked(sheepIndex))
            {
                return;
            }

            SheepIndex = sheepIndex;
            Open();
        }

        // Метить можно только с ведром краски.
        protected override bool CanOpen() => GameEvents.GetItemCount(paintItemId) > 0;

        public bool HasPaint() => CanOpen();

        // Овца помечена, если у неё уже есть имя в данных прохождения.
        public static bool IsMarked(int sheepIndex)
        {
            if (Current != null && Current.markedHere.Contains(sheepIndex))
            {
                return true;
            }
            if (GameManager.Instance == null)
            {
                return false;
            }

            SheepRecord record = GameManager.Instance.Data.sheep.Find(s => s.index == sheepIndex);
            return record != null && !string.IsNullOrEmpty(record.name);
        }

        // Для кнопки «Случайное имя».
        public string RandomName() => RandomNames[UnityEngine.Random.Range(0, RandomNames.Length)];

        // Кнопка «Готово». Неверный номер прижимается к 1–99, имя обрезается до 12 букв.
        public void Submit(int number, string sheepName)
        {
            if (!IsOpen)
            {
                return;
            }

            number = Mathf.Clamp(number, MinNumber, MaxNumber);
            sheepName = CleanName(sheepName);

            markedHere.Add(SheepIndex);
            SheepNamed?.Invoke(SheepIndex, number, sheepName);
            GameEvents.SheepNumbered(SheepIndex, number);
            GameEvents.SheepMarked(SheepIndex, sheepName);
            Succeed();
        }

        private string CleanName(string sheepName)
        {
            sheepName = sheepName == null ? "" : sheepName.Trim();

            if (sheepName.Length == 0)
            {
                return RandomName();
            }

            return sheepName.Length > MaxNameLength ? sheepName.Substring(0, MaxNameLength) : sheepName;
        }
    }
}
