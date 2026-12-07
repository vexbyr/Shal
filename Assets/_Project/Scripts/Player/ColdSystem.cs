using System.Collections.Generic;
using UnityEngine;

namespace Shal
{
    // Шкала холода: растёт от погоды, падает у костра, при максимуме отнимает здоровье.
    public class ColdSystem : MonoBehaviour
    {
        [SerializeField] private BalanceConfig balance;
        // Погода в начале уровня. Потом её меняет событие OnWeatherChanged.
        [SerializeField] private WeatherType startWeather = WeatherType.Calm;

        // Где горят костры. По GDD они не гаснут, поэтому из списка не убираем.
        private readonly List<Vector2> fires = new List<Vector2>();

        private WeatherType weather;
        private float lastSentCold;
        private float damageTimer;
        private bool inCutscene;

        public float Cold { get; private set; }

        private void Awake()
        {
            // В Awake, а не в Start: иначе затёрли бы погоду, присланную из чужого Start.
            weather = startWeather;
        }

        private void OnEnable()
        {
            GameEvents.OnWeatherChanged += HandleWeatherChanged;
            GameEvents.OnFireLit += HandleFireLit;
            GameEvents.OnPlayerRestored += HandlePlayerRestored;
            GameEvents.OnCutsceneStart += HandleCutsceneStart;
            GameEvents.OnCutsceneEnd += HandleCutsceneEnd;
        }

        private void OnDisable()
        {
            GameEvents.OnWeatherChanged -= HandleWeatherChanged;
            GameEvents.OnFireLit -= HandleFireLit;
            GameEvents.OnPlayerRestored -= HandlePlayerRestored;
            GameEvents.OnCutsceneStart -= HandleCutsceneStart;
            GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;
        }

        private void Start() => SendCold();

        private void Update()
        {
            // В катсцене и на паузе холод стоит и урон не копится.
            if (inCutscene || (GameManager.Instance != null && GameManager.Instance.IsPaused))
            {
                return;
            }

            UpdateCold();
            UpdateColdDamage();
        }

        private void UpdateCold()
        {
            float rate = IsNearFire() ? -balance.coldRateNearFire : WeatherRate();
            Cold = Mathf.Clamp(Cold + rate * Time.deltaTime, 0f, balance.coldMax);

            // UI не нужно сообщение каждый кадр: шлём шаги больше 1 и края шкалы.
            bool atEdge = Cold <= 0f || Cold >= balance.coldMax;
            if (Mathf.Abs(Cold - lastSentCold) > 1f || (atEdge && Cold != lastSentCold))
            {
                SendCold();
            }
        }

        private void UpdateColdDamage()
        {
            if (Cold < balance.coldMax)
            {
                damageTimer = 0f;
                return;
            }

            damageTimer += Time.deltaTime;
            if (damageTimer >= balance.coldDamageInterval)
            {
                damageTimer -= balance.coldDamageInterval;
                GameEvents.DamagePlayer(balance.coldDamage);
            }
        }

        private bool IsNearFire()
        {
            Vector2 position = transform.position;
            foreach (Vector2 fire in fires)
            {
                if (Vector2.Distance(position, fire) <= balance.fireWarmRadius)
                {
                    return true;
                }
            }
            return false;
        }

        private float WeatherRate()
        {
            switch (weather)
            {
                case WeatherType.FogOrWind: return balance.coldRateFog;
                case WeatherType.NightOrBlizzard: return balance.coldRateNight;
                default: return 0f;
            }
        }

        private void SendCold()
        {
            lastSentCold = Cold;
            GameEvents.ColdChanged(Cold);
        }

        private void HandleWeatherChanged(WeatherType newWeather) => weather = newWeather;

        private void HandleFireLit(Vector2 position) => fires.Add(position);

        private void HandlePlayerRestored()
        {
            Cold = 0f;
            damageTimer = 0f;
            SendCold();
        }

        private void HandleCutsceneStart(string cutsceneId) => inCutscene = true;

        private void HandleCutsceneEnd(string cutsceneId) => inCutscene = false;
    }
}
