namespace Shal
{
    // Откуда цель уровня узнаёт, что она продвинулась.
    public enum ObjectiveSource
    {
        Manual,      // продвигает кто-то сам: ObjectiveTrigger, мини-игра, LevelController
        SheepMarked, // +1 за каждую помеченную овцу (событие OnSheepMarked)
        FireLit,     // +1, когда разожгли огонь (событие OnFireLit)
        ItemCount    // прогресс = сколько предмета itemId сейчас в инвентаре
    }
}
