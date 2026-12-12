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

        // A40: жёлтая рамка вокруг выбранной ячейки. Добавляется кодом — префаб UI_HUD не меняется.
        private static readonly Color SelectedColor = new Color32(0xFF, 0xD2, 0x4A, 0xFF);
        private Outline frame;

        public Font CountFont => countText.font;

        private void Awake()
        {
            frame = background.gameObject.AddComponent<Outline>();
            frame.effectColor = SelectedColor;
            frame.effectDistance = new Vector2(6f, -6f);
            frame.enabled = false;
        }

        public void Show(InventorySlot slot, Color placeholderColor)
        {
            bool empty = slot == null || slot.IsEmpty;
            icon.enabled = !empty;
            if (frame != null)
            {
                frame.enabled = !empty && slot.selected;
            }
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
