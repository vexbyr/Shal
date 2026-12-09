using UnityEngine;

namespace Shal
{
    // Покадровая анимация без Animator: массив спрайтов и таймер.
    // Наследник каждый кадр решает в Choose(), что играть (по состоянию животного),
    // а этот класс просто листает кадры с нужной скоростью.
    // На паузе (Time.timeScale = 0) анимация стоит вместе с игрой.
    public abstract class FrameAnimator : MonoBehaviour
    {
        [SerializeField] protected SpriteRenderer body;

        private Sprite[] frames;
        private float framesPerSecond;
        private bool loop;
        private int index;
        private float timer;

        // Однократная анимация (прыжок, ранение) дошла до последнего кадра.
        protected bool Finished { get; private set; }

        protected virtual void Awake()
        {
            if (body == null)
            {
                body = GetComponentInChildren<SpriteRenderer>();
            }
            timer = Random.value * 0.2f; // овцы в отаре шагают не в ногу
        }

        // Включить анимацию. Если она уже играет — только меняем скорость, кадр не сбрасываем.
        protected void Play(Sprite[] newFrames, float fps, bool repeat = true)
        {
            framesPerSecond = fps;
            if (newFrames == frames)
            {
                return;
            }
            frames = newFrames;
            loop = repeat;
            index = 0;
            Finished = false;
            Show();
        }

        protected abstract void Choose();

        // LateUpdate — после того, как скрипт поведения выбрал состояние и скорость в этом кадре.
        private void LateUpdate()
        {
            Choose();
            if (frames == null || frames.Length == 0 || framesPerSecond <= 0f)
            {
                return;
            }
            timer += Time.deltaTime;
            float step = 1f / framesPerSecond;
            while (timer >= step)
            {
                timer -= step;
                if (index < frames.Length - 1)
                {
                    index++;
                }
                else if (loop)
                {
                    index = 0;
                }
                else
                {
                    Finished = true;
                }
            }
            Show();
        }

        private void Show()
        {
            if (body != null && frames != null && frames.Length > 0)
            {
                body.sprite = frames[Mathf.Min(index, frames.Length - 1)];
            }
        }
    }
}
