using UnityEngine;

namespace Shal
{
    // Соседка: просит найти ягнёнка, а когда он дома — показывает сердечко.
    public class NeighborTalker : NpcTalker
    {
        [SerializeField] private string[] requestIcons = { "ICON_Sheep", "ICON_Question" };
        [SerializeField] private string[] thanksIcons = { "ICON_Heart" };

        public bool LambHome { get; private set; }

        public override void Interact() => Say(LambHome ? thanksIcons : requestIcons);

        // Вызывает ягнёнок, когда пришёл к соседке.
        public void OnLambHome()
        {
            LambHome = true;
            Say(thanksIcons);
        }
    }
}
