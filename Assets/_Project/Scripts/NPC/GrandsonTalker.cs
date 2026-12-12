using UnityEngine;

namespace Shal
{
    // Внук обижен: в первый раз сердито отвечает (окно диалога), потом только отворачивается.
    public class GrandsonTalker : NpcTalker
    {
        [SerializeField] private SpriteRenderer sprite;
        // Спрайт спиной; если не задан, просто отражаем спрайт (flipX).
        [SerializeField] private Sprite backSprite;
        [SerializeField] private string[] angryIcons = { "ICON_AngryFace" };

        // Касым должен отойти дальше этого расстояния (юниты)...
        private const float ReturnDistance = 3f;
        // ...и столько секунд внук ещё стоит спиной.
        private const float ReturnDelay = 3f;

        private bool talkedOnce;
        private bool turnedAway;
        private float awayTimer;
        private Sprite frontSprite;
        private bool frontFlip;
        private Transform player;

        public bool TurnedAway => turnedAway;

        private void Awake()
        {
            if (sprite == null)
            {
                sprite = GetComponentInChildren<SpriteRenderer>();
            }

            frontSprite = sprite.sprite;
            frontFlip = sprite.flipX;
        }

        public override void Interact()
        {
            if (!talkedOnce)
            {
                talkedOnce = true;
                Talk(Dialogue, angryIcons);
                return;
            }

            TurnAway();
        }

        private void TurnAway()
        {
            turnedAway = true;
            awayTimer = 0f;
            if (backSprite != null)
            {
                sprite.sprite = backSprite;
            }
            else
            {
                sprite.flipX = !frontFlip;
            }
        }

        private void TurnBack()
        {
            turnedAway = false;
            sprite.sprite = frontSprite;
            sprite.flipX = frontFlip;
        }

        private void Update()
        {
            if (!turnedAway)
            {
                return;
            }

            if (player == null)
            {
                GameObject found = GameObject.FindGameObjectWithTag("Player");
                player = found != null ? found.transform : null;
            }

            bool far = player != null &&
                       Vector2.Distance(player.position, transform.position) > ReturnDistance;
            // Таймер идёт, только пока Касым далеко.
            awayTimer = far ? awayTimer + Time.deltaTime : 0f;
            if (awayTimer >= ReturnDelay)
            {
                TurnBack();
            }
        }
    }
}
