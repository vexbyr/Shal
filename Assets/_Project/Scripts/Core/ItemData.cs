using UnityEngine;

namespace Shal
{
    // Описание одного предмета: только данные, ассеты лежат в Data/Items.
    [CreateAssetMenu(fileName = "ITEM_New", menuName = "Shal/Item")]
    public class ItemData : ScriptableObject
    {
        public string id;
        public ItemType type;
        public int maxStack = 1;
        public Sprite icon;
        public string nameKey; // LOC_ ключ названия
    }
}
