using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Shal
{
    // «Мозг» одной овцы: выбирает состояние и двигает овцу.
    // Перегон (A41): овцы не идут за Касымом, а уходят от него — он гонит отару перед собой.
    // Follow теперь значит «овца в отаре, её гонят» (имя состояния не меняли: его читают
    // аниматор, волки и мини-игры).
    [RequireComponent(typeof(Rigidbody2D))]
    public class SheepAgent : MonoBehaviour
    {
        // Все овцы в сцене: нужно, чтобы они не налезали друг на друга.
        public static readonly List<SheepAgent> All = new List<SheepAgent>();

        // Какая овца ближе всех к Касыму. Считаем один раз за кадр на всех овец, а не каждой заново.
        private static SheepAgent nearestToLeader;
        private static int nearestFrame = -1;

        // A41: Касым ближе этого — овца уходит от него.
        private const float PushRadius = 3f;
        // Скорость на краю PushRadius (доля от Speed). Вплотную — полная Speed.
        private const float PushMinPace = 0.3f;
        // Из чего складывается направление бегства: от Касыма, по его ходу, к отаре.
        private const float AwayWeight = 0.6f;
        private const float LeaderMoveWeight = 0.4f;
        private const float CohesionWeight = 0.3f;
        // Касым далеко: овца подходит к центру отары, если отошла дальше этого, медленным шагом.
        private const float HoldRadius = 1.5f;
        private const float HoldPace = 0.4f;
        // Медленнее этого считаем, что Касым стоит.
        private const float LeaderMoveSpeed = 0.1f;
        // Ближе этого считаем, что овца дошла до точки в загоне.
        private const float ArriveDistance = 0.05f;
        // Как часто овца меняет направление, секунды.
        private const float MinTurnTime = 2f;
        private const float MaxTurnTime = 4f;
        // Насколько паникующую овцу тянет к отаре. Меньше 1, чтобы бегство от волка было главным.
        private const float PanicCenterWeight = 0.5f;
        // Скорость по X меньше этой не разворачивает спрайт (чтобы не мигал).
        private const float FlipSpeed = 0.05f;
        // A30: сколько секунд овца гуляет в стороне.
        // Догонялку A30 (ускорение вслед за Касымом) A41 убрал: овцы за ним больше не бегут.
        private const float WanderTimeMin = 2f;
        private const float WanderTimeMax = 4f;
        // Паника проходит, только когда волк ушёл на столько дальше радиуса паники.
        // Без этого запаса овца дёргалась бы на границе. В GDD этого числа нет.
        private const float PanicExitMargin = 1f;
        // Расстояние между центрами двух цифр номера, в юнитах (4 px при PPU 16).
        private const float DigitSpacing = 0.25f;

        [SerializeField] private BalanceConfig balance;
        [SerializeField] private int index = 1;
        [SerializeField] private bool isLame;
        [SerializeField] private Transform leader;
        [SerializeField] private TMP_Text nameLabel;
        // Номер на спине: два SpriteRenderer-цифры (десятки и единицы) и спрайты 0–9.
        [SerializeField] private Transform numberMark;
        [SerializeField] private SpriteRenderer tensDigit;
        [SerializeField] private SpriteRenderer onesDigit;
        [SerializeField] private Sprite[] digitSprites;

        private Rigidbody2D body;
        private SpriteRenderer sprite;
        private WeatherType weather = WeatherType.Calm;
        private bool inCutscene;

        private Rigidbody2D leaderBody;
        private float leaderFarTime; // сколько секунд Касым дальше PushRadius
        private float wanderRollTimer;
        private bool wentAway;
        private float wanderTimeLeft;

        private Vector2 wanderDirection;
        private Vector2 penCenter;
        private float penRadius;
        private Vector2 penTarget;
        private float turnTimer;
        private float markBaseX;

        public int Index => index;
        public bool IsLame => isLame;
        public string SheepName { get; private set; } = "";
        public int SheepNumber { get; private set; }
        public SheepState State { get; private set; } = SheepState.Follow;

        public Transform Leader
        {
            get => leader;
            set
            {
                leader = value;
                leaderBody = null; // возьмём заново у нового лидера
            }
        }

        // Центр отары поставит FlockController. Пока пусто — паника считает центром Касыма.
        public Vector2? FlockCenter { get; set; }

        // Расстояние до центра остальных живых овец (считает FlockController). По нему
        // решаем, отстала ли овца: от Касыма мерить нельзя, он ходит позади отары.
        public float DistanceToFlock { get; set; }

        public float DistanceToLeader =>
            leader != null ? Vector2.Distance(transform.position, leader.position) : float.PositiveInfinity;

        private float Speed => isLame ? balance.sheepSpeed * balance.lameSpeedMultiplier : balance.sheepSpeed;

        private float SlowSpeed => Speed * balance.sheepWanderSpeedFactor;

        private float PanicExitRadius => balance.sheepPanicWolfDistance + PanicExitMargin;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            sprite = FindBodySprite();
            if (numberMark != null)
            {
                markBaseX = numberMark.localPosition.x;
            }
        }

        private void OnEnable()
        {
            All.Add(this);
            GameEvents.OnSheepMarked += HandleSheepMarked;
            GameEvents.OnSheepNumbered += HandleSheepNumbered;
            GameEvents.OnWeatherChanged += HandleWeatherChanged;
            GameEvents.OnCutsceneStart += HandleCutsceneStart;
            GameEvents.OnCutsceneEnd += HandleCutsceneEnd;
        }

        private void OnDisable()
        {
            All.Remove(this);
            nearestFrame = -1; // кэш ближайшей устарел: эта овца могла быть ею
            GameEvents.OnSheepMarked -= HandleSheepMarked;
            GameEvents.OnSheepNumbered -= HandleSheepNumbered;
            GameEvents.OnWeatherChanged -= HandleWeatherChanged;
            GameEvents.OnCutsceneStart -= HandleCutsceneStart;
            GameEvents.OnCutsceneEnd -= HandleCutsceneEnd;
        }

        private void Start()
        {
            RefreshLabelText();
            RefreshNumberMark();
        }

        private void Update() => ShowLabelIfClose();

        // Физику двигаем в FixedUpdate: он идёт с одинаковым шагом.
        private void FixedUpdate()
        {
            if (IsFrozen() || leader == null || State == SheepState.Dead)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            UpdateLeaderFar();
            UpdateState();

            Vector2 velocity = StateVelocity();
            body.linearVelocity = velocity;
            FlipSprite(velocity.x);
        }

        // Загнать овцу в круг (мазар, огненный круг).
        public void Enclose(Vector2 center, float radius)
        {
            if (State == SheepState.Dead)
            {
                return;
            }

            State = SheepState.Enclosed;
            penCenter = center;
            penRadius = radius;
            PickPenTarget();
        }

        public void Release()
        {
            if (State == SheepState.Enclosed)
            {
                State = SheepState.Follow;
            }
        }

        // Дать овце имя: из мини-игры с краской или из сохранения.
        public void SetName(string newName)
        {
            SheepName = newName;
            RefreshLabelText();
        }

        // Номер на спине (1–99) из мини-игры или из сохранения. 0 — номера нет.
        public void SetNumber(int number)
        {
            SheepNumber = Mathf.Clamp(number, 0, 99);
            RefreshNumberMark();
        }

        public void Kill()
        {
            if (State == SheepState.Dead)
            {
                return;
            }

            State = SheepState.Dead;
            body.linearVelocity = Vector2.zero;
            foreach (Collider2D part in GetComponentsInChildren<Collider2D>())
            {
                part.enabled = false;
            }
            GameEvents.SheepDied(index);
            gameObject.SetActive(false);
        }

        private bool IsFrozen() =>
            inCutscene || (GameManager.Instance != null && GameManager.Instance.IsPaused);

        // Считаем, сколько секунд Касым не подходит к овце.
        private void UpdateLeaderFar() =>
            leaderFarTime = DistanceToLeader < PushRadius ? 0f : leaderFarTime + Time.fixedDeltaTime;

        // Здесь все переходы между состояниями.
        private void UpdateState()
        {
            // Из загона выводит только Release().
            if (State == SheepState.Enclosed)
            {
                return;
            }

            // Волк важнее всего остального. Уже паникующая овца видит его дальше.
            float panicRadius = State == SheepState.Panic ? PanicExitRadius : balance.sheepPanicWolfDistance;
            if (Threats.TryGetNearest(transform.position, panicRadius, out _))
            {
                State = SheepState.Panic;
                return;
            }

            switch (State)
            {
                case SheepState.Panic:
                    State = SheepState.Follow;
                    break;
                case SheepState.Wander:
                    TryReturn();
                    break;
                default:
                    State = leaderFarTime > balance.sheepGrazeDelay ? SheepState.Graze : SheepState.Follow;
                    TryStartWander();
                    break;
            }
        }

        // Раз в секунду «бросаем кубик»: не уйти ли в сторону.
        private void TryStartWander()
        {
            wanderRollTimer += Time.fixedDeltaTime;
            if (wanderRollTimer < 1f)
            {
                return;
            }
            wanderRollTimer = 0f;

            float chance = balance.sheepWanderChance;
            if (isLame) chance *= balance.lameWanderMultiplier;
            if (weather == WeatherType.FogOrWind) chance *= balance.fogWanderMultiplier;

            if (Random.value < chance)
            {
                State = SheepState.Wander;
                wentAway = false;
                wanderTimeLeft = Random.Range(WanderTimeMin, WanderTimeMax);
                PickWanderDirection();
            }
        }

        // Возвращаемся, только если овца уже отходила, а теперь Касым снова рядом.
        // Иначе овца, стоявшая у ног Касыма, вернулась бы в тот же миг.
        // Погуляв 2–4 с, овца снова в отаре (Follow). За Касымом она не бежит (A41):
        // стоит или медленно подходит к овцам, а пригнать отставшую — дело игрока.
        private void TryReturn()
        {
            wanderTimeLeft -= Time.fixedDeltaTime;
            if (wanderTimeLeft <= 0f)
            {
                State = SheepState.Follow;
                return;
            }

            if (DistanceToLeader > balance.sheepReturnDistance)
            {
                wentAway = true;
            }
            else if (wentAway)
            {
                State = SheepState.Follow;
            }
        }

        private Vector2 StateVelocity()
        {
            switch (State)
            {
                case SheepState.Follow: return FollowVelocity();
                case SheepState.Wander: return WanderVelocity();
                case SheepState.Panic: return PanicVelocity();
                case SheepState.Enclosed: return EnclosedVelocity();
                default: return Vector2.zero; // Graze: стоит и щиплет траву
            }
        }

        private Vector2 FollowVelocity() =>
            DistanceToLeader < PushRadius ? PushedVelocity() : HoldVelocity();

        // Касым рядом: уходим от него и туда, куда он идёт, не теряя отару.
        private Vector2 PushedVelocity()
        {
            Vector2 position = transform.position;
            Vector2 direction = (position - (Vector2)leader.position).normalized * AwayWeight + Separation();

            Vector2 leaderVelocity = LeaderVelocity();
            if (leaderVelocity.magnitude > LeaderMoveSpeed)
            {
                direction += leaderVelocity.normalized * LeaderMoveWeight;
            }

            if (FlockCenter.HasValue)
            {
                // Ближе 1 ю к центру тяга слабеет, иначе овца дрожала бы вокруг него.
                direction += Vector2.ClampMagnitude(FlockCenter.Value - position, 1f) * CohesionWeight;
            }

            // Чем ближе Касым, тем быстрее.
            float pace = Mathf.Lerp(1f, PushMinPace, DistanceToLeader / PushRadius);
            return direction.normalized * (Speed * pace);
        }

        // Касым далеко: только держимся отары.
        private Vector2 HoldVelocity()
        {
            Vector2 move = Separation();
            if (FlockCenter.HasValue)
            {
                Vector2 toCenter = FlockCenter.Value - (Vector2)transform.position;
                if (toCenter.magnitude > HoldRadius)
                {
                    move += toCenter.normalized;
                }
            }
            return Vector2.ClampMagnitude(move, 1f) * (Speed * HoldPace);
        }

        private Vector2 LeaderVelocity()
        {
            if (leaderBody == null)
            {
                leaderBody = leader.GetComponent<Rigidbody2D>(); // берём один раз
            }
            return leaderBody != null ? leaderBody.linearVelocity : Vector2.zero;
        }

        // Толчок в сторону от слишком близких овец: чем ближе, тем сильнее.
        private Vector2 Separation()
        {
            Vector2 push = Vector2.zero;
            foreach (SheepAgent other in All)
            {
                if (other == this)
                {
                    continue;
                }

                Vector2 away = (Vector2)(transform.position - other.transform.position);
                float distance = away.magnitude;
                if (distance < balance.sheepSeparation)
                {
                    push += away.normalized * (1f - distance / balance.sheepSeparation);
                }
            }
            return push;
        }

        private Vector2 WanderVelocity()
        {
            turnTimer -= Time.fixedDeltaTime;
            if (turnTimer <= 0f)
            {
                PickWanderDirection();
            }
            return wanderDirection * SlowSpeed;
        }

        private void PickWanderDirection()
        {
            wanderDirection = Random.insideUnitCircle.normalized;
            turnTimer = Random.Range(MinTurnTime, MaxTurnTime);
        }

        // Бежим от волка и немного забираем к центру отары.
        private Vector2 PanicVelocity()
        {
            Vector2 position = transform.position;
            if (!Threats.TryGetNearest(position, PanicExitRadius, out Vector2 wolf))
            {
                return Vector2.zero;
            }

            Vector2 center = FlockCenter ?? (Vector2)leader.position;
            Vector2 direction = (position - wolf).normalized + (center - position).normalized * PanicCenterWeight;
            return direction.normalized * Speed;
        }

        private Vector2 EnclosedVelocity()
        {
            // Новая точка по таймеру. Дошли раньше — стоим и ждём.
            turnTimer -= Time.fixedDeltaTime;
            if (turnTimer <= 0f)
            {
                PickPenTarget();
            }

            Vector2 toTarget = penTarget - (Vector2)transform.position;
            return toTarget.magnitude > ArriveDistance ? toTarget.normalized * SlowSpeed : Vector2.zero;
        }

        // Точка всегда внутри круга, поэтому овца не выходит за радиус.
        private void PickPenTarget()
        {
            penTarget = penCenter + Random.insideUnitCircle * penRadius;
            turnTimer = Random.Range(MinTurnTime, MaxTurnTime);
        }

        private void FlipSprite(float speedX)
        {
            // Спрайт нарисован смотрящим вправо.
            if (sprite != null && Mathf.Abs(speedX) > FlipSpeed)
            {
                sprite.flipX = speedX < 0f;
                // Цифры не зеркалим, переносим только метку на другой бок.
                if (numberMark != null)
                {
                    Vector3 p = numberMark.localPosition;
                    p.x = sprite.flipX ? -markBaseX : markBaseX;
                    numberMark.localPosition = p;
                }
            }
        }

        private void RefreshLabelText()
        {
            if (nameLabel != null)
            {
                nameLabel.text = SheepName;
            }
        }

        private void ShowLabelIfClose()
        {
            if (nameLabel != null)
            {
                // Имя видно только у ближайшей овцы: когда овцы стоят рядом, надписи не налезают друг на друга.
                nameLabel.enabled = GetNearestToLeader() == this && DistanceToLeader < balance.sheepNameShowDistance;
            }
        }

        private static SheepAgent GetNearestToLeader()
        {
            if (nearestFrame != Time.frameCount)
            {
                nearestFrame = Time.frameCount;
                nearestToLeader = null;
                float best = float.PositiveInfinity;
                // В All только включённые овцы: убитые и выключенные из списка уже убраны.
                foreach (SheepAgent sheep in All)
                {
                    float distance = sheep.DistanceToLeader;
                    if (sheep.State != SheepState.Dead && distance < best)
                    {
                        best = distance;
                        nearestToLeader = sheep;
                    }
                }
            }
            return nearestToLeader;
        }

        private void HandleSheepMarked(int markedIndex, string sheepName)
        {
            if (markedIndex == index)
            {
                SetName(sheepName);
            }
        }

        private void HandleSheepNumbered(int numberedIndex, int number)
        {
            if (numberedIndex == index)
            {
                SetNumber(number);
            }
        }

        // Спрайт тела — первый рендерер, который не цифра номера.
        private SpriteRenderer FindBodySprite()
        {
            foreach (SpriteRenderer renderer in GetComponentsInChildren<SpriteRenderer>())
            {
                if (renderer != tensDigit && renderer != onesDigit)
                {
                    return renderer;
                }
            }
            return null;
        }

        // Одна цифра (1–9) стоит по центру, две — рядом друг с другом.
        private void RefreshNumberMark()
        {
            if (numberMark == null || tensDigit == null || onesDigit == null || digitSprites == null || digitSprites.Length < 10)
            {
                return;
            }

            numberMark.gameObject.SetActive(SheepNumber > 0);
            if (SheepNumber <= 0)
            {
                return;
            }

            bool twoDigits = SheepNumber >= 10;
            tensDigit.gameObject.SetActive(twoDigits);
            tensDigit.sprite = digitSprites[SheepNumber / 10];
            onesDigit.sprite = digitSprites[SheepNumber % 10];
            tensDigit.transform.localPosition = new Vector3(-DigitSpacing / 2f, 0f, 0f);
            onesDigit.transform.localPosition = new Vector3(twoDigits ? DigitSpacing / 2f : 0f, 0f, 0f);
        }

        private void HandleWeatherChanged(WeatherType newWeather) => weather = newWeather;

        private void HandleCutsceneStart(string cutsceneId) => inCutscene = true;

        private void HandleCutsceneEnd(string cutsceneId) => inCutscene = false;

        // Круги в редакторе, когда овца выделена: паника и радиус, с которого Касым её гонит.
        private void OnDrawGizmosSelected()
        {
            if (balance == null)
            {
                return;
            }

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, balance.sheepPanicWolfDistance);
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, PushRadius);
        }
    }
}
