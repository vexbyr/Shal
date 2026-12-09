using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Shal
{
    // Ставится на нажимаемые элементы поверх игры (ячейки инвентаря, кнопка паузы).
    // Пока курсор мыши над таким элементом, левая кнопка мыши не считается атакой.
    // Пробел, геймпад и экранные кнопки телефона работают как раньше.
    public class MouseAttackBlocker : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const string MousePath = "<Mouse>/leftButton";

        private static int hoveredCount; // над сколькими такими элементами сейчас курсор
        private bool hovered;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (hovered)
            {
                return;
            }
            hovered = true;
            hoveredCount++;
            if (hoveredCount == 1)
            {
                SetMouseAttack(false);
            }
        }

        public void OnPointerExit(PointerEventData eventData) => Leave();

        // Элемент спрятали (пауза, катсцена) — события выхода может не быть.
        private void OnDisable() => Leave();

        private void Leave()
        {
            if (!hovered)
            {
                return;
            }
            hovered = false;
            hoveredCount--;
            if (hoveredCount == 0)
            {
                SetMouseAttack(true);
            }
        }

        // Временно «отключаем» только мышиную привязку атаки (файл управления не меняется).
        private static void SetMouseAttack(bool enabled)
        {
            InputAction attack = InputSystem.actions.FindAction("Player/Attack", true);
            for (int i = 0; i < attack.bindings.Count; i++)
            {
                if (attack.bindings[i].path != MousePath)
                {
                    continue;
                }
                if (enabled)
                {
                    attack.RemoveBindingOverride(i);
                }
                else
                {
                    attack.ApplyBindingOverride(i, new InputBinding { overridePath = "" });
                }
            }
        }
    }
}
