using UnityEngine;

namespace Shal
{
    // Невидимая зона: Касым зашёл в неё → играет катсцена (CS_03 после камня, CS_04 у входа в мазар).
    // Стоит на дочернем объекте префаба катсцены вместе с Collider2D (Is Trigger).
    [RequireComponent(typeof(Collider2D))]
    public class CutsceneTrigger : MonoBehaviour
    {
        [SerializeField] private CutsceneDirector cutscene;
        [SerializeField] private bool once = true; // второй раз через зону — без катсцены

        private bool played;

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (played && once)
            {
                return;
            }
            // Коллайдер Касыма может быть на дочернем объекте — тег смотрим у его Rigidbody2D (как WeatherZone).
            if (other.attachedRigidbody == null || !other.attachedRigidbody.CompareTag("Player") || cutscene == null)
            {
                return;
            }
            played = CutsceneDirector.Play(cutscene.Id);
        }
    }
}
