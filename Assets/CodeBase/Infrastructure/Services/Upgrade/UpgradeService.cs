using System;
using System.Collections.Generic;
using System.Linq;
using CodeBase.Data;
using CodeBase.Infrastructure.Services.HeroGrowth;
using CodeBase.Infrastructure.Services.Perk;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.StaticData;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.Perk;
using CodeBase.StaticData.Weapon;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CodeBase.Infrastructure.Services.Upgrade
{
       public class UpgradeService : IUpgradeService
    {
        public event Action OnUpgradeStamina;
        public event Action OnUpgradeWeapon;
        public event Action OnUpgradeHP;
        public event Action OnUpgradeMoveSpeed;
        private IStaticDataService _staticData;
        private readonly IPersistentProgressService _progressService;
        private readonly IPerkService _perkService;
        private readonly IHeroGrowthService _heroGrowth;

        public UpgradeService(IStaticDataService staticDataService, IPersistentProgressService progressService,
            IPerkService perkService, IHeroGrowthService heroGrowth)
        {
            _heroGrowth = heroGrowth;
            _staticData =  staticDataService;
            _progressService = progressService;
            _perkService = perkService;
        }
        private PlayerProgress Progress => _progressService.Progress;
        private State PlayerState => Progress.playerState;

        public int WeaponDamage
        {
            get
            {
                WeaponState weapon = PlayerState.OwnedWeapons.Contains(WeaponTypeId.Melee)
                    ? (WeaponState)PlayerState.MeleeWeaponState
                    : PlayerState.ArrowWeaponState;
                return (int)weapon.weaponDamage + Mathf.RoundToInt(_heroGrowth.GetValue(HeroGrowthStat.Damage));
            }
        }

        // Perks only: stats have their own step, and healing is not an upgrade.
        public List<PerkOffer> GenerateUpgradeOptions(int count, PerkSource source)
        {
            PerkRarityStaticData rarity = _staticData.GetPerkRarity();
            return Pick(count, upgrade => upgrade.IsPerk && IsAvailable(upgrade)).ConvertAll(perk =>
                new PerkOffer(perk, rarity != null ? rarity.Pick(source, Random.value) : PerkRarity.Common));
        }

        public void ApplyPerk(PerkOffer offer) => _perkService.Add(offer.Perk.perkId, offer.Value);

        public int GetPicks(UpgradeStaticData perk) => _perkService.GetPicks(perk.perkId);

        public List<UpgradeStaticData> GenerateStatOptions(int count = 3) =>
            Pick(count, upgrade => upgrade.kind == UpgradeKind.Stat && IsStatAvailable(upgrade));

        /// <summary>Up to <paramref name="count"/> different upgrades by weight.</summary>
        private List<UpgradeStaticData> Pick(int count, Predicate<UpgradeStaticData> isOffered)
        {
            List<UpgradeStaticData> remaining =
                _staticData.GetAllUpgrades().FindAll(upgrade => upgrade != null && isOffered(upgrade));
            var selected = new List<UpgradeStaticData>();
            while (selected.Count < count && remaining.Count > 0)
            {
                UpgradeStaticData upgrade = GetWeightedRandom(remaining);
                selected.Add(upgrade);
                remaining.Remove(upgrade);
            }

            return selected;
        }

        private bool IsStatAvailable(UpgradeStaticData stat)
        {
            if (stat.maxPicks > 0 && GetStatPicks(stat.modifierType) >= stat.maxPicks)
                return false;

            return stat.modifierType != StatModifierType.Cooldown ||
                   CanGetFaster(WeaponTypeId.Melee, PlayerState.MeleeWeaponState) ||
                   CanGetFaster(WeaponTypeId.Arrow, PlayerState.ArrowWeaponState);
        }

        // Перк для лука не пропонуємо без лука.
        private bool IsAvailable(UpgradeStaticData upgrade)
        {
            if (upgrade.maxPicks > 0 && _perkService.GetPicks(upgrade.perkId) >= upgrade.maxPicks)
                return false;

            switch (upgrade.perkId)
            {
                case PerkId.MultiShot:
                case PerkId.PointBlank:
                    return PlayerState.OwnedWeapons.Contains(WeaponTypeId.Arrow);
                case PerkId.WideSwing:
                case PerkId.Vampirism:
                    return PlayerState.OwnedWeapons.Contains(WeaponTypeId.Melee);
                default:
                    return true;
            }
        }

        public void ApplyUpgrade(UpgradeStaticData upgrade)
        {
            if (upgrade.IsPerk)
            {
                ApplyPerk(new PerkOffer(upgrade, PerkRarity.Common));
                return;
            }

            switch (upgrade.modifierType)
            {
                case StatModifierType.MaxHealth:
                    PlayerState.maxHealth += upgrade.value;
                    PlayerState.currentHealth = Mathf.Min(
                        PlayerState.currentHealth + upgrade.value, 
                        PlayerState.maxHealth
                    );
                    OnUpgradeHP?.Invoke();
                    break;
                case StatModifierType.CurrentHealth:
                    PlayerState.currentHealth = Mathf.Min(
                        PlayerState.currentHealth + upgrade.value, 
                        PlayerState.maxHealth
                    );
                    OnUpgradeHP?.Invoke();
                    break;
                case StatModifierType.MaxHealthPercent:
                    float raised = RaisedMaxHealth(upgrade.value);
                    float bonus = raised - PlayerState.maxHealth;
                    PlayerState.maxHealth = raised;
                    // Not healing: the bar keeps its wounds and does not drop.
                    PlayerState.Heal(bonus);
                    OnUpgradeHP?.Invoke();
                    break;
                case StatModifierType.MoveSpeed:
                    PlayerState.moveSpeed += upgrade.value;
                    OnUpgradeMoveSpeed?.Invoke();
                    break;
                case StatModifierType.Damage:
                    if (PlayerState.OwnedWeapons.Contains(WeaponTypeId.Melee))
                        PlayerState.MeleeWeaponState.weaponDamage += upgrade.value;
                    if (PlayerState.OwnedWeapons.Contains(WeaponTypeId.Arrow))
                        PlayerState.ArrowWeaponState.weaponDamage += upgrade.value;
                    OnUpgradeWeapon?.Invoke();
                    break;
                case StatModifierType.Cooldown:
                    if (PlayerState.OwnedWeapons.Contains(WeaponTypeId.Melee))
                        PlayerState.MeleeWeaponState.weaponCooldown =
                            CooldownAfter(WeaponTypeId.Melee, PlayerState.MeleeWeaponState, upgrade.value);
                    if (PlayerState.OwnedWeapons.Contains(WeaponTypeId.Arrow))
                        PlayerState.ArrowWeaponState.weaponCooldown =
                            CooldownAfter(WeaponTypeId.Arrow, PlayerState.ArrowWeaponState, upgrade.value);
                    OnUpgradeWeapon?.Invoke();
                    break;
                case StatModifierType.MaxStamina:
                    PlayerState.maxStamina += upgrade.value;
                    PlayerState.currentStamina += upgrade.value;
                    OnUpgradeStamina?.Invoke();
                    break;
                case StatModifierType.RegenRateStamina:
                    PlayerState.regenRateStamina += upgrade.value;
                    OnUpgradeStamina?.Invoke();
                    break;
                case StatModifierType.HpRegen:
                    PlayerState.hpRegenPerMinute += RegenStep(upgrade.value);
                    break;
            }

            // The shop uses the same effects without a limit, those are not level-up picks.
            if (upgrade.maxPicks > 0)
                CountStatPick(upgrade.modifierType);

            if (!Progress.AppliedUpgrades.ContainsKey(upgrade.modifierType))
                Progress.AppliedUpgrades[upgrade.modifierType] = 0;
    
            Progress.AppliedUpgrades[upgrade.modifierType] += upgrade.value;
        }

        public StatPreview PreviewStat(UpgradeStaticData stat)
        {
            State state = PlayerState;
            float now = 0f;
            float after = stat.value;
            switch (stat.modifierType)
            {
                case StatModifierType.Damage:
                    now = WeaponDamage;
                    after = now + stat.value;
                    break;
                case StatModifierType.Cooldown:
                    bool showSword = CanGetFaster(WeaponTypeId.Melee, state.MeleeWeaponState);
                    WeaponTypeId id = showSword ? WeaponTypeId.Melee : WeaponTypeId.Arrow;
                    WeaponState weapon = showSword ? (WeaponState)state.MeleeWeaponState : state.ArrowWeaponState;
                    now = weapon.weaponCooldown;
                    after = CooldownAfter(id, weapon, stat.value);
                    break;
                case StatModifierType.MaxHealth:
                    now = state.maxHealth;
                    after = now + stat.value;
                    break;
                case StatModifierType.MaxHealthPercent:
                    now = state.maxHealth;
                    after = RaisedMaxHealth(stat.value);
                    break;
                case StatModifierType.HpRegen:
                    now = state.hpRegenPerMinute;
                    after = now + RegenStep(stat.value);
                    break;
                case StatModifierType.MoveSpeed:
                    now = state.moveSpeed;
                    after = now + stat.value;
                    break;
                case StatModifierType.MaxStamina:
                    now = state.maxStamina;
                    after = now + stat.value;
                    break;
                case StatModifierType.RegenRateStamina:
                    now = state.regenRateStamina;
                    after = now + stat.value;
                    break;
            }

            return new StatPreview(stat, now, after, GetStatPicks(stat.modifierType));
        }

        // Half a point goes up: Mathf.Round would turn 62.5 into 62. Multiplied first, so that 50 +15% is exactly 57.5.
        private float RaisedMaxHealth(float percent) =>
            Mathf.Floor(PlayerState.maxHealth * (100f + percent) / 100f + 0.5f);

        private float RegenStep(float percent)
        {
            HeroStaticData hero = _staticData.ForHero(Progress.worldData.selectedHero);
            return hero != null ? hero.maxHealth * percent / 100f : 0f;
        }

        private bool CanGetFaster(WeaponTypeId id, WeaponState weapon) =>
            PlayerState.OwnedWeapons.Contains(id) && weapon.weaponCooldown > MinCooldown(id) + 0.001f;

        // A weapon already faster than the limit (the meta tree allows it) is not slowed down.
        private float CooldownAfter(WeaponTypeId id, WeaponState weapon, float change) =>
            Mathf.Max(Mathf.Min(MinCooldown(id), weapon.weaponCooldown), weapon.weaponCooldown + change);

        private float MinCooldown(WeaponTypeId id)
        {
            WeaponStaticData data = _staticData.ForWeapon(id);
            return data != null ? data.minCooldown : 0.1f;
        }

        private int GetStatPicks(StatModifierType stat) =>
            PlayerState.statPicks.Find(entry => entry.stat == stat).picks;

        private void CountStatPick(StatModifierType stat)
        {
            List<StatPickEntry> picks = PlayerState.statPicks;
            int index = picks.FindIndex(entry => entry.stat == stat);
            var counted = new StatPickEntry { stat = stat, picks = GetStatPicks(stat) + 1 };
            if (index >= 0)
                picks[index] = counted;
            else
                picks.Add(counted);
        }

        private UpgradeStaticData GetWeightedRandom(List<UpgradeStaticData> upgrades)
        {
            int totalWeight = upgrades.Sum(u => u.weight);
            int randomValue = Random.Range(0, totalWeight);
            
            int currentWeight = 0;
            foreach (var upgrade in upgrades)
            {
                currentWeight += upgrade.weight;
                if (randomValue < currentWeight)
                    return upgrade;
            }
            
            return upgrades[0];
        }
    }

}
