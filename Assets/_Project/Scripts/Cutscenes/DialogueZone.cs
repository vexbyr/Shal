using UnityEngine;

namespace Shal
{
    // Зона-реплика: Касым вошёл — один раз открывается окно диалога (A54: у брошенного джипа охотников).
    // Нужен Collider2D с Is Trigger; у Касыма тег Player.
    [RequireComponent(typeof(Collider2D))]
    public class DialogueZone : MonoBehaviour
    {
        [SerializeField] private DialogueData dialogue;

        private bool done;

        private void Awake() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (done || dialogue == null || other.attachedRigidbody == null || !other.attachedRigidbody.CompareTag("Player"))
            {
                return;
            }
            done = true;
            GameEvents.ShowDialogue(dialogue);
        }
    }
}
