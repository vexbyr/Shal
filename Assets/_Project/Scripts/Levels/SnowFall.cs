using UnityEngine;

namespace Shal
{
    // Снегопад: частицы-снежинки над камерой. Идёт, когда погода не ясная
    // (туман/ветер или буран), как и FogOverlay. Частицы живут в мире (World),
    // поэтому, когда камера едет, снег не «прилипает» к экрану.
    // Сила снега зависит от погоды (A25):
    //   FogOrWind       — густой снег, ветер сносит его влево;
    //   NightOrBlizzard — метель: снежинок в 2 раза больше, сильный ветер с порывами,
    //                     снежинки вытягиваются в чёрточки.
    [RequireComponent(typeof(ParticleSystem))]
    public class SnowFall : MonoBehaviour
    {
        [SerializeField] private float heightAboveCamera = 7f; // половина экрана 320x180 ≈ 5,6 юнита + запас
        [SerializeField] private bool onlyInBadWeather = true; // false — снег идёт всегда

        // Настройки для одной погоды: сколько снежинок в секунду, ветер и скорость падения (юнитов в секунду).
        [System.Serializable]
        private struct SnowSettings
        {
            public float perSecond;
            public float wind;      // средний ветер влево
            public float fall;      // средняя скорость падения
            public float gusts;     // насколько сильны порывы: 0 — нет, 0,5 — ветер ±50 %
            public float stretch;   // 0 — точки, больше — снежинки тянутся по ветру
        }

        [SerializeField] private SnowSettings wind = new SnowSettings { perSecond = 240f, wind = 1.4f, fall = 2.4f, gusts = 0.3f };
        [SerializeField] private SnowSettings blizzard = new SnowSettings { perSecond = 520f, wind = 4.5f, fall = 3.2f, gusts = 0.5f, stretch = 0.06f };

        private ParticleSystem snow;
        private ParticleSystemRenderer snowRenderer;
        private Transform cameraTransform;
        private SnowSettings current;

        private void Awake()
        {
            snow = GetComponent<ParticleSystem>();
            snowRenderer = GetComponent<ParticleSystemRenderer>();

            ParticleSystem.MainModule main = snow.main;
            main.maxParticles = 3000;
            // Снежинки разного размера: 2–4 пикселя — так снег выглядит глубже.
            main.startSize = new ParticleSystem.MinMaxCurve(2f / 16f, 4f / 16f);

            Apply(wind);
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

            // Порывы: ветер плавно то крепчает, то стихает (шум Перлина — плавные случайные числа 0..1).
            if (current.gusts > 0f && snow.isPlaying)
            {
                float gust = 1f + current.gusts * (Mathf.PerlinNoise(Time.time * 0.35f, 0f) * 2f - 1f);
                SetWind(current.wind * gust);
            }
        }

        private void HandleWeatherChanged(WeatherType weather)
        {
            if (weather == WeatherType.NightOrBlizzard)
            {
                Apply(blizzard);
            }
            else if (weather == WeatherType.FogOrWind)
            {
                Apply(wind);
            }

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

        // A47: снег усиливается постепенно (WeatherGradient). 0 — снега нет, 1 — как в тумане/ветре.
        public void SetAmount(float amount)
        {
            if (amount <= 0.02f)
            {
                if (snow.isPlaying)
                {
                    snow.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
                return;
            }
            Apply(new SnowSettings
            {
                perSecond = wind.perSecond * amount,
                wind = wind.wind * Mathf.Lerp(0.3f, 1f, amount),
                fall = wind.fall,
                gusts = wind.gusts * amount,
                stretch = 0f
            });
            if (!snow.isPlaying)
            {
                snow.Play();
            }
        }

        private void Apply(SnowSettings settings)
        {
            current = settings;

            ParticleSystem.EmissionModule emission = snow.emission;
            emission.rateOverTime = settings.perSecond;

            // Снежинка падает сверху (над экраном) до низа экрана: 2 × heightAboveCamera.
            float fallTime = heightAboveCamera * 2f / settings.fall;
            ParticleSystem.MainModule main = snow.main;
            main.startLifetime = fallTime * 1.2f;

            ParticleSystem.VelocityOverLifetimeModule velocity = snow.velocityOverLifetime;
            velocity.y = new ParticleSystem.MinMaxCurve(-settings.fall * 1.25f, -settings.fall * 0.75f);

            ParticleSystem.NoiseModule noise = snow.noise;
            noise.strength = 0.4f + settings.wind * 0.15f; // в метель снег крутит сильнее

            // Ветер сносит снег влево — значит, рождаться он должен и правее экрана,
            // иначе справа будет пустая полоса.
            float drift = settings.wind * fallTime;
            ParticleSystem.ShapeModule shape = snow.shape;
            shape.scale = new Vector3(28f + drift, 1f, 1f);
            shape.position = new Vector3(drift / 2f, 0f, 0f);

            if (settings.stretch > 0f)
            {
                snowRenderer.renderMode = ParticleSystemRenderMode.Stretch;
                snowRenderer.velocityScale = settings.stretch;
                snowRenderer.lengthScale = 1f;
            }
            else
            {
                snowRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            }

            SetWind(settings.wind);
        }

        private void SetWind(float windSpeed)
        {
            ParticleSystem.VelocityOverLifetimeModule velocity = snow.velocityOverLifetime;
            velocity.x = new ParticleSystem.MinMaxCurve(-windSpeed * 1.3f, -windSpeed * 0.7f);
        }
    }
}
