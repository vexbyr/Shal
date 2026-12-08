using UnityEngine;

namespace Shal
{
    // Растягивает объект по безопасной части экрана (без чёлки и скруглённых углов).
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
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

            // Якоря — это доли экрана от 0 до 1, поэтому делим пиксели на размер экрана.
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(appliedArea.xMin / appliedScreen.x, appliedArea.yMin / appliedScreen.y);
            rect.anchorMax = new Vector2(appliedArea.xMax / appliedScreen.x, appliedArea.yMax / appliedScreen.y);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
