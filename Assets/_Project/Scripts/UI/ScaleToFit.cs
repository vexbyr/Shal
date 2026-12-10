using UnityEngine;

namespace Shal
{
    // Сжимает свой блок, если он не помещается в родителя (обычно SafeArea).
    // Пример: главное меню с 4 кнопками на низком экране или с вырезом снизу.
    // Блок никогда не увеличивается больше 1 и размер самих кнопок не меняет — только масштаб.
    [RequireComponent(typeof(RectTransform))]
    public class ScaleToFit : MonoBehaviour
    {
        // Запас до краёв родителя (в единицах Canvas), чтобы блок не прилипал к краю экрана.
        [SerializeField] private float padding = 32f;

        private RectTransform rect;
        private RectTransform parent;
        private Vector2 appliedParentSize = new Vector2(-1f, -1f);

        private void OnEnable()
        {
            rect = (RectTransform)transform;
            parent = rect.parent as RectTransform;
            appliedParentSize = new Vector2(-1f, -1f);
        }

        // Размер родителя меняется, когда меняется окно или SafeArea, — тогда пересчитываем.
        private void LateUpdate()
        {
            if (parent == null)
            {
                return;
            }

            Vector2 size = parent.rect.size;
            if (size == appliedParentSize)
            {
                return;
            }
            appliedParentSize = size;

            Vector2 own = rect.rect.size;
            if (own.x <= 0f || own.y <= 0f)
            {
                return;
            }
            float scale = Mathf.Min(1f, (size.x - 2f * padding) / own.x, (size.y - 2f * padding) / own.y);
            scale = Mathf.Max(scale, 0.1f);
            rect.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
