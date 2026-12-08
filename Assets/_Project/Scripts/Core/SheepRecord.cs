using System;

namespace Shal
{
    // Одна овца в сохранении.
    [Serializable]
    public class SheepRecord
    {
        public int index;
        public string name;
        public int number; // номер на боку, 0 = не задан
        public bool isAlive = true;
    }
}
