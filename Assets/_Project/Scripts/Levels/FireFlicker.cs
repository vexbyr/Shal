using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Shal
{
    // Живой огонь: пламя меняет кадры, а свет костра дрожит.
    // Ставится на объект костра (FX_Fire); когда костёр не горит (пламя выключено) — ничего не делает.
    public class FireFlicker : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer flame;     // спрайт пламени (у FX_Fire — объект Lit)
        [SerializeField] private Sprite[] frames;          // кадры пламени
        [SerializeField] private float frameTime = 0.14f;  // ≈ 7 кадров/с, как в арт-гайде
        [SerializeField] private float lightJitter = 0.2f; // ±20% яркости света

        private Light2D glow;
        private float baseIntensity;
        private float timer;
        private int frame;
        private float seed;

        private void Awake()
        {
            glow = GetComponentInChildren<Light2D>(true);
            if (glow != null)
            {
                baseIntensity = glow.intensity;
            }
            seed = Random.value * 100f; // у каждого костра своё дрожание
        }

        private void Update()
        {
            if (flame == null || !flame.gameObject.activeInHierarchy || frames == null || frames.Length == 0)
            {
                return;
            }

            timer += Time.deltaTime;
            if (timer >= frameTime)
            {
                timer = 0f;
                frame = (frame + 1) % frames.Length;
                flame.sprite = frames[frame];
            }

            if (glow != null)
            {
                // PerlinNoise — плавный «шум» 0..1: свет дрожит мягко, а не мигает.
                float noise = Mathf.PerlinNoise(seed, Time.time * 3f) - 0.5f;
                glow.intensity = baseIntensity * (1f + noise * 2f * lightJitter);
            }
        }
    }
}
