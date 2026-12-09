using UnityEngine;

namespace Shal
{
    // Анимация волка по состоянию WolfAI:
    // кружит/крадётся — Run или Idle, перед рывком прижимается (Crouch),
    // рывок (Lunge, один раз), укус (Bite), получил головнёй и убегает — Hurt, потом Run,
    // убит — лежит (Dead). Красный цвет перед рывком и серый у трупа ставит сам WolfAI.
    [RequireComponent(typeof(WolfAI))]
    public class WolfAnimator : FrameAnimator
    {
        [SerializeField] private Sprite[] idle;
        [SerializeField] private Sprite[] run;
        [SerializeField] private Sprite[] crouch;
        [SerializeField] private Sprite[] lunge;
        [SerializeField] private Sprite[] bite;
        [SerializeField] private Sprite[] hurt;
        [SerializeField] private Sprite[] dead;

        private WolfAI wolf;
        private Rigidbody2D rb;
        private WolfState lastState;
        private bool hurtPlaying;

        protected override void Awake()
        {
            base.Awake();
            wolf = GetComponent<WolfAI>();
            rb = GetComponent<Rigidbody2D>();
            lastState = wolf.State;
        }

        protected override void Choose()
        {
            WolfState state = wolf.State;
            if (state != lastState)
            {
                // Убегает после ударов головнёй — сначала короткое «больно».
                hurtPlaying = state == WolfState.Flee;
                lastState = state;
            }

            switch (state)
            {
                case WolfState.Dead:
                    Play(dead, 1f, false);
                    break;
                case WolfState.Telegraph:
                    Play(crouch, 10f);                 // дрожит, прижавшись
                    break;
                case WolfState.Lunge:
                    Play(lunge, 10f, false);           // прыжок один раз, застывает в полёте
                    break;
                case WolfState.Bite:
                    Play(bite, 6f);
                    break;
                default:
                    if (hurtPlaying)
                    {
                        Play(hurt, 8f, false);
                        hurtPlaying = !Finished;
                        break;
                    }
                    bool moving = rb != null && rb.linearVelocity.sqrMagnitude > 0.01f;
                    if (moving)
                    {
                        Play(run, state == WolfState.Flee ? 14f : 10f);
                    }
                    else
                    {
                        Play(idle, 3f);
                    }
                    break;
            }
        }
    }
}
