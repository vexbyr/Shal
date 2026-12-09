using UnityEngine;

namespace Shal
{
    // Житель аула: на «Действие» показывает облачко с иконками над головой.
    public class NpcTalker : Interactable
    {
        [SerializeField] private BubbleType bubbleType = BubbleType.Say;
        // ID иконок облачка, например ICON_Moon.
        [SerializeField] private string[] icons;
        // ID звука пиканья, например SFX_Beep_Grandson (может быть пустым).
        [SerializeField] private string beepId;

        public override void Interact() => Say(icons);

        // Наследники показывают своё облачко через этот метод.
        protected void Say(string[] bubbleIcons) =>
            GameEvents.ShowBubble(transform, bubbleType, bubbleIcons, beepId);
    }
}
