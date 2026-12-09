namespace Shal
{
    // Общие правила для строки цели и окна целей: какую цель считать текущей
    // и как написать её текст на выбранном языке.
    public static class ObjectivesText
    {
        public const string Hidden = "???";

        // Текущая цель — первая невыполненная по списку ObjectiveManager.
        // null — целей нет или все выполнены.
        public static Objective Current(ObjectiveManager manager)
        {
            if (manager == null)
            {
                return null;
            }

            foreach (Objective objective in manager.Objectives)
            {
                if (!objective.done)
                {
                    return objective;
                }
            }
            return null;
        }

        // «Собрать палки 3/6». Счётчик пишем, только если нужно больше одного и цель ещё не выполнена.
        public static string Line(Objective objective)
        {
            string text = LocKey.Get(objective.textKey, objective.textKey);
            if (objective.required > 1 && !objective.done)
            {
                text += $" {objective.progress}/{objective.required}";
            }
            return text;
        }

        // Выполненная цель в окне: серая и зачёркнутая (теги TextMeshPro).
        public static string Crossed(Objective objective) =>
            $"<color=#8A8A8F><s>{Line(objective)}</s></color>";
    }
}
