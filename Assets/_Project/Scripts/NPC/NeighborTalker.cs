using UnityEngine;

namespace Shal
{
    // Соседка и квест «найди ягнёнка» (A39): просит помочь (принять / отказать),
    // за ягнёнка благодарит и один раз даёт баурсак.
    public class NeighborTalker : NpcTalker
    {
        [SerializeField] private DialogueData askDialogue;    // просьба с двумя ответами
        [SerializeField] private DialogueData yesDialogue;
        [SerializeField] private DialogueData noDialogue;
        [SerializeField] private DialogueData waitDialogue;   // ответ уже дан, ягнёнка нет
        [SerializeField] private DialogueData thanksDialogue; // ягнёнка привели
        [SerializeField] private DialogueData doneDialogue;   // всё уже сделано
        // Облачка — на случай, если диалоги не заданы.
        [SerializeField] private string[] requestIcons = { "ICON_Sheep", "ICON_Question" };
        [SerializeField] private string[] thanksIcons = { "ICON_Heart" };

        private const string RewardId = "ITEM_Baursak";
        private const int AcceptChoice = 0;

        private bool answered; // Касым уже принял или отказал
        private bool rewarded; // баурсак уже в инвентаре

        public bool LambHome { get; private set; }
        public bool Answered => answered;
        public bool Rewarded => rewarded;

        protected override void OnEnable()
        {
            base.OnEnable();
            GameEvents.OnDialogueEnded += HandleDialogueEnded;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            GameEvents.OnDialogueEnded -= HandleDialogueEnded;
        }

        public override void Interact()
        {
            if (!LambHome)
            {
                Talk(answered ? waitDialogue : askDialogue, requestIcons);
            }
            else if (!rewarded)
            {
                Thank(); // в прошлый раз не было места в инвентаре
            }
            else
            {
                Talk(doneDialogue, thanksIcons);
            }
        }

        // Вызывает ягнёнок, когда пришёл к соседке.
        public void OnLambHome()
        {
            LambHome = true;
            Thank();
        }

        private void Thank()
        {
            Talk(thanksDialogue, thanksIcons);
            if (!rewarded)
            {
                rewarded = GameEvents.AddItem(RewardId, 1) > 0;
            }
        }

        // Отказ ничего не ломает: ягнёнка всё равно можно привести и получить награду.
        private void HandleDialogueEnded(string id, int choice)
        {
            if (askDialogue == null || id != askDialogue.Id || choice < 0)
            {
                return;
            }

            answered = true;
            Talk(choice == AcceptChoice ? yesDialogue : noDialogue, requestIcons);
        }
    }
}
