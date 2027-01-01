using System;
using System.Collections;
using System.Collections.Generic;
using CodeBase.Data;
using CodeBase.Infrastructure.Services.Buff;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.Infrastructure.Services.Upgrade;
using CodeBase.Infrastructure.Services.WeaponMutation;
using CodeBase.StaticData;
using CodeBase.StaticData.Relic;
using CodeBase.StaticData.Weapon;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace CodeBase.Infrastructure.Services.ShopService
{
    public class ShopService : IShopService
    {
        private const float ShopIntervalMinutes = .634f;
        private const int MutationSlots = 2;

        public event Action OnShopTimerTick;

        private readonly IStaticDataService _staticData;
        private readonly IUpgradeService _upgradeService;
        private readonly ICoroutineRunner _coroutineRunner;
        private readonly IBuffService _buffService;
        private readonly IPersistentProgressService _persistentProgress;

        private readonly IWeaponMutationService _weaponMutations;
        private readonly IRelicService _relics;
        private readonly List<ShopItemStaticData> _runtimeItems = new List<ShopItemStaticData>();

        private Coroutine _shopTimerCoroutine;

        public ShopService(IStaticDataService staticDataService,
            IUpgradeService upgradeService,
            ICoroutineRunner coroutineRunner,
            IBuffService buffService,
            IPersistentProgressService persistentProgress,
            IWeaponMutationService weaponMutations,
            IRelicService relics)
        {
            _relics = relics;
            _weaponMutations = weaponMutations;
            _staticData = staticDataService;
            _upgradeService = upgradeService;
            _coroutineRunner = coroutineRunner;
            _buffService = buffService;
            _persistentProgress = persistentProgress;
        }

        public void StartShopTimer()
        {
            StopShopTimer();
            _shopTimerCoroutine = _coroutineRunner.StartCoroutine(ShopTimerRoutine());
        }

        public void StopShopTimer()
        {
            if (_shopTimerCoroutine != null)
            {
                _coroutineRunner.StopCoroutine(_shopTimerCoroutine);
                _shopTimerCoroutine = null;
            }
        }

        private IEnumerator ShopTimerRoutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(ShopIntervalMinutes * 60f);
                OnShopTimerTick?.Invoke();
            }
        }
        
        public List<ShopItemStaticData> GenerateShopItemOptions()
        {
            DestroyRuntimeItems();

            List<ShopItemStaticData> selected = new List<ShopItemStaticData>();

            // Before a transformation is taken: several to choose from. Afterwards the only offer is its awakening.
            foreach (WeaponMutationStaticData mutation in PickRandom(_weaponMutations.GetOffers(), MutationSlots))
                selected.Add(CreateMutationItem(mutation));

            foreach (ShopItemStaticData item in _staticData.GetAllShopItems())
                selected.Add(WithShopPrice(item));

            foreach (RelicStaticData relic in _relics.GetShopOffers())
                selected.Add(CreateRuntimeItem(relic.displayName, relic.Description, relic.icon, relic.price,
                    new ShopItemEffect { category = ShopItemCategory.Relic, relicId = relic.id }));
            return selected;
        }

        private static List<T> PickRandom<T>(List<T> source, int count)
        {
            while (source.Count > count)
                source.RemoveAt(Random.Range(0, source.Count));
            return source;
        }

        /// <summary>A copy when the price changes: the asset itself must stay as it is.</summary>
        private ShopItemStaticData WithShopPrice(ShopItemStaticData asset)
        {
            int price = RelicRules.ShopPrice(asset.itemPrice, _relics);
            if (price == asset.itemPrice) return asset;

            ShopItemStaticData copy = Object.Instantiate(asset);
            copy.name = asset.name;
            copy.itemPrice = price;
            _runtimeItems.Add(copy);
            return copy;
        }

        /// <summary>The card depends on the step on offer, so it is built at runtime instead of being an asset.</summary>
        private ShopItemStaticData CreateMutationItem(WeaponMutationStaticData mutation)
        {
            int level = _weaponMutations.NextLevel(mutation);
            WeaponMutationLevel numbers = mutation.ForLevel(level);

            return CreateRuntimeItem(mutation.TitleFor(level), numbers.description, mutation.icon, numbers.price,
                new ShopItemEffect { category = ShopItemCategory.Mutation, mutationId = mutation.id });
        }

        private ShopItemStaticData CreateRuntimeItem(string title, string description, Sprite icon, int price,
            ShopItemEffect effect)
        {
            var item = ScriptableObject.CreateInstance<ShopItemStaticData>();
            item.itemName = title;
            item.itemDescription = description;
            item.itemIcon = icon;
            item.itemPrice = RelicRules.ShopPrice(price, _relics);
            item.effect = effect;
            _runtimeItems.Add(item);
            return item;
        }

        private void DestroyRuntimeItems()
        {
            foreach (ShopItemStaticData item in _runtimeItems)
                Object.Destroy(item);
            _runtimeItems.Clear();
        }

        public bool TryGetHeal(ShopItemStaticData shopItem, out float restored)
        {
            restored = 0f;
            if (shopItem.effect.category != ShopItemCategory.Upgrade ||
                shopItem.effect.upgradeType != StatModifierType.CurrentHealth)
                return false;

            State state = _persistentProgress.Progress.playerState;
            restored = Mathf.Clamp(state.maxHealth - state.currentHealth, 0f, shopItem.effect.value);
            return true;
        }

        public bool IsUseful(ShopItemStaticData shopItem)
        {
            // Taking one transformation closes the other one on the shelf.
            if (shopItem.effect.category == ShopItemCategory.Mutation)
                return _weaponMutations.GetOffers().Exists(offer => offer.id == shopItem.effect.mutationId);

            if (shopItem.effect.category == ShopItemCategory.Relic)
                return !_relics.Has(shopItem.effect.relicId);

            return !TryGetHeal(shopItem, out float restored) || restored > 0f;
        }

        public void ApplyShopItem(ShopItemStaticData shopItem)
        {
            switch (shopItem.effect.category)
            {
                case ShopItemCategory.Buff:
                    ApplyBuff(shopItem);
                    break;
                case ShopItemCategory.Upgrade:
                    _upgradeService.ApplyUpgrade(ConvertToUpgrade(shopItem));
                    break;
                case ShopItemCategory.Weapon:
                    _persistentProgress.Progress.playerState.OwnedWeapons.Add(shopItem.effect.weaponTypeId);
                    break;
                case ShopItemCategory.Mutation:
                    _weaponMutations.Take(shopItem.effect.mutationId);
                    break;
                case ShopItemCategory.Relic:
                    _relics.Take(shopItem.effect.relicId);
                    break;
            }
        }

        private void ApplyBuff(ShopItemStaticData shopItem)
        {
            _buffService.ApplyBuff(shopItem.effect.buffType, shopItem.effect.value, shopItem.duration);
        }
        
        private UpgradeStaticData ConvertToUpgrade(ShopItemStaticData shopItem)
        {
            var upgrade = ScriptableObject.CreateInstance<UpgradeStaticData>();
            upgrade.modifierType = shopItem.effect.upgradeType;
            upgrade.value = shopItem.effect.value;
            upgrade.weight = shopItem.weight;
            return upgrade;
        }
    }
}
