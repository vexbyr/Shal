using System;

namespace Shal
{
    // Одна ячейка инвентаря. Менять её может только Inventory, остальные — только читать.
    [Serializable]
    public class InventorySlot
    {
        public ItemData item;
        public int count;
        // A40: эту ячейку игрок выбрал тапом (рамка на экране). Ставит только Inventory.
        public bool selected;

        public bool IsEmpty => item == null || count <= 0;
    }
}
