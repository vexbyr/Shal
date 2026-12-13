using UnityEngine;

namespace Shal
{
    // Невидимая зона: Касым вошёл — один раз открывается диалог (окно диалога роли 2).
    // Например A54, уровень 3: у брошенного джипа охотников Касым вспоминает про волчат.
    [RequireComponent(typeof(Collider2D))]
    public class DialogueZone : MonoBehaviour
    {
        [SerializeField] private DialogueData dialogue;

        private bool shown;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (shown || dialogue == null || other.attachedRigidbody == null || !other.attachedRigidbody.CompareTag("Player"))
            {
                return;
            }
            shown = true;
            GameEvents.ShowDialogue(dialogue);
        }
    }
}
