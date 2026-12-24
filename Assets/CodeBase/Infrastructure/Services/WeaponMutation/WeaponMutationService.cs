using System.Collections.Generic;
using CodeBase.Data;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.StaticData;
using CodeBase.StaticData.Map;
using CodeBase.StaticData.Weapon;
using UnityEngine;

namespace CodeBase.Infrastructure.Services.WeaponMutation
{
    public class WeaponMutationService : IWeaponMutationService
    {
        private readonly IStaticDataService _staticData;
        private readonly IPersistentProgressService _progressService;

        public WeaponMutationService(IStaticDataService staticData, IPersistentProgressService progressService)
        {
            _staticData = staticData;
            _progressService = progressService;
        }

        // Progress is created anew for every run, so it is read each time instead of being cached.
        private State RunState => _progressService.Progress?.playerState;

        public bool TryGet(WeaponTypeId weapon, out WeaponMutationStaticData mutation, out int level)
        {
            mutation = null;
            level = 0;

            State state = RunState;
            if (state == null) return false;

            foreach (WeaponMutationEntry entry in state.weaponMutations)
            {
                WeaponMutationStaticData data = Find(entry.id);
                if (data == null || data.weaponTypeId != weapon) continue;

                mutation = data;
                level = entry.level;
                return true;
            }

            return false;
        }

        public List<WeaponMutationStaticData> GetOffers()
        {
            var offers = new List<WeaponMutationStaticData>();
            State state = RunState;
            if (state == null) return offers;

            foreach (WeaponMutationStaticData mutation in _staticData.GetAllWeaponMutations())
            {
                if (!state.OwnedWeapons.Contains(mutation.weaponTypeId)) continue;
                if (TryGet(mutation.weaponTypeId, out WeaponMutationStaticData taken, out _) && taken.id != mutation.id)
                    continue;
                if (NextLevel(mutation) <= mutation.MaxLevel)
                    offers.Add(mutation);
            }

            return offers;
        }

        public WeaponMutationStaticData RollEliteReward()
        {
            MapStaticData settings = _staticData.GetMapSettings();
            if (settings == null || Random.value >= settings.eliteMutationChance) return null;

            List<WeaponMutationStaticData> offers = GetOffers();
            return offers.Count > 0 ? offers[Random.Range(0, offers.Count)] : null;
        }

        public int NextLevel(WeaponMutationStaticData mutation) =>
            TryGet(mutation.weaponTypeId, out WeaponMutationStaticData taken, out int level) && taken.id == mutation.id
                ? level + 1
                : 1;

        public void Take(WeaponMutationId id)
        {
            WeaponMutationStaticData mutation = Find(id);
            if (mutation == null || !GetOffers().Contains(mutation)) return;

            List<WeaponMutationEntry> entries = RunState.weaponMutations;
            var entry = new WeaponMutationEntry { id = id, level = NextLevel(mutation) };

            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].id != id) continue;
                entries[i] = entry;
                return;
            }

            entries.Add(entry);
        }

        private WeaponMutationStaticData Find(WeaponMutationId id)
        {
            foreach (WeaponMutationStaticData mutation in _staticData.GetAllWeaponMutations())
            {
                if (mutation.id == id)
                    return mutation;
            }

            return null;
        }
    }
}
