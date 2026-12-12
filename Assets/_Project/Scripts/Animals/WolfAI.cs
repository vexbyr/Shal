using System.Collections.Generic;
using UnityEngine;

namespace Shal
{
    // «Мозг» одного волка: кружит вокруг отары, предупреждает красным, делает рывок и кусает.
    [RequireComponent(typeof(Rigidbody2D))]
    public class WolfAI : MonoBehaviour
    {
        // Все волки в сцене: этот список понадобится WolfPack и CombatSystem.
        public static readonly List<WolfAI> All = new List<WolfAI>();

        // Чисел ниже в GDD нет.
        // Ближе этого рывок достал цель.
        private const float BiteRange = 0.6f;
        // Сколько волк стоит после укуса, секунды.
        private const float BiteTime = 0.3f;
        // Насколько дальше точки цели волк может пролететь в рывке.
        private const float LungeOvershoot = 1f;
        // A29: наведение в рывке — на сколько градусов в секунду волк доворачивает к цели.
        // По овце слабое: если её вовремя довели до отары, она успевает уйти.
        // По Касыму немного сильнее (110°/с), но от рывка всё равно можно уйти уклоном в сторону.
        private const float SheepTurnSpeed = 90f;
        private const float PlayerTurnSpeed = 110f;
        // С наведением путь длиннее прямой: запас дистанции рывка.
        private const float LungeRangeFactor = 1.4f;
        // Скорость по X меньше этой не разворачивает спрайт (чтобы не мигал).
        private const float FlipSpeed = 0.05f;

        [SerializeField] private BalanceConfig balance;
        [SerializeField] private Transform player;           // Касым
        [SerializeField] private bool startLurking;          // начать в Lurk
        [SerializeField] private bool attackOnOwn = true;    // атаковать самому, без WolfPack
        [SerializeField] private SpriteRenderer body;        // краснеет перед рывком

        private readonly List<Vector2> fires = new List<Vector2>();
        private Rigidbody2D rb;
        private Collider2D hitbox;
        private Color normalColor;
        private bool inCutscene;
        private int health;

        private float timer;          // сколько секунд волк в текущем состоянии
        private float circleRadius;
        private float circleSide;     // 1 или -1: в какую сторону обходить
        private Transform target;     // кого атакуем
        private SheepAgent targetSheep; // пусто, если цель — Касым
        private Vector2 lungeDirection;
        private float lungeDistanceLeft;
        private Vector2 fleeFrom;

        public WolfState State { get; private set; }

        public bool IsAttacking =>
            State == WolfState.Telegraph || State == WolfState.Lunge || State == WolfState.Bite;

        public Transform Player
        {
            get => player;
            set => player = value;
        }

        // WolfPack ставит false: тогда волк атакует только по приказу стаи.
        public bool AttackOnOwn
        {
            get => attackOnOwn;
            set => attackOnOwn = value;
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            hitbox = GetComponent<Collider2D>();
            // Волк проходит сквозь овец и Касыма: иначе овцы вокруг Касыма
            // останавливают рывок и укус никогда не достаёт.
            if (hitbox != null)
            {
                hitbox.isTrigger = true;
            }

            if (body == null)
            {
                body = GetComponentInChildren<SpriteRenderer>();
            }
            if (body != null)
            {
                normalColor = body.color;
            }

            health = balance.wolfHealth;

            if (startLurking)
            {
                State = WolfState.Lurk;
            }
            else
            {
                StartCircle();
            }
        }

        private void OnEnable()
        {
            All.Add(this);
            if (State != WolfState.Dead)
            {
                Threats.Register(transform); // овцы начнут нас бояться
            }
            GameEvents.OnFireLit += HandleFireLit;
            GameEvents.OnCutsceneStart += HandleCutsceneStart;
            GameEvents.OnCutsceneEnd += HandleCutsceneEnd;
        }

        private void OnDisable()
        {
            All.Remove(this);
            Threats.Unregister(transform);
            GameEvents.OnFireLit -= HandleFireLit;
            GameEvents.OnCutsceneStart -= HandleCutsceneStart;
            GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;
        }

        // Физику двигаем в FixedUpdate: он идёт с одинаковым шагом.
        private void FixedUpdate()
        {
            // На паузе и в катсцене волк стоит, таймеры тоже.
            if (IsFrozen() || State == WolfState.Dead)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }

            CheckFires();
            timer += Time.fixedDeltaTime;
            UpdateState();

            Vector2 velocity = StateVelocity();
            rb.linearVelocity = velocity;
            FlipSprite(velocity.x);
        }

        // Из засады начать охоту: зовут уровень, катсцена или WolfPack.
        public void Hunt()
        {
            if (State == WolfState.Lurk)
            {
                StartCircle();
            }
        }

        // Начать атаку. false — не получилось: волк занят, цели нет или она у огня.
        public bool OrderAttack()
        {
            if (State != WolfState.Circle || !TryPickTarget() || IsNearFire(target.position))
            {
                return false;
            }

            ChangeState(WolfState.Telegraph);
            AudioManager.Instance?.PlaySfx("SFX_Wolf_Growl");
            return true;
        }

