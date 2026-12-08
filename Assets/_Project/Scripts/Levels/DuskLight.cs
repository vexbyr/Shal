using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Shal
{
    // Уровень 2: темнеет за duskTime секунд (120 с из BalanceConfig).
    // Сумерки только подгоняют игрока: проиграть от темноты нельзя.
    // Ставится на объект с Global Light 2D.
    [RequireComponent(typeof(Light2D))]
    public class DuskLight : MonoBehaviour
    {
        [SerializeField] private BalanceConfig balance;
        [SerializeField] private float dayIntensity = 1f;
        [SerializeField] private float nightIntensity = 0.25f;
        [SerializeField] private Color nightColor = new Color(0.55f, 0.6f, 0.85f);

        private Light2D globalLight;
        private Color dayColor;
        private float elapsed;

        // 0 — начало, 1 — ночь. HUD может показать это как таймер.
        public float Progress => balance == null ? 0f : Mathf.Clamp01(elapsed / balance.duskTime);

        private void Awake()
        {
            globalLight = GetComponent<Light2D>();
            dayColor = globalLight.color;
        }

        private void Update()
        {
            elapsed += Time.deltaTime; // на паузе (мини-игра) не темнеет
            globalLight.intensity = Mathf.Lerp(dayIntensity, nightIntensity, Progress);
            globalLight.color = Color.Lerp(dayColor, nightColor, Progress);
        }
    }
}
