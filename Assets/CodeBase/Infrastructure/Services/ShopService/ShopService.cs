using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CodeBase.Data;
using CodeBase.Infrastructure.Services.Buff;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.Upgrade;
using CodeBase.Infrastructure.Services.WeaponMutation;
using CodeBase.StaticData;
using CodeBase.StaticData.Map;
using CodeBase.StaticData.Weapon;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace CodeBase.Infrastructure.Services.ShopService
{
    public class ShopService : IShopService
    {
        private const float ShopIntervalMinutes = .634f;

        public event Action OnShopTimerTick;

        private readonly IStaticDataService _staticData;
        private readonly IUpgradeService _upgradeService;
        private readonly ICoroutineRunner _coroutineRunner;
        private readonly IBuffService _buffService;
        private readonly IPersistentProgressService _persistentProgress;

        private readonly IWeaponMutationService _weaponMutations;

        private Coroutine _shopTimerCoroutine;
        private ShopItemStaticData _mutationItem;

        public ShopService(IStaticDataService staticDataService,
            IUpgradeService upgradeService,
            ICoroutineRunner coroutineRunner,
            IBuffService buffService,
            IPersistentProgressService persistentProgress,
            IWeaponMutationService weaponMutations)
        {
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
        
        public List<ShopItemStaticData> GenerateShopItemOptions(int count = 3)
        {
            var ownedWeapons = _persistentProgress.Progress.playerState.OwnedWeapons;
            List<ShopItemStaticData> allShopItems = _staticData.GetAllShopItems()
                .Where(item => item.effect.category != ShopItemCategory.Weapon
                               || !ownedWeapons.Contains(item.effect.weaponTypeId))
                .ToList();

            ShopItemStaticData mutation = RollMutation();
            if (mutation != null)
                count--;

            // Distinct items only — the shop now lets the player buy every offered item, so a
            // duplicate would let the same effect be purchased (and applied) twice.
            List<ShopItemStaticData> selected = new List<ShopItemStaticData>();
            for (int i = 0; i < count && allShopItems.Count > 0; i++)
            {
                ShopItemStaticData item = GetWeightedRandom(allShopItems);
                selected.Add(item);
                allShopItems.Remove(item);
            }

            if (mutation != null)
                selected.Add(mutation);

            return selected;
        }

        private ShopItemStaticData RollMutation()
        {
            MapStaticData settings = _staticData.GetMapSettings();
            if (settings == null || Random.value >= settings.weaponMutationChance) return null;

            List<WeaponMutationStaticData> offers = _weaponMutations.GetOffers();
            return offers.Count > 0 ? CreateMutationItem(offers[Random.Range(0, offers.Count)]) : null;
        }

        /// <summary>The card depends on the level on offer, so it is built at runtime instead of being an asset.</summary>
        private ShopItemStaticData CreateMutationItem(WeaponMutationStaticData mutation)
        {
            if (_mutationItem != null)
                Object.Destroy(_mutationItem);

            int level = _weaponMutations.NextLevel(mutation);
            WeaponMutationLevel numbers = mutation.ForLevel(level);

            _mutationItem = ScriptableObject.CreateInstance<ShopItemStaticData>();
            _mutationItem.itemName = $"{mutation.displayName} Lv {level}";
            _mutationItem.itemDescription = numbers.description;
            _mutationItem.itemIcon = mutation.icon;
            _mutationItem.itemPrice = numbers.price;
            _mutationItem.effect = new ShopItemEffect
            {
                category = ShopItemCategory.Mutation,
                mutationId = mutation.id
            };
            return _mutationItem;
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

        public bool IsUseful(ShopItemStaticData shopItem) =>
            !TryGetHeal(shopItem, out float restored) || restored > 0f;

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

        private ShopItemStaticData GetWeightedRandom(List<ShopItemStaticData> allShopItems)
        {
            int totalWeight = allShopItems.Sum(i => i.weight);
            int randomValue = Random.Range(0, totalWeight);

            int currentWeight = 0;
            foreach (var shopItem in allShopItems)
            {
                currentWeight += shopItem.weight;
                if (randomValue < currentWeight)
                    return shopItem;
            }

            return allShopItems[0];
        }
    }
}