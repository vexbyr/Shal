using UnityEngine;

namespace Shal
{
    // Чекпоинт CP_: невидимая зона. Касым вошёл — игра сохраняется,
    // и после поражения он появится здесь.
    // Нужен Collider2D с галочкой Is Trigger; у Касыма тег Player.
    // В начале уровня поставить галочку isLevelStart — с него уровень начинается по умолчанию.
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private string checkpointId = "CP_";  // например CP_L3_Start
        [SerializeField] private bool isLevelStart;

        public string Id => checkpointId;
        public bool IsLevelStart => isLevelStart;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.attachedRigidbody == null || !other.attachedRigidbody.CompareTag("Player"))
            {
                return;
            }

            GameManager manager = GameManager.Instance;
            if (manager == null || manager.Data.checkpointId == checkpointId)
            {
                return; // без GameManager (тестовая сцена) или уже сохранились здесь
            }

            manager.Data.checkpointId = checkpointId;
            SaveSystem.SaveGame(manager.Data);
        }
    }
}
