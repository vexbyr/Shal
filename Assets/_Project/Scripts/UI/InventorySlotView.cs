using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Shal
{
    // Одна ячейка на экране: рисует предмет и ловит тап.
    // Это не Button: кнопка оставалась бы «выбранной» и срабатывала бы ещё раз от клавиш.
    public class InventorySlotView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private int index; // номер ячейки 0–4
        [SerializeField] private Image background;
        [SerializeField] private Image icon;
        [SerializeField] private Text countText; // только цифры

        public void Show(InventorySlot slot, Color placeholderColor)
        {
            bool empty = slot == null || slot.IsEmpty;
            icon.enabled = !empty;
            countText.text = !empty && slot.count > 1 ? slot.count.ToString() : "";

            if (empty)
            {
                return;
            }

            // Пока у предмета нет картинки, показываем цветной квадрат.
            icon.sprite = slot.item.icon;
            icon.color = slot.item.icon != null ? Color.white : placeholderColor;
        }

        public void SetBackground(Color color) => background.color = color;

        public void OnPointerClick(PointerEventData eventData) => GameEvents.UseInventorySlot(index);
    }
}
