using UnityEngine;

namespace Shal
{
    // A45: Орлик в уровне 1. Касым подходит, жмёт «Действие» («Сесть на коня») —
    // и дальше едет верхом: быстрее (SpeedMode.Ride = balance.rideSpeed, 3 → 3,6).
    // Как это устроено:
    //  - сам Касым (его спрайт) прячется, а Орлик каждый кадр встаёт на место Касыма
    //    и показывает картинку «Касым на коне»: стоит — кадры rideIdle, едет — rideWalk;
    //  - смотрит туда, куда едет по горизонтали; вверх-вниз — в последнюю сторону (A61);
    //  - слезть самому нельзя: весь уровень 1 Касым едет верхом;
    //  - в уровне 2 (A50) Касым въезжает верхом (startMounted) и привязывает Орлика к дереву
    //    у мазара — это делает HorseTie, вызывая Dismount().
    public class HorseRide : Interactable
    {
        [SerializeField] private Sprite[] rideIdle;
        [SerializeField] private Sprite[] rideWalk;
        [SerializeField] private float idleFrameTime = 0.6f;
        [SerializeField] private float walkFrameTime = 0.12f;
        [SerializeField] private bool startMounted; // уровень 2: Касым уже верхом

        private SpriteRenderer horseSprite;
        private PlayerController rider;
        private SpriteRenderer riderSprite;
        private Rigidbody2D riderBody;
        private bool mounted;
        private bool tied; // привязан к дереву — больше не садимся
        private Sprite standingSprite;
        private Vector3 standingArtPosition;
        private bool standingFlip;
        private bool facingLeft; // A61: последняя сторона, куда конь ехал по горизонтали
        private float frameTimer;
        private int frame;

        public bool Mounted => mounted;

        private void Awake()
        {
            horseSprite = GetComponentInChildren<SpriteRenderer>();
            standingSprite = horseSprite.sprite;
            standingArtPosition = horseSprite.transform.localPosition;
            standingFlip = horseSprite.flipX;
        }

        private void Start()
        {
            if (startMounted)
            {
                Mount();
            }
        }

        // Пока Касым верхом, Орлик не предлагает «Сесть» — кнопка достаётся другим объектам.
        public override bool CanInteract() => !mounted && !tied;

        public override void Interact()
        {
            Mount();
            AudioManager.Instance?.PlaySfx("SFX_Horse_Neigh");
        }

        // Слезть и оставить Орлика стоять в точке place (у дерева). Вызывает HorseTie.
        public void Dismount(Vector3 place)
        {
            if (!mounted)
            {
                return;
            }
            mounted = false;
            tied = true;
            rider.SetSpeedMode(SpeedMode.Walk);
            riderSprite.enabled = true;

            transform.position = place;
            horseSprite.sprite = standingSprite;
            horseSprite.transform.localPosition = standingArtPosition;
            horseSprite.flipX = standingFlip;
            SetStandingParts(true);
        }

        private void Mount()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                return;
            }

            rider = player.GetComponent<PlayerController>();
            riderSprite = player.GetComponent<SpriteRenderer>();
            riderBody = player.GetComponent<Rigidbody2D>();
            mounted = true;

            rider.SetSpeedMode(SpeedMode.Ride);
            riderSprite.enabled = false; // вместо Касыма рисуем «Касыма на коне»
            facingLeft = riderSprite.flipX; // сел — смотрим туда же, куда смотрел Касым

            // Кадры «на коне» с опорой внизу — картинку ставим ровно на точку объекта.
            horseSprite.transform.localPosition = Vector3.zero;
            SetStandingParts(false);
        }

        // Стоящий Орлик машет хвостом (AmbientFrames) и не даёт пройти сквозь себя (коллайдер).
        // Верхом это выключаем: кадры ставим сами, а конь — под Касымом.
        private void SetStandingParts(bool standing)
        {
            AmbientFrames ambient = GetComponentInChildren<AmbientFrames>();
            if (ambient != null)
            {
                ambient.enabled = standing;
            }
            foreach (Collider2D c in GetComponentsInChildren<Collider2D>())
            {
                c.enabled = standing;
            }
        }

        private void LateUpdate()
        {
            if (!mounted || rider == null)
            {
                return;
            }

            // Ноги коня там же, где ноги Касыма: у обоих точка опоры внизу по центру.
            transform.position = rider.transform.position;
            // Касыма могли снова показать (конец катсцены и т. п.) — прячем обратно.
            riderSprite.enabled = false;

            bool moving = riderBody != null && riderBody.linearVelocity.sqrMagnitude > 0.01f;
            Sprite[] frames = moving ? rideWalk : rideIdle;
            float frameTime = moving ? walkFrameTime : idleFrameTime;
            if (frames == null || frames.Length == 0)
            {
                return;
            }

            frameTimer += Time.deltaTime;
            if (frameTimer >= frameTime)
            {
                frameTimer = 0f;
                frame++;
            }
            horseSprite.sprite = frames[frame % frames.Length];
            // A61: раньше брали flipX у Касыма, но при «влево + вверх» Касым смотрит вверх,
            // его зеркало сбрасывается — и конь ехал влево мордой вправо. Теперь смотрим,
            // куда конь реально едет по горизонтали; строго вверх-вниз — прежняя сторона.
            float vx = riderBody != null ? riderBody.linearVelocity.x : 0f;
            if (Mathf.Abs(vx) > 0.05f)
            {
                facingLeft = vx < 0f;
            }
            horseSprite.flipX = facingLeft;
        }
    }
}
