using UnityEngine;

namespace Shal
{
    // Ставится на овцу рядом с SheepAgent. В инспекторе: promptKey = LOC_Act_Mark (подсказка «Пометить»).
    // Касым с ведром краски жмёт «Действие» → открывается MG_MarkSheep для этой овцы.
    [RequireComponent(typeof(SheepAgent))]
    public class SheepMarkSpot : Interactable
    {
        private SheepAgent sheep;

        private void Awake() => sheep = GetComponent<SheepAgent>();

        public override bool CanInteract()
        {
            MarkSheepGame game = MarkSheepGame.Current;
            return game != null && game.HasPaint()
                && sheep.State != SheepState.Dead && !MarkSheepGame.IsMarked(sheep.Index);
        }

        public override void Interact() => MarkSheepGame.Current.OpenFor(sheep.Index);
    }
}
