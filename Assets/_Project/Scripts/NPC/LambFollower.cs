using UnityEngine;

namespace Shal
{
    // Ягнёнок соседки: бродит у места старта, по «Действию» идёт за Касымом,
    // у соседки остаётся дома.
    [RequireComponent(typeof(Rigidbody2D))]
    public class LambFollower : Interactable
    {
        public enum LambState { Wander, Follow, Home }

        [SerializeField] private NeighborTalker neighbor;
        [SerializeField] private SpriteRenderer sprite;

        // Скорости в юнитах/с (в BalanceConfig не добавляем — это общий файл).
        private const float WanderSpeed = 0.6f;
        // Чуть быстрее ходьбы Касыма (3 ю/с), чтобы не отставать.
        private const float FollowSpeed = 3.3f;
        // Бродит не дальше этого радиуса от старта.
        private const float WanderRadius = 2f;
        // Держится позади Касыма: ближе FollowMin останавливается, а снова идёт, только когда
        // Касым отошёл дальше FollowStart. Запас между ними убирает дёрганье «стоп — бег — стоп».
        private const float FollowMin = 1f;
        private const float FollowStart = 1.4f;
        // Насколько сильно подтягивается к своему месту позади Касыма (1/с).
        private const float FollowPull = 3f;
        // Медленнее этого спрайт не поворачиваем, иначе он мигает влево-вправо на месте.
        private const float FlipSpeed = 0.3f;
        // Ближе этого к соседке — ягнёнок дома.
        private const float HomeDistance = 2f;
        private const float PauseMin = 0.5f;
        private const float PauseMax = 2f;

        private Rigidbody2D body;
        private Vector2 startPos;
        private Vector2 wanderTarget;
        private float pauseTimer;
        private Transform player;
        private bool objectiveSent;
        private bool walking;
        private Rigidbody2D playerBody;

        public LambState State { get; private set; } = LambState.Wander;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            // Как у Касыма: сглаживать движение между кадрами физики, иначе рядом с плавной камерой дёргается.
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            if (sprite == null)
            {
                sprite = GetComponentInChildren<SpriteRenderer>();
            }

            startPos = transform.position;
            wanderTarget = startPos;
        }

        public override bool CanInteract() => State == LambState.Wander;

        public override void Interact()
        {
            if (State == LambState.Wander)
            {
                State = LambState.Follow;
            }
        }

        private void FixedUpdate()
        {
            Vector2 velocity = Vector2.zero;
            switch (State)
            {
                case LambState.Wander:
                    velocity = WanderVelocity();
                    break;
                case LambState.Follow:
                    velocity = FollowVelocity();
                    break;
            }

            body.linearVelocity = velocity;
            if (Mathf.Abs(velocity.x) > FlipSpeed && sprite != null)
            {
                sprite.flipX = velocity.x < 0f;
            }
        }

        private Vector2 WanderVelocity()
        {
            Vector2 pos = body.position;
            if (pauseTimer > 0f)
            {
                pauseTimer -= Time.fixedDeltaTime;
                return Vector2.zero;
            }

            if (Vector2.Distance(pos, wanderTarget) < 0.1f)
            {
                // Дошёл: постоял и выбрал новую точку в круге вокруг старта.
                pauseTimer = Random.Range(PauseMin, PauseMax);
                wanderTarget = startPos + Random.insideUnitCircle * WanderRadius;
                return Vector2.zero;
            }

            return (wanderTarget - pos).normalized * WanderSpeed;
        }

        private Vector2 FollowVelocity()
        {
            if (neighbor != null &&
                Vector2.Distance(body.position, neighbor.transform.position) < HomeDistance)
            {
                GoHome();
                return Vector2.zero;
            }

            if (player == null)
            {
                GameObject found = GameObject.FindGameObjectWithTag("Player");
                player = found != null ? found.transform : null;
                if (player == null)
                {
                    return Vector2.zero;
                }
                playerBody = player.GetComponent<Rigidbody2D>();
            }

            Vector2 playerVelocity = playerBody != null ? playerBody.linearVelocity : Vector2.zero;
            Vector2 toPlayer = (Vector2)player.position - body.position;
            float distance = toPlayer.magnitude;
            bool playerMoving = playerVelocity.sqrMagnitude > 0.01f;

            // Касым стоит и ягнёнок уже рядом — стоим (запас FollowMin..FollowStart против дёрганья).
            if (walking && !playerMoving && distance < FollowMin)
            {
                walking = false;
            }
            else if (!walking && distance > FollowStart)
            {
                walking = true;
            }
            if (!walking)
            {
                return Vector2.zero;
            }

            // Идём с той же скоростью, что Касым, и чуть подтягиваемся к точке в FollowMin позади него.
            // Так ягнёнок сдвигается по пикселям вместе с Касымом и камерой — без неровных шажков.
            Vector2 behind = (Vector2)player.position - toPlayer.normalized * FollowMin;
            Vector2 velocity = playerVelocity + (behind - body.position) * FollowPull;
            return Vector2.ClampMagnitude(velocity, FollowSpeed);
        }

        private void GoHome()
        {
            State = LambState.Home;
            neighbor.OnLambHome();
            if (!objectiveSent)
            {
                objectiveSent = true;
                GameEvents.ObjectiveDone("OBJ_L1_Lamb");
            }
        }
    }
}
