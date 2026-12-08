namespace Shal
{
    // Что сейчас делает овца (docs/GDD.md, «Состояния AN_Sheep»).
    public enum SheepState
    {
        Follow,   // идёт за Касымом
        Graze,    // щиплет траву, пока Касым стоит
        Wander,   // отстала и бредёт в случайную сторону
        Panic,    // убегает от волка
        Enclosed, // ходит внутри загона (мазар, огненный круг)
        Dead      // погибла
    }
}
