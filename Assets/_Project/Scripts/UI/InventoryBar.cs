using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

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

        // A40: название выбранного предмета над полосой, видно 1,5 с.
        private const float NameSeconds = 1.5f;
        private Text nameLabel;
        private ItemData shownItem;
        private float hideNameAt;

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
            ItemData selected = null;
            for (int i = 0; i < cells.Length; i++)
            {
                InventorySlot slot = i < slots.Count ? slots[i] : null;
                cells[i].Show(slot, PlaceholderColor(slot));
                if (slot != null && !slot.IsEmpty && slot.selected)
                {
                    selected = slot.item;
                }
            }
            // Выбрали другой предмет — показываем его название.
            if (selected != null && selected != shownItem)
            {
                ShowName(selected);
            }
            shownItem = selected;
        }

        private void ShowName(ItemData item)
        {
            if (nameLabel == null)
            {
                nameLabel = CreateNameLabel();
            }
            nameLabel.text = LocKey.Get(item.nameKey, item.id);
            nameLabel.enabled = true;
            hideNameAt = Time.unscaledTime + NameSeconds;
        }

        private void Update()
        {
            if (nameLabel != null && nameLabel.enabled && Time.unscaledTime >= hideNameAt)
            {
                nameLabel.enabled = false;
            }
        }

        // Надпись над полосой ячеек, тем же шрифтом, что цифры в ячейках.
        private Text CreateNameLabel()
        {
            var go = new GameObject("SelectedName", typeof(RectTransform), typeof(Text), typeof(Outline));
            var rect = (RectTransform)go.transform;
            // Над рядом ячеек (их общий родитель): прячется вместе с ним.
            Transform row = cells.Length > 0 ? cells[0].transform.parent : transform;
            rect.SetParent(row, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 12f);
            rect.sizeDelta = new Vector2(0f, 48f);
            var text = go.GetComponent<Text>();
            text.font = cells.Length > 0 ? cells[0].CountFont : null;
            text.fontSize = 36;
            text.alignment = TextAnchor.LowerCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.color = Color.white;
            text.raycastTarget = false;
            go.GetComponent<Outline>().effectColor = Color.black;
            return text;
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
