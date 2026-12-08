using UnityEngine;

namespace Shal
{
    // Загон: мазар на уровне 2, огненный круг на уровне 4.
    // Овца зашла в зону → остаётся внутри (SheepAgent.Enclose).
    // Внутри все живые овцы → цель уровня выполнена.
    [RequireComponent(typeof(Collider2D))]
    public class SheepPen : MonoBehaviour
    {
        [SerializeField] private ObjectiveManager objectives;
        [SerializeField] private string objectiveId = "OBJ_";
        // Куда сбиваются овцы внутри и как далеко бродят от этой точки.
        [SerializeField] private Transform center;
        [SerializeField] private float radius = 1.5f;

        private bool done;

        private Vector2 Center => center != null ? (Vector2)center.position : (Vector2)transform.position;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.attachedRigidbody == null)
            {
                return;
            }

            SheepAgent sheep = other.attachedRigidbody.GetComponent<SheepAgent>();
            if (sheep != null && sheep.State != SheepState.Dead)
            {
                sheep.Enclose(Center, radius);
            }
        }

        private void Update()
        {
            if (!done && AllSheepInside())
            {
                done = true;
                if (objectives != null)
                {
                    objectives.Complete(objectiveId);
                }
            }
        }

        private static bool AllSheepInside()
        {
            int alive = 0;
            foreach (SheepAgent sheep in SheepAgent.All)
            {
                if (sheep.State == SheepState.Dead)
                {
                    continue;
                }
                alive++;
                if (sheep.State != SheepState.Enclosed)
                {
                    return false;
                }
            }
            return alive > 0;
        }

        // Круг загона в редакторе, когда объект выделен.
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(Center, radius);
        }
    }
}
