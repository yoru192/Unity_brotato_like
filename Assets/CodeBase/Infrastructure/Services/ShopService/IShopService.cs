using System;
using System.Collections.Generic;
using CodeBase.StaticData;

namespace CodeBase.Infrastructure.Services.ShopService
{
    public interface IShopService : IService
    {
        /// <summary>The shelf: transformations (or the awakening), one deal, then the items from the assets.</summary>
        List<ShopItemStaticData> GenerateShopItemOptions();
        void ApplyShopItem(ShopItemStaticData shopItem);

        /// <summary>For items that only heal: how much health buying one restores right now. False for other items.</summary>
        bool TryGetHeal(ShopItemStaticData shopItem, out float restored);

        /// <summary>False when buying the item would change nothing (a heal at full health, a second transformation).</summary>
        bool IsUseful(ShopItemStaticData shopItem);
        event Action OnShopTimerTick;
        void StartShopTimer();
        void StopShopTimer();
    }
}