using System;

namespace Shal
{
    // Одна овца в сохранении.
    [Serializable]
    public class SheepRecord
    {
        public int index;
        public string name;
        public bool isAlive = true;
    }
}
