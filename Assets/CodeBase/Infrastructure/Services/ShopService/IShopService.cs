using System;
using System.Collections.Generic;
using CodeBase.StaticData;

namespace CodeBase.Infrastructure.Services.ShopService
{
    public interface IShopService : IService
    {
        List<ShopItemStaticData> GenerateShopItemOptions(int count = 6);
        void ApplyShopItem(ShopItemStaticData shopItem);

        /// <summary>For items that only heal: how much health buying one restores right now. False for other items.</summary>
        bool TryGetHeal(ShopItemStaticData shopItem, out float restored);

        /// <summary>False when buying the item would change nothing (a heal at full health).</summary>
        bool IsUseful(ShopItemStaticData shopItem);
        event Action OnShopTimerTick;
        void StartShopTimer();
        void StopShopTimer();
    }
}