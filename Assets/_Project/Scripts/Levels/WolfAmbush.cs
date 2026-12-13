using UnityEngine;

namespace Shal
{
    // A53, уровень 3: сначала спокойно идём по степи, потом нападают волки.
    // У стаи выключено «охотиться сразу» (startHunting), волки ждут в засаде.
    // Касым вошёл в эту зону — стая воет и начинает охоту (WolfPack.Hunt).
    [RequireComponent(typeof(Collider2D))]
    public class WolfAmbush : MonoBehaviour
    {
        [SerializeField] private WolfPack pack;

        private bool started;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (started || pack == null || other.attachedRigidbody == null || !other.attachedRigidbody.CompareTag("Player"))
            {
                return;
            }
            started = true;
            pack.Hunt();
        }
    }
}
