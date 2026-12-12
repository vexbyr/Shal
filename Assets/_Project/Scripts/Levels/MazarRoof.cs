using UnityEngine;

namespace Shal
{
    // A49: крыша мазара. Снаружи она закрывает всё, что внутри (надгробие, костёр, овец).
    // Касым зашёл в мазар (ноги внутри зоны-коллайдера комнаты) — крыша плавно исчезает,
    // вышел — появляется. Касыма находим по тегу Player, как ObjectiveTrigger.
    // Каждый кадр просто проверяем «точка Касыма внутри зоны?» — так надёжнее, чем считать
    // OnTriggerEnter/Exit (они теряются, если Касыма переставили, например на чекпоинт).
    [RequireComponent(typeof(Collider2D))]
    public class MazarRoof : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer roof;
        [SerializeField] private float fadeTime = 0.3f;

        private Collider2D zone;
        private Transform player;
        private float alpha = 1f;

        private void Awake()
        {
            zone = GetComponent<Collider2D>();
            zone.isTrigger = true; // зона только для проверки, сквозь неё ходят
        }

        private void Update()
        {
            if (roof == null)
            {
                return;
            }
            if (player == null)
            {
                GameObject go = GameObject.FindWithTag("Player");
                player = go != null ? go.transform : null;
            }
            bool inside = player != null && zone.OverlapPoint(player.position);

            // В катсцене или на паузе время стоит — крыша всё равно доигрывает.
            float step = fadeTime > 0f ? Time.unscaledDeltaTime / fadeTime : 1f;
            alpha = Mathf.MoveTowards(alpha, inside ? 0f : 1f, step);
            Color c = roof.color;
            c.a = alpha;
            roof.color = c;
            roof.enabled = alpha > 0f;
        }
    }
}
