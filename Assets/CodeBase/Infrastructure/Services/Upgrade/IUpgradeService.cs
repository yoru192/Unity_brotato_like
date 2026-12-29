using System;
using System.Collections.Generic;
using CodeBase.StaticData;

namespace CodeBase.Infrastructure.Services.Upgrade
{
    public interface IUpgradeService : IService
    {
        List<UpgradeStaticData> GenerateUpgradeOptions(int count = 4);
        void ApplyUpgrade(UpgradeStaticData upgrade);

        /// <summary>Damage of the hero's weapon now, with what the level gives. The first one when there are two.</summary>
        int WeaponDamage { get; }
        event Action OnUpgradeStamina;
        event Action OnUpgradeWeapon;
        event Action OnUpgradeHP;
        event Action OnUpgradeMoveSpeed;
    }
}