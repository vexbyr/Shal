using UnityEngine;

namespace Shal
{
    // Растягивает объект по безопасной части экрана (без чёлки и скруглённых углов).
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        // Для меню по центру экрана: вырез с одной стороны не сдвигает содержимое,
        // отступ берётся по бóльшей из двух сторон (слева/справа и сверху/снизу).
        [SerializeField] private bool symmetric;

        private Rect appliedArea;
        private Vector2Int appliedScreen;

        private void OnEnable() => Apply();

        private void Update()
        {
            // Поворот телефона или другое окно: меняется safeArea или размер экрана.
            if (Screen.safeArea != appliedArea ||
                Screen.width != appliedScreen.x || Screen.height != appliedScreen.y)
            {
                Apply();
            }
        }

        private void Apply()
        {
            appliedArea = Screen.safeArea;
            appliedScreen = new Vector2Int(Screen.width, Screen.height);

            if (appliedScreen.x <= 0 || appliedScreen.y <= 0)
            {
                return;
            }

            // A62: безопасная зона не может быть больше экрана. Редактор (и редкие телефоны)
            // иногда отдают зону шире экрана — тогда кнопки уезжали за край. Отступ не меньше 0.
            float left = Mathf.Max(0f, appliedArea.xMin);
            float right = Mathf.Max(0f, appliedScreen.x - appliedArea.xMax);
            float bottom = Mathf.Max(0f, appliedArea.yMin);
            float top = Mathf.Max(0f, appliedScreen.y - appliedArea.yMax);
            // Зона пустая или перевёрнутая — растягиваем на весь экран.
            if (left + right >= appliedScreen.x || bottom + top >= appliedScreen.y)
            {
                left = right = bottom = top = 0f;
            }
            if (symmetric)
            {
                left = right = Mathf.Max(left, right);
                bottom = top = Mathf.Max(bottom, top);
            }

            // Якоря — это доли экрана от 0 до 1, поэтому делим пиксели на размер экрана.
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(left / appliedScreen.x, bottom / appliedScreen.y);
            rect.anchorMax = new Vector2(1f - right / appliedScreen.x, 1f - top / appliedScreen.y);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
