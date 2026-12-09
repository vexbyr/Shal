using UnityEngine;

namespace Shal
{
    // Зона «довести отару сюда»: за воротами аула, у камня (уровень 1), овраг (уровень 3).
    // Все живые овцы внутри зоны одновременно → цель выполнена.
    [RequireComponent(typeof(Collider2D))]
    public class FlockZone : MonoBehaviour
    {
        [SerializeField] private ObjectiveManager objectives;
        [SerializeField] private string objectiveId = "OBJ_";

        private Collider2D zone;
        private bool done;

        private void Awake() => zone = GetComponent<Collider2D>();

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

        private bool AllSheepInside()
        {
            int alive = 0;
            foreach (SheepAgent sheep in SheepAgent.All)
            {
                if (sheep.State == SheepState.Dead)
                {
                    continue;
                }
                alive++;
                // OverlapPoint: лежит ли точка (позиция овцы) внутри коллайдера зоны.
                if (!zone.OverlapPoint(sheep.transform.position))
                {
                    return false;
                }
            }
            return alive > 0;
        }
    }
}
