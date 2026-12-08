using UnityEngine;

namespace Shal
{
    // Шкала холода: полоска растёт слева направо от 0 до BalanceConfig.coldMax.
    public class ColdView : MonoBehaviour
    {
        [SerializeField] private BalanceConfig balance;
        [SerializeField] private RectTransform fill; // цветная часть внутри полоски

        private void Awake() => Show(0f);

        private void OnEnable() => GameEvents.OnColdChanged += Show;

        private void OnDisable() => GameEvents.OnColdChanged -= Show;

        private void Show(float cold)
        {
            // Правый якорь — это доля ширины полоски от 0 до 1.
            float part = Mathf.Clamp01(cold / balance.coldMax);
            fill.anchorMax = new Vector2(part, 1f);
        }
    }
}
