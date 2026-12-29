using System;
using System.Collections.Generic;
using CodeBase.StaticData;

namespace CodeBase.Infrastructure.Services.Upgrade
{
    public interface IUpgradeService : IService
    {
        /// <summary>Different perks that can be taken now. Fewer than asked for, or none, when the rest is taken to the limit.</summary>
        List<UpgradeStaticData> GenerateUpgradeOptions(int count = 4);

        /// <summary>Different stats that were not taken to the limit yet. Can be empty too.</summary>
        List<UpgradeStaticData> GenerateStatOptions(int count = 3);

        /// <summary>What <see cref="ApplyUpgrade"/> would do with this stat now.</summary>
        StatPreview PreviewStat(UpgradeStaticData stat);

        void ApplyUpgrade(UpgradeStaticData upgrade);

        /// <summary>Damage of the hero's weapon now, with what the level gives. The first one when there are two.</summary>
        int WeaponDamage { get; }

        event Action OnUpgradeStamina;
        event Action OnUpgradeWeapon;
        event Action OnUpgradeHP;
        event Action OnUpgradeMoveSpeed;
    }
}
