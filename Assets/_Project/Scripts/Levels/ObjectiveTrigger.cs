using UnityEngine;

namespace Shal
{
    // Невидимая зона: Касым вошёл — цель выполнена.
    // Например «Мазар виден» (уровень 1) или «Овраг» (уровень 3).
    // Нужен Collider2D с галочкой Is Trigger; у Касыма тег Player.
    [RequireComponent(typeof(Collider2D))]
    public class ObjectiveTrigger : MonoBehaviour
    {
        [SerializeField] private ObjectiveManager objectives;
        [SerializeField] private string objectiveId = "OBJ_";

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player"))
            {
                objectives.Complete(objectiveId);
            }
        }
    }
}
