using System;

namespace Shal
{
    // Одна ячейка инвентаря. Менять её может только Inventory, остальные — только читать.
    [Serializable]
    public class InventorySlot
    {
        public ItemData item;
        public int count;

        public bool IsEmpty => item == null || count <= 0;
    }
}
