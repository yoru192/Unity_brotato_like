using System.Collections.Generic;
using CodeBase.StaticData.Weapon;

namespace CodeBase.Infrastructure.Services.WeaponMutation
{
    /// <summary>Weapon transformations of the current run: one per weapon, in two steps (the form, then its awakening).</summary>
    public interface IWeaponMutationService : IService
    {
        /// <summary>The transformation taken for this weapon and its level (1-based). False if there is none.</summary>
        bool TryGet(WeaponTypeId weapon, out WeaponMutationStaticData mutation, out int level);

        /// <summary>
        /// What can be taken now: any transformation of an owned weapon that has none yet, otherwise only the next
        /// level of the taken one.
        /// </summary>
        List<WeaponMutationStaticData> GetOffers();

        /// <summary>What a beaten elite gives: a random offer with the chance from the map settings, otherwise null.</summary>
        WeaponMutationStaticData RollEliteReward();

        /// <summary>The level the next <see cref="Take"/> gives (1-based).</summary>
        int NextLevel(WeaponMutationStaticData mutation);

        /// <summary>Takes the transformation or raises its level. Ignored if it is not on offer.</summary>
        void Take(WeaponMutationId id);
    }
}
