using UnityEngine;

namespace Shal
{
    // Фоновая «жизнь»: проиграть кадры по порядку, потом постоять на первом кадре
    // случайную паузу и повторить. Ставни хлопают на ветру, Орлик опускает голову
    // и машет хвостом. Пауза случайная — иначе движение выглядит как часы.
    public class AmbientFrames : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer target;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float frameTime = 0.25f;
        [SerializeField] private float minPause = 2f;
        [SerializeField] private float maxPause = 6f;

        private int index;
        private float wait;

        private void OnEnable()
        {
            wait = Random.Range(0f, maxPause); // одинаковые объекты не двигаются хором
        }

        private void Update()
        {
            if (frames == null || frames.Length == 0)
            {
                return;
            }
            wait -= Time.deltaTime;
            if (wait > 0f)
            {
                return;
            }
            index = (index + 1) % frames.Length;
            target.sprite = frames[index];
            wait = index == 0 ? Random.Range(minPause, maxPause) : frameTime;
        }
    }
}
