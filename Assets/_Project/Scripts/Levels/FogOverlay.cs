using UnityEngine;

namespace Shal
{
    // Туман (GDD «Сцены»): белая пелена с прозрачным кругом, который ходит за Касымом.
    // Виден в тумане и буране, в ясную погоду спрятан.
    [RequireComponent(typeof(SpriteRenderer))]
    public class FogOverlay : MonoBehaviour
    {
        private SpriteRenderer fog;
        private Transform player;
        private Vector3 fullScale; // размер пелены в настоящем тумане
        private Color fullColor;

        private void Awake()
        {
            fog = GetComponent<SpriteRenderer>();
            fog.enabled = false;
            fullScale = transform.localScale;
            fullColor = fog.color;
        }

        private void OnEnable() => GameEvents.OnWeatherChanged += HandleWeatherChanged;

        private void OnDisable() => GameEvents.OnWeatherChanged -= HandleWeatherChanged;

        private void Start()
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found != null)
            {
                player = found.transform;
            }
        }

        // LateUpdate — после движения Касыма, чтобы круг не отставал на кадр.
        private void LateUpdate()
        {
            if (player != null)
            {
                transform.position = player.position;
            }
        }

        private void HandleWeatherChanged(WeatherType weather)
        {
            fog.enabled = weather != WeatherType.Calm;
            SetLook(1f);
        }

        // A47: туман подступает постепенно (WeatherGradient). 0 — тумана нет, 1 — как в настоящем тумане:
        // пелена плотнее, а чистый круг вокруг Касыма меньше (пелена растянута сильнее — круг больше).
        public void SetAmount(float amount)
        {
            fog.enabled = amount > 0.01f;
            SetLook(amount);
        }

        private void SetLook(float amount)
        {
            transform.localScale = fullScale * Mathf.Lerp(2.2f, 1f, amount);
            fog.color = new Color(fullColor.r, fullColor.g, fullColor.b, fullColor.a * Mathf.Lerp(0.25f, 1f, amount));
        }
    }
}