        // Испугать: волк убегает прочь от точки (головня, костёр).
        public void Scare(Vector2 from)
        {
            if (State == WolfState.Dead)
            {
                return;
            }

            bool wasFleeing = State == WolfState.Flee; // повторный испуг в бегстве не визжит заново
            fleeFrom = from;
            ChangeState(WolfState.Flee);
            if (!wasFleeing)
            {
                AudioManager.Instance?.PlaySfx("SFX_Wolf_Yelp");
            }
        }

        // Урон в бою уровня 4.
        public void TakeDamage(int amount)
        {
            if (amount <= 0 || State == WolfState.Dead)
            {
                return;
            }

            health -= amount;
            if (health <= 0)
            {
                Die();
            }
        }

        // Все смены состояния идут здесь: таймер с нуля, цвет — по новому состоянию.
        private void ChangeState(WolfState next)
        {
            State = next;
            timer = 0f;

            if (body != null)
            {
                body.color = next == WolfState.Telegraph ? Color.red : normalColor;
            }
        }

        // Новый заход на круг: свой радиус и своя сторона обхода.
        private void StartCircle()
        {
            circleRadius = Random.Range(balance.wolfCircleRadiusMin, balance.wolfCircleRadiusMax);
            circleSide = Random.value < 0.5f ? 1f : -1f;
            ChangeState(WolfState.Circle);
        }

        // Здесь переходы по времени и расстоянию. Lurk сам не кончается.
        private void UpdateState()
        {
            switch (State)
            {
                case WolfState.Circle:
                    TryAttackOnOwn();
                    break;
                case WolfState.Telegraph:
                    if (timer >= balance.wolfTelegraphTime) StartLunge();
                    break;
                case WolfState.Lunge:
                    UpdateLunge();
                    break;
                case WolfState.Bite:
                    if (timer >= BiteTime) StartCircle();
                    break;
                case WolfState.Flee:
                    if (timer >= balance.wolfFleeTime) StartCircle();
                    break;
            }
        }

        private void TryAttackOnOwn()
        {
            if (attackOnOwn && timer >= balance.packAttackPause)
            {
                timer = 0f; // не вышло — попробуем снова через паузу
                OrderAttack();
            }
        }

        // Цель — ближайшая отставшая овца. Отставших нет — Касым.
        private bool TryPickTarget()
        {
            targetSheep = null;
            float best = float.PositiveInfinity;

            foreach (SheepAgent sheep in SheepAgent.All)
            {
                // Хромую овцу волки не трогают: по сюжету (GDD «Жертва хромой овцы»)
                // она доживает до прощания с Касымом. Решение Данияла 12 дек.
                if (sheep.IsLame)
                {
                    continue;
                }

                bool lagging = sheep.State != SheepState.Dead && sheep.Leader != null
                    && sheep.DistanceToLeader > balance.sheepLostDistance;
                float distance = Vector2.Distance(transform.position, sheep.transform.position);

                if (lagging && distance < best)
                {
                    best = distance;
                    targetSheep = sheep;
                }
            }

            target = targetSheep != null ? targetSheep.transform : player;
            return target != null;
        }

        private bool IsTargetAlive() =>
            target != null && target.gameObject.activeInHierarchy;

        // Запоминаем, где цель сейчас: дальше волк летит по прямой, и от рывка можно уйти.
        private void StartLunge()
        {
            if (!IsTargetAlive())
            {
                StartCircle();
                return;
            }

            Vector2 toTarget = target.position - transform.position;
            lungeDirection = toTarget.normalized;
            lungeDistanceLeft = toTarget.magnitude * LungeRangeFactor + LungeOvershoot;
            ChangeState(WolfState.Lunge);
        }

        private void UpdateLunge()
        {
            if (IsTargetAlive() && ReachedTarget())
            {
                Bite();
                return;
            }

            if (IsTargetAlive())
            {
                SteerToTarget();
            }

            lungeDistanceLeft -= balance.wolfLungeSpeed * Time.fixedDeltaTime;
            if (lungeDistanceLeft <= 0f)
            {
                StartCircle(); // промахнулся
            }
        }

        // A29: в полёте волк немного поворачивает к тому месту, где цель сейчас,
        // а не летит в точку, где она стояла в начале рывка. Повернуть можно только
        // на ограниченный угол за кадр — поэтому от рывка всё ещё можно увернуться.
        private void SteerToTarget()
        {
            Vector2 toTarget = target.position - transform.position;
            if (toTarget.sqrMagnitude < 0.0001f)
            {
                return;
            }
            float turnSpeed = targetSheep != null ? SheepTurnSpeed : PlayerTurnSpeed;
            float maxRadians = turnSpeed * Mathf.Deg2Rad * Time.fixedDeltaTime;
            lungeDirection = Vector3.RotateTowards(lungeDirection, toTarget.normalized, maxRadians, 0f);
        }

