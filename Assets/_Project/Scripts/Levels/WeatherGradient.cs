using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Shal
{
    // A47: уровень 1 — погода портится постепенно, по мере пути Касыма от ворот аула к туману.
    // Путь = 0 у ворот (fromX) и 1 у полосы тумана (toX, там WeatherZone включает настоящий туман).
    // По пути:
    //  - свет тускнеет и становится холоднее (глобальный свет Light2D);
    //  - сначала редкий снег, потом гуще (SnowFall.SetAmount);
    //  - туман подступает: пелена плотнее, чистый круг вокруг Касыма меньше (FogOverlay.SetAmount).
    // Когда WeatherZone объявила туман (GameEvents.OnWeatherChanged), скрипт отдаёт погоду ей и выключается.
    public class WeatherGradient : MonoBehaviour
    {
        [SerializeField] private float fromX = -28f;
        [SerializeField] private float toX = 38f;
        [SerializeField] private float endLightIntensity = 0.5f;
        [SerializeField] private Color endLightColor = new Color(0.72f, 0.76f, 0.9f);
        [SerializeField] private float snowStart = 0.3f; // с какой части пути пойдёт снег
        [SerializeField] private float fogStart = 0.55f; // с какой части пути подступит туман

        private Transform player;
        private Light2D globalLight;
        private float startIntensity;
        private Color startColor;
        private SnowFall snow;
        private FogOverlay fog;
        private bool handedOver;

        private void OnEnable() => GameEvents.OnWeatherChanged += HandleWeatherChanged;

        private void OnDisable() => GameEvents.OnWeatherChanged -= HandleWeatherChanged;

        private void Start()
        {
            GameObject found = GameObject.FindWithTag("Player");
            player = found != null ? found.transform : null;
            foreach (Light2D l in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            {
                if (l.lightType == Light2D.LightType.Global)
                {
                    globalLight = l;
                }
            }
            if (globalLight != null)
            {
                startIntensity = globalLight.intensity;
                startColor = globalLight.color;
            }
            snow = FindAnyObjectByType<SnowFall>();
            fog = FindAnyObjectByType<FogOverlay>();
        }

        private void Update()
        {
            if (handedOver || player == null)
            {
                return;
            }

            // Только вперёд: вернулся к аулу — погода не улучшается (буря уже идёт).
            float path = Mathf.Clamp01(Mathf.InverseLerp(fromX, toX, player.position.x));
            Progress = Mathf.Max(Progress, path);

            if (globalLight != null)
            {
                globalLight.intensity = Mathf.Lerp(startIntensity, endLightIntensity, Progress);
                globalLight.color = Color.Lerp(startColor, endLightColor, Progress);
            }
            if (snow != null)
            {
                snow.SetAmount(Mathf.InverseLerp(snowStart, 1f, Progress));
            }
            if (fog != null)
            {
                fog.SetAmount(Mathf.InverseLerp(fogStart, 1f, Progress));
            }
        }

        // 0 — у ворот, 1 — у тумана.
        public float Progress { get; private set; }

        private void HandleWeatherChanged(WeatherType weather)
        {
            if (weather != WeatherType.Calm)
            {
                handedOver = true; // дальше — WeatherZone, SnowFall и FogOverlay по событию
            }
        }
    }
}
