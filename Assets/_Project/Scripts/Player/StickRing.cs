using UnityEngine;
using UnityEngine.EventSystems;

namespace Shal
{
    // Кольцо вокруг стика. OnScreenStick двигает только ручку, поэтому кольцо
    // переносим под палец сами. Компонент стоит на ручке ПОСЛЕ OnScreenStick:
    // тогда к нашему вызову ручка уже перенесена в точку касания.
    public class StickRing : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform ring;

        private RectTransform handle;
        private Vector2 restPosition;

        private void Awake()
        {
            handle = (RectTransform)transform;
            restPosition = handle.anchoredPosition;
        }

        // Кнопки спрятали посреди касания: отпускания не будет, возвращаем стик сами.
        private void OnDisable()
        {
            handle.anchoredPosition = restPosition;
            ring.anchoredPosition = restPosition;
        }

        public void OnPointerDown(PointerEventData eventData) => ring.anchoredPosition = handle.anchoredPosition;

        public void OnPointerUp(PointerEventData eventData) => ring.anchoredPosition = restPosition;
    }
}
