using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Shal
{
    // A69: чёрная картинка на весь экран на своём холсте, поверх всего интерфейса.
    // Переживает смену сцены (DontDestroyOnLoad): под ней можно спокойно грузить уровень.
    public class BlackScreen : MonoBehaviour
    {
        private Image image;

        public static BlackScreen Create(int sortOrder)
        {
            var go = new GameObject("BlackScreen", typeof(Canvas), typeof(Image));
            DontDestroyOnLoad(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var screen = go.AddComponent<BlackScreen>();
            screen.image = go.GetComponent<Image>();
            screen.image.color = new Color(0f, 0f, 0f, 0f);
            screen.image.raycastTarget = true; // пока экран чёрный, нажатия не проходят
            return screen;
        }

        // Прозрачность от from до to за time секунд. Время реальное: игра может стоять на паузе.
        public IEnumerator Fade(float from, float to, float time)
        {
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
            {
                image.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / time));
                yield return null;
            }
            image.color = new Color(0f, 0f, 0f, to);
        }
    }
}
