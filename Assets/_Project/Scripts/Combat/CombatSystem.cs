using UnityEngine;
using UnityEngine.InputSystem;

namespace Shal
{
    // Бой Касыма: взмах головнёй отпугивает волков, уклон уводит из-под рывка.
    // Один на сцену уровня.
    public class CombatSystem : MonoBehaviour
    {
        // Сколько секунд длится уклон. В GDD этого числа нет.
        private const float DodgeTime = 0.15f;

        [SerializeField] private BalanceConfig balance;
        [SerializeField] private Transform player;       // CH_Kasym
        [SerializeField] private bool duelMode;          // бой 1×1: взмах ещё и ранит
        [SerializeField] private string brandItemId = "ITEM_Brand";
        [SerializeField] private bool logEvents;

        private InputAction attackAction;
        private InputAction dodgeAction;
        private InputAction moveAction;
        private Rigidbody2D playerBody;
        private bool isDead;
        private bool inCutscene;
        private int brandCount;             // сколько головней было в прошлый раз
        private float swingEndTime;
        private float nextDodgeTime;
        private Vector2 lastMove = Vector2.down;
        private Vector2 dodgeDirection;
        private float dodgeTimeLeft;

        public int SwingsLeft { get; private set; }
        public bool IsSwinging => Time.time < swingEndTime;
        public bool IsDodging => dodgeTimeLeft > 0f;

        private bool CanAct =>
            player != null && !isDead && !inCutscene &&
            !(GameManager.Instance != null && GameManager.Instance.IsPaused);

        private void Awake()
        {
            if (player != null)
            {
                playerBody = player.GetComponent<Rigidbody2D>();
            }
        }

        private void OnEnable()
        {
            attackAction = InputSystem.actions.FindAction("Player/Attack", true);
            dodgeAction = InputSystem.actions.FindAction("Player/Dodge", true);
            moveAction = InputSystem.actions.FindAction("Player/Move", true);
            GameEvents.OnItemUsed += HandleItemUsed;
            GameEvents.OnInventoryChanged += HandleInventoryChanged;
            GameEvents.OnPlayerDied += HandlePlayerDied;
            GameEvents.OnPlayerRestored += HandlePlayerRestored;
            GameEvents.OnCutsceneStart += HandleCutsceneStart;
            GameEvents.OnCutsceneEnd += HandleCutsceneEnd;
        }

        private void OnDisable()
        {
            GameEvents.OnItemUsed -= HandleItemUsed;
            GameEvents.OnInventoryChanged -= HandleInventoryChanged;
            GameEvents.OnPlayerDied -= HandlePlayerDied;
            GameEvents.OnPlayerRestored -= HandlePlayerRestored;
            GameEvents.OnCutsceneStart -= HandleCutsceneStart;
            GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;
            dodgeTimeLeft = 0f;
        }

        // Головня могла лежать в инвентаре ещё до нас.
        private void Start() => HandleInventoryChanged();

        private void Update()
        {
            if (!CanAct)
            {
                return;
            }

            Vector2 move = moveAction.ReadValue<Vector2>();
            if (move != Vector2.zero)
            {
                lastMove = move.normalized;
            }

            if (attackAction.WasPressedThisFrame())
            {
                TrySwing();
            }
            if (dodgeAction.WasPressedThisFrame())
            {
                TryDodge();
            }
        }

        // Уклон идёт по шагам физики: за DodgeTime проходим ровно dodgeDistance.
        private void FixedUpdate()
        {
            if (!IsDodging || !CanAct || playerBody == null)
            {
                return;
            }

            float step = Mathf.Min(Time.fixedDeltaTime, dodgeTimeLeft);
            dodgeTimeLeft -= step;
            playerBody.position += dodgeDirection * (balance.dodgeDistance * step / DodgeTime);
        }

        private void TrySwing()
        {
            if (!CanAct || IsSwinging || SwingsLeft <= 0 || GameEvents.GetItemCount(brandItemId) <= 0)
            {
                return;
            }

            swingEndTime = Time.time + balance.torchSwingTime;
            SwingsLeft--;
            GameEvents.KasymAction("Swing"); // анимация взмаха (KasymActions, роль 1)
            int scared = HitWolves();
            Log($"взмах головнёй, отпугнул волков: {scared}, осталось взмахов: {SwingsLeft}");

            if (SwingsLeft == 0)
            {
                GameEvents.RemoveItem(brandItemId, 1);
                Log("головня погасла");
            }
        }

        // Все живые волки рядом убегают. Возвращает, сколько их было.
        private int HitWolves()
        {
            Vector2 from = player.position;
            int count = 0;

            foreach (WolfAI wolf in WolfAI.All)
            {
                if (wolf.State == WolfState.Dead)
                {
                    continue;
                }

                float distance = Vector2.Distance(from, wolf.transform.position);
                bool inFearRadius = distance < balance.wolfFearTorchRadius;
                // Красный контур — подсказка «махни сейчас»: волк, который готовится
                // к рывку (Telegraph) или уже летит (Lunge), убегает и с большего расстояния.
                // В дуэли (уровень 4) этого нет: урон получают только волки вплотную.
                bool warningWolf = !duelMode
                    && (wolf.State == WolfState.Telegraph || wolf.State == WolfState.Lunge)
                    && distance < balance.wolfCircleRadiusMax;

                if (!inFearRadius && !warningWolf)
                {
                    continue;
                }

                wolf.Scare(from);
                if (duelMode)
                {
                    wolf.TakeDamage(balance.torchDamage);
                }
                count++;
            }

            return count;
        }

        private void TryDodge()
        {
            if (playerBody == null || Time.time < nextDodgeTime)
            {
                return;
            }

            nextDodgeTime = Time.time + balance.dodgeCooldown;
            dodgeDirection = lastMove;
            dodgeTimeLeft = DodgeTime;
            GameEvents.KasymAction("Dodge"); // анимация уклона (KasymActions, роль 1)
            Log($"уклон в сторону {dodgeDirection}");
        }

        // Тап по головне в инвентаре — тоже взмах.
        private void HandleItemUsed(string itemId)
        {
            if (itemId == brandItemId)
            {
                TrySwing();
            }
        }

        // Появилась новая головня — взмахи снова полные.
        // SwingsLeft == 0 — первая догорела, а в инвентаре есть запасная.
        private void HandleInventoryChanged()
        {
            int count = GameEvents.GetItemCount(brandItemId);
            if (count > 0 && (brandCount == 0 || SwingsLeft == 0))
            {
                SwingsLeft = balance.torchSwings;
            }
            brandCount = count;
        }

        private void HandlePlayerDied()
        {
            isDead = true;
            dodgeTimeLeft = 0f;
        }

        private void HandlePlayerRestored() => isDead = false;

        private void HandleCutsceneStart(string cutsceneId)
        {
            inCutscene = true;
            dodgeTimeLeft = 0f;
        }

        private void HandleCutsceneEnd(string cutsceneId) => inCutscene = false;

        private void Log(string message)
        {
            if (logEvents)
            {
                Debug.Log("Бой: " + message);
            }
        }
    }
}
