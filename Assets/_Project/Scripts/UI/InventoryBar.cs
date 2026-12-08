using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Shal
{
    // Полоса из 5 ячеек: берёт предметы из инвентаря и мигает, когда нет места.
    public class InventoryBar : MonoBehaviour
    {
        [SerializeField] private InventorySlotView[] cells;
        [SerializeField] private Color cellColor = new Color32(0x1F, 0x27, 0x40, 0xFF);
        [SerializeField] private Color fullColor = new Color32(0xC2, 0x30, 0x2E, 0xFF);
        [SerializeField] private float flashSeconds = 0.4f;

        // Цвета заглушек, пока нет иконок: id и цвет стоят под одним номером.
        [SerializeField] private string[] placeholderIds;
        [SerializeField] private Color[] placeholderColors;
        [SerializeField] private Color otherColor = new Color32(0xD8, 0xB4, 0x8A, 0xFF);

        private Coroutine flash;

        private void OnEnable()
        {
            GameEvents.OnInventoryChanged += Redraw;
            GameEvents.OnInventoryFull += HandleFull;
            PaintCells(cellColor);
            Redraw();
        }

        private void OnDisable()
        {
            GameEvents.OnInventoryChanged -= Redraw;
            GameEvents.OnInventoryFull -= HandleFull;
        }

        private void Redraw()
        {
            IReadOnlyList<InventorySlot> slots = GameEvents.GetInventorySlots();
            for (int i = 0; i < cells.Length; i++)
            {
                InventorySlot slot = i < slots.Count ? slots[i] : null;
                cells[i].Show(slot, PlaceholderColor(slot));
            }
        }

        private Color PlaceholderColor(InventorySlot slot)
        {
            if (slot != null && !slot.IsEmpty)
            {
                for (int i = 0; i < placeholderIds.Length && i < placeholderColors.Length; i++)
                {
                    if (placeholderIds[i] == slot.item.id)
                    {
                        return placeholderColors[i];
                    }
                }
            }

            return otherColor;
        }

        private void HandleFull(string itemId)
        {
            if (flash != null)
            {
                StopCoroutine(flash);
            }

            flash = StartCoroutine(Flash());
        }

        private IEnumerator Flash()
        {
            PaintCells(fullColor);
            yield return new WaitForSecondsRealtime(flashSeconds); // мигает и на паузе
            PaintCells(cellColor);
            flash = null;
        }

        private void PaintCells(Color color)
        {
            foreach (InventorySlotView cell in cells)
            {
                cell.SetBackground(color);
            }
        }
    }
}
