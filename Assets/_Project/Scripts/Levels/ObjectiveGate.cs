using UnityEngine;

namespace Shal
{
    // Преграда, которая исчезает, когда выполнена цель: ворота аула открываются,
    // когда все овцы помечены; сугроб пропускает в туман только после камня.
    // Так игрок проходит цели уровня по порядку.
    public class ObjectiveGate : MonoBehaviour
    {
        [SerializeField] private ObjectiveManager objectives;
        [SerializeField] private string objectiveId = "OBJ_";

        private void OnEnable() => GameEvents.OnObjectiveDone += HandleObjectiveDone;

        private void OnDisable() => GameEvents.OnObjectiveDone -= HandleObjectiveDone;

        private void Start()
        {
            // Цель могла выполниться раньше (например, после загрузки чекпоинта).
            if (objectives != null && objectives.IsDone(objectiveId))
            {
                Open();
            }
        }

        private void HandleObjectiveDone(string id)
        {
            if (id == objectiveId)
            {
                Open();
            }
        }

        // Просто выключаем объект: пропадают и картинка, и коллайдер.
        private void Open() => gameObject.SetActive(false);
    }
}