        // Достал, если подлетел к цели ближе BiteRange.
        private bool ReachedTarget() =>
            Vector2.Distance(transform.position, target.position) <= BiteRange;

        private void Bite()
        {
            ChangeState(WolfState.Bite);
            AudioManager.Instance?.PlaySfx("SFX_Wolf_Bite");

            if (targetSheep != null)
            {
                targetSheep.Kill();
            }
            else
            {
                GameEvents.DamagePlayer(balance.wolfBiteDamage);
            }
        }

        private Vector2 StateVelocity()
        {
            switch (State)
            {
                case WolfState.Circle: return CircleVelocity();
                case WolfState.Lunge: return lungeDirection * balance.wolfLungeSpeed;
                case WolfState.Flee: return FleeVelocity();
                default:
                    FaceHuntCenter(); // Lurk, Telegraph, Bite: стоит
                    return Vector2.zero;
            }
        }

        // Бежим по касательной к кругу и подправляемся, если ушли внутрь или наружу.
        private Vector2 CircleVelocity()
        {
            if (!TryGetHuntCenter(out Vector2 center))
            {
                return Vector2.zero;
            }

            Vector2 fromCenter = (Vector2)transform.position - center;
            Vector2 outward = fromCenter.sqrMagnitude > 0f ? fromCenter.normalized : Vector2.right;
            Vector2 along = Vector2.Perpendicular(outward) * circleSide;
            Vector2 correction = outward * Mathf.Clamp(circleRadius - fromCenter.magnitude, -1f, 1f);

            return (along + correction).normalized * balance.wolfRunSpeed;
        }

        private Vector2 FleeVelocity()
        {
            Vector2 away = (Vector2)transform.position - fleeFrom;
            Vector2 direction = away.sqrMagnitude > 0f ? away.normalized : Vector2.right;
            return direction * balance.wolfRunSpeed;
        }

        // Центр охоты — середина живых овец. Овец нет — Касым.
        private bool TryGetHuntCenter(out Vector2 center)
        {
            Vector2 sum = Vector2.zero;
            int count = 0;
            foreach (SheepAgent sheep in SheepAgent.All)
            {
                if (sheep.State != SheepState.Dead)
                {
                    sum += (Vector2)sheep.transform.position;
                    count++;
                }
            }

            if (count > 0)
            {
                center = sum / count;
                return true;
            }

            center = player != null ? (Vector2)player.position : Vector2.zero;
            return player != null;
        }

        private bool IsNearFire(Vector2 point)
        {
            foreach (Vector2 fire in fires)
            {
                if (Vector2.Distance(point, fire) < balance.wolfFearFireRadius)
                {
                    return true;
                }
            }
            return false;
        }

        // Подошёл к костру — убегай.
        private void CheckFires()
        {
            foreach (Vector2 fire in fires)
            {
                bool close = Vector2.Distance(transform.position, fire) < balance.wolfFearFireRadius;
                // От этого же костра уже бежим — таймер бегства не сбрасываем.
                bool alreadyFleeing = State == WolfState.Flee && fleeFrom == fire;

                if (close && !alreadyFleeing)
                {
                    Scare(fire);
                    return;
                }
            }
        }

        private void Die()
        {
            ChangeState(WolfState.Dead);
            rb.linearVelocity = Vector2.zero;
            foreach (Collider2D part in GetComponentsInChildren<Collider2D>())
            {
                part.enabled = false;
            }
            Threats.Unregister(transform);
            if (body != null)
            {
                body.color = Color.gray; // труп остаётся лежать
            }
        }

        private bool IsFrozen() =>
            inCutscene || (GameManager.Instance != null && GameManager.Instance.IsPaused);

        private void FaceHuntCenter()
        {
            if (body != null && TryGetHuntCenter(out Vector2 center))
            {
                body.flipX = center.x < transform.position.x;
            }
        }

        private void FlipSprite(float speedX)
        {
            // Спрайт нарисован смотрящим вправо.
            if (body != null && Mathf.Abs(speedX) > FlipSpeed)
            {
                body.flipX = speedX < 0f;
            }
        }

        private void HandleFireLit(Vector2 position) => fires.Add(position);

        private void HandleCutsceneStart(string cutsceneId) => inCutscene = true;

        private void HandleCutsceneEnd(string cutsceneId) => inCutscene = false;

        // Круги в редакторе, когда волк выделен: кружение и страх огня.
        private void OnDrawGizmosSelected()
        {
            if (balance == null)
            {
                return;
            }

            if (TryGetHuntCenter(out Vector2 center))
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(center, balance.wolfCircleRadiusMin);
                Gizmos.DrawWireSphere(center, balance.wolfCircleRadiusMax);
            }

            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawWireSphere(transform.position, balance.wolfFearFireRadius);
            foreach (Vector2 fire in fires)
            {
                Gizmos.DrawWireSphere(fire, balance.wolfFearFireRadius);
            }
        }
    }
}
