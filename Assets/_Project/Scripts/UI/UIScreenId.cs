namespace Shal
{
    // Какой большой экран сейчас открыт поверх игры.
    public enum UIScreenId
    {
        None,
        Pause,
        Win,
        Lose,
        Objectives, // окно со списком целей уровня (A14)
        Credits,    // титры после финала (B9)
        Dialogue    // окно диалога (A36)
    }
}
