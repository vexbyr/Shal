using UnityEngine;

namespace Shal
{
    // A53, уровень 3: сначала спокойно идём по степи, потом нападают волки.
    // У стаи выключено «охотиться сразу» (startHunting), волки ждут в засаде.
    // Касым вошёл в эту зону — стая воет и начинает охоту (WolfPack.Hunt).
    // A63: заодно Касым говорит «Волки! Головню из костра!» — игрок понимает, что делать.
    [RequireComponent(typeof(Collider2D))]
    public class WolfAmbush : MonoBehaviour
    {
        [SerializeField] private WolfPack pack;
        [SerializeField] private DialogueData line; // A63: реплика Касыма (можно оставить пустой)

        private bool started;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (started || pack == null || other.attachedRigidbody == null || !other.attachedRigidbody.CompareTag("Player"))
            {
                return;
            }
            started = true;
            pack.Hunt();
            if (line != null)
            {
                GameEvents.ShowDialogue(line);
            }
        }
    }
}
