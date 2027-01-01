using System;
using System.Collections.Generic;
using CodeBase.StaticData;

namespace CodeBase.Infrastructure.Services.Upgrade
{
    public interface IUpgradeService : IService
    {
        List<UpgradeStaticData> GenerateUpgradeOptions(int count = 4);

        /// <summary>A random perk the hero can use now; null when all are taken. Not applied yet.</summary>
        UpgradeStaticData RollPerk();
        void ApplyUpgrade(UpgradeStaticData upgrade);
        event Action OnUpgradeStamina;
        event Action OnUpgradeWeapon;
        event Action OnUpgradeHP;
        event Action OnUpgradeMoveSpeed;
    }
}