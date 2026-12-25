using CodeBase.StaticData.Loot;

namespace CodeBase.Infrastructure.Services.Loot
{
    /// <summary>Chests: rolls one reward from a loot table and gives it.</summary>
    public interface ILootService : IService
    {
        /// <summary>
        /// What a beaten elite gives: with the chance from the map settings, one reward from the elite chest table.
        /// Null if the chest does not drop or nothing in the table can be given now.
        /// </summary>
        LootReward RollEliteChest();

        /// <summary>One reward from the table, picked by weight among the entries that can be given now. Null if none.</summary>
        LootReward Roll(LootTableStaticData table);

        /// <summary>Gives the reward to the current run.</summary>
        void Grant(LootReward reward);
    }
}
