using UnityEngine;

namespace Shal
{
    // Предмет на земле. В инспекторе: promptKey = LOC_Act_Take.
    public class Pickup : Interactable
    {
        [SerializeField] private ItemData item;
        [SerializeField] private int amount = 1;

        public override bool CanInteract() => item != null && amount > 0;

        public override void Interact()
        {
            // Что не поместилось, остаётся лежать; подсказку «Нет места» покажет UI.
            amount -= GameEvents.AddItem(item.id, amount);

            if (amount <= 0)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
