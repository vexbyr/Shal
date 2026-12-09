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

        private void Awake()
        {
            fog = GetComponent<SpriteRenderer>();
            fog.enabled = false;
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

        private void HandleWeatherChanged(WeatherType weather) => fog.enabled = weather != WeatherType.Calm;
    }
}
