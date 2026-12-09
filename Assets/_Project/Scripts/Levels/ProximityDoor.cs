using UnityEngine;

namespace Shal
{
    // Дверь открывается, когда Касым подходит ближе radius, и закрывается, когда уходит.
    // Кадры: 0 — закрыта … последний — открыта; листаются по одному в обе стороны.
    // Только картинка: коллайдер постройки не меняется (внутрь не зайти).
    public class ProximityDoor : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer target;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float radius = 2.5f;
        [SerializeField] private float frameTime = 0.08f;

        private Transform player;
        private int index;
        private float timer;

        private void Update()
        {
            if (player == null)
            {
                GameObject found = GameObject.FindWithTag("Player");
                if (found == null)
                {
                    return;
                }
                player = found.transform;
            }

            bool near = Vector2.Distance(player.position, transform.position) < radius;
            int goal = near ? frames.Length - 1 : 0;
            timer += Time.deltaTime;
            if (index == goal || timer < frameTime)
            {
                return;
            }
            timer = 0f;
            index += goal > index ? 1 : -1;
            target.sprite = frames[index];
        }
    }
}
