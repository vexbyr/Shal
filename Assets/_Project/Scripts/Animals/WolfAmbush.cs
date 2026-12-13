using UnityEngine;

namespace Shal
{
    // A53: волки нападают не сразу. Пока Касым идёт по степи спокойно, стая в засаде
    // (у WolfPack снята галочка startHunting, у волков стоит startLurking).
    // Касым вошёл в эту зону — стая начинает охоту, Касым говорит «Волки!» (окно диалога).
    // Срабатывает один раз. Нужен Collider2D с Is Trigger; у Касыма тег Player.
    [RequireComponent(typeof(Collider2D))]
    public class WolfAmbush : MonoBehaviour
    {
        [SerializeField] private WolfPack pack;
        [SerializeField] private DialogueData line; // можно пусто

        private bool done;

        private void Awake() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (done || other.attachedRigidbody == null || !other.attachedRigidbody.CompareTag("Player"))
            {
                return;
            }
            done = true;
            if (pack != null)
            {
                pack.Hunt(); // вой и охота
            }
            if (line != null)
            {
                GameEvents.ShowDialogue(line);
            }
        }
    }
}
