using UnityEngine;

namespace Shal
{
    // Житель аула: на «Действие» говорит через окно диалога.
    // Если диалог не задан, показывает облачко с иконками над головой.
    public class NpcTalker : Interactable
    {
        [SerializeField] private DialogueData dialogue;
        [SerializeField] private BubbleType bubbleType = BubbleType.Say;
        // ID иконок облачка, например ICON_Moon.
        [SerializeField] private string[] icons;
        // ID звука пиканья, например SFX_Beep_Grandson (может быть пустым).
        [SerializeField] private string beepId;

        public override void Interact() => Talk(dialogue, icons);

        // Наследники говорят через этот метод: окно диалога, а без него — облачко.
        protected void Talk(DialogueData data, string[] bubbleIcons)
        {
            if (data != null)
            {
                GameEvents.ShowDialogue(data);
            }
            else
            {
                Say(bubbleIcons);
            }
        }

        private void Say(string[] bubbleIcons) =>
            GameEvents.ShowBubble(transform, bubbleType, bubbleIcons, beepId);

        // Диалог из общего поля (внук использует его для первого разговора).
        protected DialogueData Dialogue => dialogue;
    }
}
