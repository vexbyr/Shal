using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shal
{
    // Все события игры в одном месте (docs/GDD.md, таблица «События»).
    // Слушать:  GameEvents.OnPlayerDied += MyMethod;   (в OnEnable)
    // Отписаться: GameEvents.OnPlayerDied -= MyMethod; (в OnDisable)
    // Вызвать:  GameEvents.PlayerDied();
    public static class GameEvents
    {
        // Овцы
        public static event Action<int, string> OnSheepMarked;
        public static event Action<int> OnSheepDied;
        public static event Action<int> OnSheepLost;
        public static event Action<int> OnSheepReturned;
        public static event Action<int, int> OnSheepNumbered; // индекс овцы, номер 1–99

        // Касым
        public static event Action<int> OnPlayerDamaged;
        public static event Action OnPlayerDied;
        public static event Action<float> OnColdChanged;
        public static event Action OnPlayerRestored; // здоровье и холод сброшены (чекпоинт)
        public static event Action<string> OnKasymAction; // разовая анимация: "Kneel"
        public static event Action<int> OnHealPlayer; // лечение: сколько здоровья добавить

        // Погода: от неё зависит, как быстро растёт холод
        public static event Action<WeatherType> OnWeatherChanged;

        // Инвентарь
        public static event Action OnInventoryChanged;
        public static event Action<string> OnItemUsed;
        public static event Action<string> OnInventoryFull; // не всё поместилось

        // Кнопка «Действие»
        public static event Action<string> OnInteractTargetChanged;
        public static event Action<float> OnInteractHoldProgress;

        // Уровни и огонь
        public static event Action<string> OnObjectiveDone;
        public static event Action<int> OnLevelComplete;
        public static event Action<int> OnLevelFailed;
        public static event Action<Vector2> OnFireLit;

        // Катсцены, облачка, язык
        public static event Action<string> OnCutsceneStart;
        public static event Action<string> OnCutsceneEnd;
        public static event Action<Transform, BubbleType, string[], string> OnShowBubble;
        public static event Action<string> OnLanguageChanged;

        // Диалоги: показать разговор; номер ответа −1 — ответов не было, 0 или 1 — какой нажали
        public static event Action<DialogueData> OnShowDialogue;
        public static event Action<string, int> OnDialogueEnded;

        // C# разрешает вызывать событие только внутри его класса,
        // поэтому у каждого события есть метод для вызова.
        public static void SheepMarked(int index, string name) => OnSheepMarked?.Invoke(index, name);
        public static void SheepDied(int index) => OnSheepDied?.Invoke(index);
        public static void SheepLost(int index) => OnSheepLost?.Invoke(index);
        public static void SheepReturned(int index) => OnSheepReturned?.Invoke(index);
        public static void SheepNumbered(int index, int number) => OnSheepNumbered?.Invoke(index, number);

        public static void PlayerDamaged(int hp) => OnPlayerDamaged?.Invoke(hp);
        public static void PlayerDied() => OnPlayerDied?.Invoke();
        public static void ColdChanged(float value) => OnColdChanged?.Invoke(value);
        public static void HealPlayer(int amount) => OnHealPlayer?.Invoke(amount);
        public static void KasymAction(string action) => OnKasymAction?.Invoke(action);
        // Вызывают уровни (роль 3) или катсцена CS_03 (роль 4).
        public static void WeatherChanged(WeatherType weather) => OnWeatherChanged?.Invoke(weather);

        // Запросы к здоровью. Поля заполняет только PlayerHealth.
        public static Action<int> DamagePlayerRequest;
        public static Func<int> PlayerHealthRequest;

        // Без игрока в сцене ничего не ломается: урон пропадает, здоровье = 0.
        public static void DamagePlayer(int amount) => DamagePlayerRequest?.Invoke(amount);
        public static int GetPlayerHealth() => PlayerHealthRequest?.Invoke() ?? 0;
        // Полное здоровье и холод 0: сигнал получают и PlayerHealth, и ColdSystem.
        public static void RestorePlayer() => OnPlayerRestored?.Invoke();

        public static void InventoryChanged() => OnInventoryChanged?.Invoke();
        public static void ItemUsed(string itemId) => OnItemUsed?.Invoke(itemId);
        public static void InventoryFull(string itemId) => OnInventoryFull?.Invoke(itemId);

        // Запросы к инвентарю: это не события, у них есть ответ.
        // Поля заполняет только Inventory, все остальные вызывают методы ниже.
        public static Func<string, int> ItemCountRequest;
        public static Func<string, int, int> AddItemRequest;
        public static Func<string, int, bool> RemoveItemRequest;
        public static Action<int> UseSlotRequest;
        public static Func<IReadOnlyList<InventorySlot>> SlotsRequest;

        // Если инвентаря в сцене нет, методы ничего не ломают: 0, false или пустой список.
        public static int GetItemCount(string id) => ItemCountRequest?.Invoke(id) ?? 0;
        public static int AddItem(string id, int count) => AddItemRequest?.Invoke(id, count) ?? 0;
        public static bool RemoveItem(string id, int count) => RemoveItemRequest?.Invoke(id, count) ?? false;
        public static void UseInventorySlot(int index) => UseSlotRequest?.Invoke(index);
        public static IReadOnlyList<InventorySlot> GetInventorySlots() =>
            SlotsRequest?.Invoke() ?? Array.Empty<InventorySlot>();

        public static void InteractTargetChanged(string promptKey) => OnInteractTargetChanged?.Invoke(promptKey);
        public static void InteractHoldProgress(float progress) => OnInteractHoldProgress?.Invoke(progress);

        public static void ObjectiveDone(string id) => OnObjectiveDone?.Invoke(id);
        public static void LevelComplete(int level) => OnLevelComplete?.Invoke(level);
        public static void LevelFailed(int level) => OnLevelFailed?.Invoke(level);
        public static void FireLit(Vector2 position) => OnFireLit?.Invoke(position);

        public static void CutsceneStart(string cutsceneId) => OnCutsceneStart?.Invoke(cutsceneId);
        public static void CutsceneEnd(string cutsceneId) => OnCutsceneEnd?.Invoke(cutsceneId);
        public static void ShowBubble(Transform who, BubbleType type, string[] icons, string beepId) =>
            OnShowBubble?.Invoke(who, type, icons, beepId);
        public static void LanguageChanged(string language) => OnLanguageChanged?.Invoke(language);
        public static void ShowDialogue(DialogueData dialogue) => OnShowDialogue?.Invoke(dialogue);
        public static void DialogueEnded(string id, int choice) => OnDialogueEnded?.Invoke(id, choice);
    }
}
