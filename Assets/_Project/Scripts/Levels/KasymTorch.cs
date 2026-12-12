using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Shal
{
    // A33: горящая головня в руке Касыма. Взял у костра (ITEM_Brand в инвентаре) —
    // в руке мигает факел и вокруг тёплый свет; взмах — свет вспыхивает; догорела — всё пропадает.
    // Только показывает: урон, взмахи и страх волков считает CombatSystem (роль 2).
    // Объект создаётся сам при запуске игры, поэтому в сцены и префабы ничего ставить не нужно.
    public class KasymTorch : MonoBehaviour
    {
        private const string BrandItemId = "ITEM_Brand";
        private const float FrameTime = 0.12f;      // смена кадра пламени
        private const float LightRadius = 3.5f;     // докуда светит, юниты
        private const float LightIntensity = 0.9f;
        private const float Jitter = 0.15f;         // ±15% дрожание света
        private const float FlareBoost = 0.8f;      // взмах: свет ярче на 80%
        private const float FlareFade = 3f;         // и гаснет обратно примерно за 1/3 с
        // Где рука относительно Касыма. Опора спрайта Касыма — ноги (низ по центру),
        // Касым 16×24 px = 1 × 1,5 юнита, рука примерно в 9 пикселях от земли.
        private static readonly Vector2 HandSide = new Vector2(0.35f, 0.5f);
        private static readonly Vector2 HandDown = new Vector2(0.35f, 0.45f);
        private static readonly Vector2 HandUp = new Vector2(-0.3f, 0.55f);

        private SpriteRenderer flame;
        private Light2D glow;
        private Sprite[] frames;
        private Transform player;
        private SpriteRenderer playerBody;
        private PlayerController controller;
        private bool hasBrand;
        private float timer;
        private int frame;
        private float flare;

        // Unity вызывает это само один раз после загрузки первой сцены.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var go = new GameObject("KasymTorch");
            DontDestroyOnLoad(go); // живёт между уровнями, как SCN_Persistent
            go.AddComponent<KasymTorch>();
        }

        private void Awake()
        {
            frames = Resources.LoadAll<Sprite>("PROP_TorchFlame");
            System.Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));

            flame = gameObject.AddComponent<SpriteRenderer>();
            if (frames.Length > 0)
            {
                flame.sprite = frames[0];
            }

            var lightObject = new GameObject("Glow");
            lightObject.transform.SetParent(transform, false);
            glow = lightObject.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.color = new Color(1f, 0.62f, 0.3f);
            glow.pointLightInnerRadius = 0.4f;
            glow.pointLightOuterRadius = LightRadius;

            Show(false);
        }

        private void OnEnable()
        {
            GameEvents.OnInventoryChanged += Refresh;
            GameEvents.OnKasymAction += HandleKasymAction;
        }

        private void OnDisable()
        {
            GameEvents.OnInventoryChanged -= Refresh;
            GameEvents.OnKasymAction -= HandleKasymAction;
        }

        private void Refresh() => hasBrand = GameEvents.GetItemCount(BrandItemId) > 0;

        private void HandleKasymAction(string action)
        {
            if (action == "Swing")
            {
                flare = 1f;
            }
        }

        private void LateUpdate()
        {
            if (!FindPlayer())
            {
                Show(false);
                return;
            }

            // Касым спрятан (катсцена со своими актёрами) — факел тоже прячем.
            bool visible = hasBrand && playerBody.enabled && playerBody.gameObject.activeInHierarchy;
            Show(visible);
            if (!visible)
            {
                return;
            }

            FollowHand();
            Animate();
        }

        // Касым меняется при загрузке уровня — ищем заново, когда старого нет.
        private bool FindPlayer()
        {
            if (player != null)
            {
                return true;
            }

            GameObject found = GameObject.FindWithTag("Player");
            if (found == null)
            {
                return false;
            }

            player = found.transform;
            playerBody = found.GetComponent<SpriteRenderer>();
            controller = found.GetComponent<PlayerController>();
            Refresh(); // на новом уровне инвентарь мог уже быть с головнёй
            return playerBody != null;
        }

        private void FollowHand()
        {
            FacingDirection facing = controller != null ? controller.Facing : FacingDirection.Down;
            Vector2 hand = facing == FacingDirection.Side ? HandSide
                         : facing == FacingDirection.Up ? HandUp
                         : HandDown;
            if (playerBody.flipX)
            {
                hand.x = -hand.x; // смотрит влево — факел в другой руке
            }
            transform.position = (Vector2)player.position + hand;

            // Спиной к нам — факел за Касымом, иначе перед ним.
            flame.sortingLayerID = playerBody.sortingLayerID;
            flame.sortingOrder = playerBody.sortingOrder + (facing == FacingDirection.Up ? -1 : 1);
        }

        private void Animate()
        {
            timer += Time.deltaTime;
            if (frames.Length > 1 && timer >= FrameTime)
            {
                timer = 0f;
                frame = (frame + 1) % frames.Length;
                flame.sprite = frames[frame];
            }

            // PerlinNoise — плавный шум 0..1: свет дрожит мягко, как у костра (FireFlicker).
            float noise = Mathf.PerlinNoise(7.3f, Time.time * 4f) - 0.5f;
            flare = Mathf.MoveTowards(flare, 0f, FlareFade * Time.deltaTime);
            glow.intensity = LightIntensity * (1f + noise * 2f * Jitter + flare * FlareBoost);
        }

        private void Show(bool on)
        {
            if (flame.enabled != on)
            {
                flame.enabled = on;
                glow.enabled = on;
            }
        }
    }
}
