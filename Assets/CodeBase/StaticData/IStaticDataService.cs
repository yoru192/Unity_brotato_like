using System.Collections.Generic;
using CodeBase.Data;
using CodeBase.Infrastructure.Services;
using CodeBase.StaticData.Ability;
using CodeBase.StaticData.Enemy;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.Map;
using CodeBase.StaticData.Weapon;

namespace CodeBase.StaticData
{
    public interface IStaticDataService : IService
    {
        void Load();
        WeaponStaticData ForWeapon(WeaponTypeId weaponId);
        List<WeaponMutationStaticData> GetAllWeaponMutations();
        List<Deal.DealStaticData> GetAllDeals();
        EnemyStaticData ForEnemy(EnemyTypeId enemyId);

        /// <summary>Атаки боса (Resources/StaticData/Bosses). null, якщо цей ворог не бос.</summary>
        BossStaticData ForBoss(EnemyTypeId enemyId);
        List<UpgradeStaticData> GetAllUpgrades();
        AbilityStaticData ForAbility(AbilityTypeId abilityId);
        WaveControllerStaticData GetWaveController();
        List<ShopItemStaticData> GetAllShopItems();
        HeroStaticData ForHero(HeroTypeId heroId);
        MapStaticData GetMapSettings();
        MapLevelLibrary GetMapLevelLibrary();

        /// <summary>Arena biomes by map progress (Resources/StaticData/Arena). null if the asset is missing.</summary>
        Arena.ArenaBiomeLibrary GetArenaBiomes();
        AudioStaticData GetAudio();
        MusicStaticData GetMusic();
        Vfx.VfxStaticData GetVfx();

        /// <summary>Champion modifier (Resources/StaticData/Champion). null if the asset is missing.</summary>
        ChampionStaticData GetChampion();

        /// <summary>What a chest from a beaten elite can give (Resources/StaticData/Loot/EliteChest). null if missing.</summary>
        Loot.LootTableStaticData GetEliteChestLoot();

        /// <summary>Усі мета-апгрейди, відсортовані за гілкою та порядком у гілці.</summary>
        List<MetaUpgrade.MetaUpgradeStaticData> GetAllMetaUpgrades();
        MetaUpgrade.MetaUpgradeStaticData ForMetaUpgrade(MetaUpgrade.MetaUpgradeId id);
    }
}