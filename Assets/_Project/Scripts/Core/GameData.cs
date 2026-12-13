using System;
using System.Collections.Generic;

namespace Shal
{
    // Данные прохождения. SaveSystem (роль 3) превращает этот класс в JSON.
    [Serializable]
    public class GameData
    {
        public int unlockedLevel = 1;
        public string checkpointId = "";
        public List<SheepRecord> sheep = new List<SheepRecord>();

        // A60: инвентарь, с которым Касым начинает следующий уровень. Записывает Inventory,
        // когда уровень пройден. hasInventory = false — новая игра: берём стартовые предметы.
        public bool hasInventory;
        public List<ItemRecord> inventory = new List<ItemRecord>();

        public void MarkSheep(int index, string name)
        {
            GetOrAddSheep(index).name = name;
        }

        public void SetSheepNumber(int index, int number)
        {
            GetOrAddSheep(index).number = number;
        }

        public void KillSheep(int index)
        {
            GetOrAddSheep(index).isAlive = false;
        }

        private SheepRecord GetOrAddSheep(int index)
        {
            SheepRecord record = sheep.Find(s => s.index == index);
            if (record == null)
            {
                record = new SheepRecord { index = index };
                sheep.Add(record);
            }
            return record;
        }
    }
}
