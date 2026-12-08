using System;

namespace Shal
{
    // Одна цель уровня, например «Собрать 6 палок».
    // Заполняется в инспекторе ObjectiveManager.
    [Serializable]
    public class Objective
    {
        public string id = "OBJ_";        // по нему другие скрипты продвигают цель
        public string textKey = "LOC_";   // текст цели в списке (переводит роль 4)
        public ObjectiveSource source = ObjectiveSource.Manual;
        public string itemId = "";        // только для ItemCount, например ITEM_Stick
        public int required = 1;          // сколько нужно (6 овец, 6 палок, 1 костёр)

        [NonSerialized] public int progress;
        [NonSerialized] public bool done;
    }
}
