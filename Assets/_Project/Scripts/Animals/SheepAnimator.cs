using UnityEngine;

namespace Shal
{
    // Анимация овцы по её состоянию (SheepAgent) и скорости.
    // Хромой овце — свои кадры: идёт с прихрамыванием, больную ногу поджимает.
    // Поворот влево-вправо делает сам SheepAgent (flipX), здесь только кадры.
    [RequireComponent(typeof(SheepAgent))]
    public class SheepAnimator : FrameAnimator
    {
        [Header("Обычная овца")]
        [SerializeField] private Sprite[] idle;
        [SerializeField] private Sprite[] walk;
        [SerializeField] private Sprite[] graze;
        [SerializeField] private Sprite[] panic;

        [Header("Хромая овца")]
        [SerializeField] private Sprite[] lameIdle;
        [SerializeField] private Sprite[] lameWalk;
        [SerializeField] private Sprite[] lameGraze;
        [SerializeField] private Sprite[] lamePanic;

        private SheepAgent sheep;
        private Rigidbody2D rb;

        protected override void Awake()
        {
            base.Awake();
            sheep = GetComponent<SheepAgent>();
            rb = GetComponent<Rigidbody2D>();
        }

        protected override void Choose()
        {
            bool lame = sheep.IsLame;
            bool moving = rb != null && rb.linearVelocity.sqrMagnitude > 0.01f;

            if (sheep.State == SheepState.Panic)
            {
                Play(lame ? lamePanic : panic, 12f);           // бежит в панике — быстро
            }
            else if (sheep.State == SheepState.Graze)
            {
                Play(lame ? lameGraze : graze, 3f);            // щиплет траву
            }
            else if (moving)
            {
                Play(lame ? lameWalk : walk, lame ? 6f : 8f);  // хромая — медленнее
            }
            else
            {
                Play(lame ? lameIdle : idle, 2f);              // стоит, дёргает ухом
            }
        }
    }
}
