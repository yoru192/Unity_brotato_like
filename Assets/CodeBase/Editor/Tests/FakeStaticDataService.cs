using System.Collections.Generic;
using CodeBase.StaticData;
using CodeBase.StaticData.Ability;
using CodeBase.StaticData.Deal;
using CodeBase.StaticData.Enemy;
using CodeBase.StaticData.Event;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.Map;
using CodeBase.StaticData.MetaUpgrade;
using CodeBase.StaticData.Perk;
using CodeBase.StaticData.Relic;
using CodeBase.StaticData.Vfx;
using CodeBase.StaticData.Weapon;

namespace CodeBase.Editor.Tests
{
    /// <summary>
    /// Static data для тестів: віддає лише те, що тест поклав у публічні поля, і нічого не читає з Resources.
    /// </summary>
    public class FakeStaticDataService : IStaticDataService
    {
        public readonly Dictionary<WeaponTypeId, WeaponStaticData> Weapons = new Dictionary<WeaponTypeId, WeaponStaticData>();
        public readonly List<MetaUpgradeStaticData> MetaUpgrades = new List<MetaUpgradeStaticData>();
        public readonly List<WeaponMutationStaticData> WeaponMutations = new List<WeaponMutationStaticData>();
        public readonly List<DealStaticData> Deals = new List<DealStaticData>();
        public readonly List<EventStaticData> Events = new List<EventStaticData>();
        public readonly List<RelicStaticData> Relics = new List<RelicStaticData>();
        public readonly List<ShopItemStaticData> ShopItems = new List<ShopItemStaticData>();
        public readonly Dictionary<HeroTypeId, HeroStaticData> Heroes = new Dictionary<HeroTypeId, HeroStaticData>();
        public readonly Dictionary<EnemyTypeId, EnemyStaticData> Enemies = new Dictionary<EnemyTypeId, EnemyStaticData>();
        public readonly List<UpgradeStaticData> Upgrades = new List<UpgradeStaticData>();
        public PerkRarityStaticData PerkRarity;
        public MapStaticData MapSettings;

        public void Load()
        {
        }

        public WeaponStaticData ForWeapon(WeaponTypeId weaponId) =>
            Weapons.TryGetValue(weaponId, out WeaponStaticData data) ? data : null;

        public MapStaticData GetMapSettings() => MapSettings;

        public List<MetaUpgradeStaticData> GetAllMetaUpgrades() => MetaUpgrades;

        public MetaUpgradeStaticData ForMetaUpgrade(MetaUpgradeId id)
        {
            foreach (MetaUpgradeStaticData upgrade in MetaUpgrades)
            {
                if (upgrade.id == id)
                    return upgrade;
            }

            return null;
        }

        public List<WeaponMutationStaticData> GetAllWeaponMutations() => WeaponMutations;
        public List<DealStaticData> GetAllDeals() => Deals;
        public List<EventStaticData> GetAllEvents() => Events;
        public List<RelicStaticData> GetAllRelics() => Relics;

        public EnemyStaticData ForEnemy(EnemyTypeId enemyId) =>
            Enemies.TryGetValue(enemyId, out EnemyStaticData data) ? data : null;
        public BossStaticData ForBoss(EnemyTypeId enemyId) => null;
        public List<UpgradeStaticData> GetAllUpgrades() => Upgrades;
        public PerkRarityStaticData GetPerkRarity() => PerkRarity;
        public AbilityStaticData ForAbility(AbilityTypeId abilityId) => null;
        public WaveControllerStaticData GetWaveController() => null;
        public List<ShopItemStaticData> GetAllShopItems() => ShopItems;
        public HeroStaticData ForHero(HeroTypeId heroId) =>
            Heroes.TryGetValue(heroId, out HeroStaticData data) ? data : null;
        public MapLevelLibrary GetMapLevelLibrary() => null;
        public CodeBase.StaticData.Arena.ArenaBiomeLibrary GetArenaBiomes() => null;
        public AudioStaticData GetAudio() => null;
        public MusicStaticData GetMusic() => null;
        public VfxStaticData GetVfx() => null;
        public ChampionStaticData GetChampion() => null;
    }
}
