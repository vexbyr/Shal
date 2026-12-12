namespace Shal
{
    // Тип предмета (docs/GDD.md, раздел «Предметы»).
    public enum ItemType
    {
        Quest,
        Tool,
        Resource,
        Weapon,
        Consumable // A39: еда (баурсак); только в конец — номера в ассетах не сдвигаются
    }
}
