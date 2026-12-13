using UnityEngine;
using UnityEngine.InputSystem;

namespace Shal
{
    // Движение Касыма и направление взгляда.
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private BalanceConfig balance;

        private Rigidbody2D body;
        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private InputAction moveAction;

        private Vector2 moveInput;
        private Vector2 lastDirection = Vector2.down;
        private SpeedMode speedMode = SpeedMode.Walk;
        // Три независимых запрета: каждый снимает только тот, кто его поставил.
        private bool controlEnabled = true; // внешний выключатель SetControlEnabled
        private bool inCutscene;
        private bool isDead;

        public FacingDirection Facing { get; private set; } = FacingDirection.Down;

        // Двигаться можно, только если нет ни одного запрета и игра не на паузе.
        private bool CanMove =>
            controlEnabled && !inCutscene && !isDead &&
            !(GameManager.Instance != null && GameManager.Instance.IsPaused);

        private float CurrentSpeed
        {
            get
            {
                switch (speedMode)
                {
                    case SpeedMode.DeepSnow: return balance.deepSnowSpeed;
                    case SpeedMode.Sorrow: return balance.sorrowSpeed;
                    case SpeedMode.Ride: return balance.rideSpeed;
                    default: return balance.walkSpeed;
                }
            }
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();

            // Вид сверху: нет падения и вращения, движение плавное между шагами физики.
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        private void OnEnable()
        {
            // Project-wide actions уже включены, Enable() вызывать не нужно.
            moveAction = InputSystem.actions.FindAction("Player/Move", true);
            GameEvents.OnCutsceneStart += HandleCutsceneStart;
            GameEvents.OnCutsceneEnd += HandleCutsceneEnd;
            GameEvents.OnPlayerDied += HandlePlayerDied;
            GameEvents.OnPlayerRestored += HandlePlayerRestored;
        }

        private void OnDisable()
        {
            GameEvents.OnCutsceneStart -= HandleCutsceneStart;
            GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;
            GameEvents.OnPlayerDied -= HandlePlayerDied;
            GameEvents.OnPlayerRestored -= HandlePlayerRestored;
            Stop();
        }

        private void Update()
        {
            // ClampMagnitude: по диагонали не быстрее, а слабый наклон стика — медленнее.
            moveInput = CanMove
                ? Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f)
                : Vector2.zero;

            UpdateFacing();
            UpdateAnimator();
        }

        private void FixedUpdate()
        {
            body.linearVelocity = CanMove ? moveInput * CurrentSpeed : Vector2.zero;
        }

        public void SetSpeedMode(SpeedMode mode)
        {
            speedMode = mode;
        }

        public void SetControlEnabled(bool value)
        {
            controlEnabled = value;
            if (!value)
            {
                Stop();
            }
        }

        // Повернуть лицом к камере (для анимаций, нарисованных только вниз).
        public void FaceDown()
        {
            Facing = FacingDirection.Down;
            lastDirection = Vector2.down;

            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = false;
            }
        }

        private void Stop()
        {
            moveInput = Vector2.zero;
            body.linearVelocity = Vector2.zero;
        }

        // Взгляд запоминается по последнему нажатию: отпустили — смотрит туда же.
        private void UpdateFacing()
        {
            if (moveInput == Vector2.zero)
            {
                return;
            }

            lastDirection = moveInput;

            if (Mathf.Abs(moveInput.x) > Mathf.Abs(moveInput.y))
            {
                Facing = FacingDirection.Side;
            }
            else
            {
                Facing = moveInput.y > 0f ? FacingDirection.Up : FacingDirection.Down;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = Facing == FacingDirection.Side && moveInput.x < 0f;
            }
        }

        private void UpdateAnimator()
        {
            // Пока нет Animator Controller, параметры не отправляем (иначе предупреждения).
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return;
            }

            // MoveX/MoveY — куда смотрит, Speed — с какой скоростью идёт (0 = стоит).
            animator.SetFloat("MoveX", lastDirection.x);
            animator.SetFloat("MoveY", lastDirection.y);
            animator.SetFloat("Speed", moveInput.magnitude * CurrentSpeed);
            // Медленная походка только в глубоком снегу и в горе, не от слабого наклона стика.
            animator.SetBool("Slow", speedMode == SpeedMode.DeepSnow || speedMode == SpeedMode.Sorrow);
        }

        private void HandleCutsceneStart(string cutsceneId)
        {
            inCutscene = true;
            Stop();
        }

        private void HandleCutsceneEnd(string cutsceneId) => inCutscene = false;

        private void HandlePlayerDied()
        {
            isDead = true;
            Stop();
        }

        private void HandlePlayerRestored() => isDead = false;
    }
}
