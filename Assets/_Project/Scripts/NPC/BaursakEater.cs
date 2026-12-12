using UnityEngine;

namespace Shal
{
    // Баурсак (A39): второй тап по ячейке съедает один и лечит 3 здоровья.
    // Обычный статический класс: сам подписывается при запуске игры, в сцены ставить нечего.
    public static class BaursakEater
    {
        private const string ItemId = "ITEM_Baursak";
        private const int HealAmount = 3;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            // Сначала отписка: статическое событие живёт между запусками Play.
            GameEvents.OnItemUsed -= HandleItemUsed;
            GameEvents.OnItemUsed += HandleItemUsed;
        }

        private static void HandleItemUsed(string itemId)
        {
            if (itemId == ItemId && GameEvents.RemoveItem(ItemId, 1))
            {
                GameEvents.HealPlayer(HealAmount);
            }
        }
    }
}
