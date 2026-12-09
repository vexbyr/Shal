using System;
using UnityEngine;

namespace Shal
{
    // MG_Forgive (уровень 2): у надгробия удерживать «Действие» 2 с — «Попросить прощения».
    // Окна нет: удержание и шкалу уже делает PlayerInteractor (роль 1).
    // В инспекторе: promptKey = LOC_Act_Forgive, holdSeconds = 2, objectiveId — цель уровня.
    public class ForgiveTombstone : Interactable
    {
        [SerializeField] private ObjectiveManager objectives;
        [SerializeField] private string objectiveId = "OBJ_";

        private bool forgiven;

        // Для тех, кому нужно знать о прощении (кроме анимации — она идёт через GameEvents).
        public static event Action Forgiven;

        public override bool CanInteract() => !forgiven;

        public override void Interact()
        {
            forgiven = true;
            GameEvents.KasymAction("Kneel"); // Касым встаёт на колени (ANM_Kasym_Kneel, роль 1)
            Forgiven?.Invoke();

            if (objectives != null)
            {
                objectives.Complete(objectiveId);
            }
        }
    }
}
