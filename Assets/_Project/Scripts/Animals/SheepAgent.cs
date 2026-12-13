using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Shal
{
    // «Мозг» одной овцы: выбирает состояние и двигает овцу.
    // A59: овцы снова идут за Касымом (перегон A41 отменён — решение 13 дек, DECISIONS.md).
    [RequireComponent(typeof(Rigidbody2D))]
    public class SheepAgent : MonoBehaviour
    {
        // Все овцы в сцене: нужно, чтобы они не налезали друг на друга.
        public static readonly List<SheepAgent> All = new List<SheepAgent>();

        // Какая овца ближе всех к Касыму. Считаем один раз за кадр на всех овец, а не каждой заново.
        private static SheepAgent nearestToLeader;
        private static int nearestFrame = -1;

        // Касым «стоит», пока не отошёл от точки остановки дальше этого.
        private const float LeaderStillDistance = 0.05f;
        // Ближе этого считаем, что овца дошла до точки в загоне.
        private const float ArriveDistance = 0.05f;
        // Как часто овца меняет направление, секунды.
        private const float MinTurnTime = 2f;
        private const float MaxTurnTime = 4f;
        // Насколько паникующую овцу тянет к отаре. Меньше 1, чтобы бегство от волка было главным.
        private const float PanicCenterWeight = 0.5f;
        // Скорость по X меньше этой не разворачивает спрайт (чтобы не мигал).
        private const float FlipSpeed = 0.05f;
        // A30: отставшая овца догоняет Касыма быстрее, чем он идёт (иначе при равной скорости не догнать).
        // Ускорение растёт от sheepFollowMax до sheepFollowMax + CatchUpRamp.
        private const float CatchUpFactor = 1.4f;
        private const float CatchUpRamp = 2f;
        // A30: сколько секунд овца гуляет в стороне, потом сама идёт к отаре.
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

        private Vector2 leaderStopPoint;
        private float leaderStillTime;
        private float wanderRollTimer;
        private bool catchingUp; // A59: овца отстала и догоняет Касыма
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
            set => leader = value;
        }

        // Центр отары поставит FlockController. Пока пусто — центром считаем Касыма.
        public Vector2? FlockCenter { get; set; }

        // Расстояние до центра остальных живых овец (считает FlockController).
        // По нему отаре и волкам видно, что овца отстала.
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

            UpdateLeaderStill();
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

        // Считаем, сколько секунд Касым стоит на месте.
        private void UpdateLeaderStill()
        {
            Vector2 position = leader.position;
            if (Vector2.Distance(position, leaderStopPoint) > LeaderStillDistance)
            {
                leaderStopPoint = position;
                leaderStillTime = 0f;
            }
            else
            {
                leaderStillTime += Time.fixedDeltaTime;
            }
        }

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
                    // A59: отстала дальше sheepLostDistance — догоняет, пока не подойдёт к Касыму
                    // ближе sheepFollowMax. Только потом может пастись, когда Касым стоит.
                    if (DistanceToLeader > balance.sheepLostDistance) catchingUp = true;
                    else if (DistanceToLeader <= balance.sheepFollowMax) catchingUp = false;
                    State = leaderStillTime > balance.sheepGrazeDelay && !catchingUp ? SheepState.Graze : SheepState.Follow;
                    TryStartWander();
                    break;
            }
        }

        // Раз в секунду «бросаем кубик»: не уйти ли в сторону.
        private void TryStartWander()
        {
            if (catchingUp)
            {
                return; // A59: догоняя отару, в сторону не уходит
            }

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
        // A30: погуляв 2–4 с, овца сама идёт обратно к отаре и догоняет её.
        // Отстать надолго теперь можно только редко: хромая (медленнее Касыма)
        // или овца, которую волк разогнал паникой далеко от Касыма.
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

        private Vector2 FollowVelocity()
        {
            Vector2 toLeader = (Vector2)(leader.position - transform.position);

            // 0 на расстоянии Min и ближе, 1 на расстоянии Max и дальше, между — плавно.
            float distance = toLeader.magnitude;
            float pace = Mathf.InverseLerp(balance.sheepFollowMin, balance.sheepFollowMax, distance);
            Vector2 move = toLeader.normalized * pace + Separation();

            // Ближе Min овца отходит от Касыма, а не толкает его.
            if (distance < balance.sheepFollowMin)
            {
                move -= toLeader.normalized * (1f - distance / balance.sheepFollowMin);
            }

            // A30: отстала — бежит быстрее, чтобы догнать.
            float catchUp = Mathf.Lerp(1f, CatchUpFactor,
                Mathf.InverseLerp(balance.sheepFollowMax, balance.sheepFollowMax + CatchUpRamp, distance));
            return Vector2.ClampMagnitude(move, 1f) * Speed * catchUp;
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

        // Круги в редакторе, когда овца выделена: паника и следование.
        private void OnDrawGizmosSelected()
        {
            if (balance == null)
            {
                return;
            }

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, balance.sheepPanicWolfDistance);
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, balance.sheepFollowMin);
            Gizmos.DrawWireSphere(transform.position, balance.sheepFollowMax);
        }
    }
}
