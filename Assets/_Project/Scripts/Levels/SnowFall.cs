using UnityEngine;

namespace Shal
{
    // Снегопад: частицы-снежинки над камерой. Идёт, когда погода не ясная
    // (туман/ветер или буран), как и FogOverlay. Частицы живут в мире (World),
    // поэтому, когда камера едет, снег не «прилипает» к экрану.
    [RequireComponent(typeof(ParticleSystem))]
    public class SnowFall : MonoBehaviour
    {
        [SerializeField] private float heightAboveCamera = 7f; // половина экрана 320x180 ≈ 5,6 юнита + запас
        [SerializeField] private bool onlyInBadWeather = true; // false — снег идёт всегда

        private ParticleSystem snow;
        private Transform cameraTransform;

        private void Awake()
        {
            snow = GetComponent<ParticleSystem>();
            if (onlyInBadWeather)
            {
                snow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void OnEnable() => GameEvents.OnWeatherChanged += HandleWeatherChanged;

        private void OnDisable() => GameEvents.OnWeatherChanged -= HandleWeatherChanged;

        // LateUpdate — после движения камеры, чтобы источник снега не отставал.
        private void LateUpdate()
        {
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
            if (cameraTransform != null)
            {
                Vector3 cam = cameraTransform.position;
                transform.position = new Vector3(cam.x, cam.y + heightAboveCamera, 0f);
            }
        }

        private void HandleWeatherChanged(WeatherType weather)
        {
            if (!onlyInBadWeather)
            {
                return;
            }
            if (weather == WeatherType.Calm)
            {
                snow.Stop(true, ParticleSystemStopBehavior.StopEmitting); // уже летящие снежинки долетят
            }
            else if (!snow.isPlaying)
            {
                snow.Play();
            }
        }
    }
}
