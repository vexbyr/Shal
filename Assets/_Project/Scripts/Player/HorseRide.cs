using UnityEngine;

namespace Shal
{
    // A45: Орлик в уровне 1. Касым подходит, жмёт «Действие» («Сесть на коня») —
    // и дальше едет верхом: быстрее (SpeedMode.Ride = balance.rideSpeed, 3 → 3,6).
    // Как это устроено:
    //  - сам Касым (его спрайт) прячется, а Орлик каждый кадр встаёт на место Касыма
    //    и показывает картинку «Касым на коне»: стоит — кадры rideIdle, едет — rideWalk;
    //  - смотрит туда же, куда Касым (flipX берём у спрайта Касыма);
    //  - слезть нельзя: весь уровень 1 Касым едет верхом (в уровне 2 Орлика привязывают, A50).
    public class HorseRide : Interactable
    {
        [SerializeField] private Sprite[] rideIdle;
        [SerializeField] private Sprite[] rideWalk;
        [SerializeField] private float idleFrameTime = 0.6f;
        [SerializeField] private float walkFrameTime = 0.12f;

        private SpriteRenderer horseSprite;
        private PlayerController rider;
        private SpriteRenderer riderSprite;
        private Rigidbody2D riderBody;
        private bool mounted;
        private float frameTimer;
        private int frame;

        public bool Mounted => mounted;

        private void Awake()
        {
            horseSprite = GetComponentInChildren<SpriteRenderer>();
        }

        // Пока Касым верхом, Орлик не предлагает «Сесть» — кнопка достаётся другим объектам.
        public override bool CanInteract() => !mounted;

        public override void Interact()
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

            // Фоновая «жизнь» Орлика (машет хвостом) больше не нужна — кадры ставим сами.
            AmbientFrames ambient = GetComponentInChildren<AmbientFrames>();
            if (ambient != null)
            {
                ambient.enabled = false;
            }
            // Кадры «на коне» с опорой внизу — картинку ставим ровно на точку объекта.
            horseSprite.transform.localPosition = Vector3.zero;
            // Конь больше не препятствие: он теперь под Касымом.
            foreach (Collider2D c in GetComponentsInChildren<Collider2D>())
            {
                c.enabled = false;
            }

            AudioManager.Instance?.PlaySfx("SFX_Horse_Neigh");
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
            horseSprite.flipX = riderSprite.flipX;
        }
    }
}
