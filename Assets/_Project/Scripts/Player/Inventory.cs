using System.Collections.Generic;
using UnityEngine;

namespace Shal
{
    // Инвентарь Касыма. Другие роли обращаются к нему только через GameEvents.
    public class Inventory : MonoBehaviour
    {
        [SerializeField] private BalanceConfig balance;
        // Что лежит в ячейках с самого начала.
        [SerializeField] private ItemData[] startItems;
        // Все предметы игры: по этому списку находим предмет по id.
        [SerializeField] private ItemData[] allItems;

        private InventorySlot[] slots;

        public IReadOnlyList<InventorySlot> Slots => slots;

        private void Awake()
        {
            slots = new InventorySlot[balance.inventorySlots];
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = new InventorySlot();
            }

            foreach (ItemData item in startItems)
            {
                Add(item, 1);
            }
        }

        private void OnEnable()
        {
            GameEvents.ItemCountRequest = Count;
            GameEvents.AddItemRequest = AddById;
            GameEvents.RemoveItemRequest = Remove;
            GameEvents.UseSlotRequest = UseSlot;
            GameEvents.SlotsRequest = GetSlots;
        }

        private void OnDisable()
        {
            // Если уже появился другой Касым (новый уровень), его подключение не трогаем.
            if (GameEvents.ItemCountRequest?.Target != (object)this)
            {
                return;
            }

            GameEvents.ItemCountRequest = null;
            GameEvents.AddItemRequest = null;
            GameEvents.RemoveItemRequest = null;
            GameEvents.UseSlotRequest = null;
            GameEvents.SlotsRequest = null;
        }

        // UI мог подписаться позже Awake: ещё раз сообщаем о стартовых предметах.
        private void Start() => GameEvents.InventoryChanged();

        // Возвращает, сколько реально поместилось.
        public int Add(ItemData item, int count)
        {
            if (item == null || count <= 0)
            {
                return 0;
            }

            int left = count;

            // Сначала докладываем в неполные стопки этого предмета.
            foreach (InventorySlot slot in slots)
            {
                if (!slot.IsEmpty && slot.item == item)
                {
                    left -= Put(slot, item, left);
                }
            }

            // Остаток — в пустые ячейки.
            foreach (InventorySlot slot in slots)
            {
                if (slot.IsEmpty)
                {
                    left -= Put(slot, item, left);
                }
            }

            int added = count - left;
            if (added > 0)
            {
                GameEvents.InventoryChanged();
            }
            if (left > 0)
            {
                GameEvents.InventoryFull(item.id);
            }

            return added;
        }

        // Убирает только если хватает всего количества.
        public bool Remove(string id, int count)
        {
            if (count <= 0 || Count(id) < count)
            {
                return false;
            }

            // С конца: так первыми пустеют неполные стопки.
            for (int i = slots.Length - 1; i >= 0 && count > 0; i--)
            {
                InventorySlot slot = slots[i];
                if (slot.IsEmpty || slot.item.id != id)
                {
                    continue;
                }

                int taken = Mathf.Min(slot.count, count);
                slot.count -= taken;
                count -= taken;

                if (slot.count == 0)
                {
                    slot.item = null;
                }
            }

            GameEvents.InventoryChanged();
            return true;
        }

        public int Count(string id)
        {
            int total = 0;
            foreach (InventorySlot slot in slots)
            {
                if (!slot.IsEmpty && slot.item.id == id)
                {
                    total += slot.count;
                }
            }
            return total;
        }

        // Только сообщает, что предмет использовали. Тратит его тот, кто слушает.
        public void UseSlot(int index)
        {
            if (index < 0 || index >= slots.Length || slots[index].IsEmpty)
            {
                return;
            }

            GameEvents.ItemUsed(slots[index].item.id);
        }

        // Кладёт в ячейку, сколько влезает, и возвращает это число.
        private static int Put(InventorySlot slot, ItemData item, int count)
        {
            int current = slot.IsEmpty ? 0 : slot.count;
            int moved = Mathf.Min(item.maxStack - current, count);
            if (moved <= 0)
            {
                return 0;
            }

            slot.item = item;
            slot.count = current + moved;
            return moved;
        }

        private int AddById(string id, int count)
        {
            foreach (ItemData item in allItems)
            {
                if (item.id == id)
                {
                    return Add(item, count);
                }
            }

            Debug.LogWarning("Inventory: нет предмета с id " + id);
            return 0;
        }

        private IReadOnlyList<InventorySlot> GetSlots() => slots;
    }
}
