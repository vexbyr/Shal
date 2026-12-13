using System;

namespace Shal
{
    // A60: одна ячейка инвентаря в сохранении (GameData). Предмет храним по id —
    // ссылку на ItemData в JSON не записать.
    [Serializable]
    public class ItemRecord
    {
        public int slot;
        public string id;
        public int count;
    }
}
