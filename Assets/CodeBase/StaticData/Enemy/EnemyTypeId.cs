namespace CodeBase.StaticData.Enemy
{
    public enum EnemyTypeId
    {
        Base = 0,
        Tank = 1,
        Kamikadze = 2,
        Ranger = 3,

        // Серіалізується як число (ассети, хвилі) — нові значення лише в кінець.
        BroodQueen = 4,
        Larva = 5,
        Charger = 6,
        Shielded = 7,
        Splitter = 8,
        Splitling = 9,
        Healer = 10,
        Caster = 11,
    }
}