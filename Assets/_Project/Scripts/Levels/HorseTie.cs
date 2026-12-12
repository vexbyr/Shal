using UnityEngine;

namespace Shal
{
    // A50: дерево у входа в мазар (уровень 2). Касым подъезжает верхом,
    // жмёт «Действие» («Привязать») — слезает, Орлик остаётся стоять у дерева,
    // цель OBJ_L2_TieOrlik выполнена. Ночью волки заберут Орлика отсюда (CS_06, уровень 3).
    public class HorseTie : Interactable
    {
        [SerializeField] private HorseRide horse;
        [SerializeField] private ObjectiveManager objectives;
        [SerializeField] private string objectiveId = "OBJ_L2_TieOrlik";
        [SerializeField] private Vector2 horseOffset = new Vector2(1f, -0.3f); // где встанет Орлик от дерева

        // Кнопка есть, только пока Касым верхом.
        public override bool CanInteract() => horse != null && horse.Mounted;

        public override void Interact()
        {
            horse.Dismount(transform.position + (Vector3)horseOffset);
            if (objectives != null)
            {
                objectives.Complete(objectiveId);
            }
            AudioManager.Instance?.PlaySfx("SFX_Horse_Neigh");
        }
    }
}
