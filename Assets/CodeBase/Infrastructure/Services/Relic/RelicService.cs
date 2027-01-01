using System;
using System.Collections.Generic;
using CodeBase.Data;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.StaticData;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.Map;
using CodeBase.StaticData.Relic;
using Random = UnityEngine.Random;

namespace CodeBase.Infrastructure.Services.Relic
{
    public class RelicService : IRelicService
    {
        private readonly IStaticDataService _staticData;
        private readonly IPersistentProgressService _progressService;

        public event Action Changed;
        public event Action<RelicId> CounterChanged;

        public RelicService(IStaticDataService staticData, IPersistentProgressService progressService)
        {
            _staticData = staticData;
            _progressService = progressService;
        }

        // Progress is created anew for every run, so it is read each time instead of being cached.
        private List<RelicEntry> Relics => _progressService.Progress?.playerState?.relics;

        public bool Has(RelicId id) => IndexOf(id) >= 0;

        public float GetValue(RelicId id)
        {
            if (!Has(id)) return 0f;

            RelicStaticData relic = Find(id);
            return relic != null ? relic.value : 0f;
        }

        public int GetCounter(RelicId id)
        {
            int index = IndexOf(id);
            return index >= 0 ? Relics[index].counter : 0;
        }

        public void SetCounter(RelicId id, int counter)
        {
            int index = IndexOf(id);
            if (index < 0 || Relics[index].counter == counter) return;

            Relics[index] = new RelicEntry { id = id, counter = counter };
            CounterChanged?.Invoke(id);
        }

        public void Take(RelicId id)
        {
            RelicStaticData relic = Find(id);
            if (relic == null || !CanBeFound(relic)) return;

            Relics.Add(new RelicEntry { id = id });
            Changed?.Invoke();
        }

        public List<RelicStaticData> GetOffers(int count)
        {
            var offers = new List<RelicStaticData>();
            List<RelicStaticData> pool = Pool(relic => relic.rarity <= RelicRarity.Rare);
            while (offers.Count < count && pool.Count > 0)
            {
                RelicRarity rarity = ExistingRarity(pool, RollRarity());
                offers.Add(TakeRandom(pool, rarity));
            }

            return offers;
        }

        public List<RelicStaticData> GetOffers(int count, RelicRarity rarity)
        {
            var offers = new List<RelicStaticData>();
            List<RelicStaticData> pool = Pool(relic => relic.rarity == rarity);
            while (offers.Count < count && pool.Count > 0)
                offers.Add(TakeRandom(pool, rarity));
            return offers;
        }

        private RelicRarity RollRarity()
        {
            MapStaticData settings = _staticData.GetMapSettings();
            if (settings == null) return RelicRarity.Common;

            float roll = Random.value * (settings.commonRelicWeight + settings.uncommonRelicWeight + settings.rareRelicWeight);
            if (roll < settings.commonRelicWeight) return RelicRarity.Common;
            return roll < settings.commonRelicWeight + settings.uncommonRelicWeight ? RelicRarity.Uncommon : RelicRarity.Rare;
        }

        /// <summary>The rolled rarity, or the next one up that is left; the best one left when there is nothing above.</summary>
        private static RelicRarity ExistingRarity(List<RelicStaticData> pool, RelicRarity rolled)
        {
            for (RelicRarity rarity = rolled; rarity <= RelicRarity.Rare; rarity++)
            {
                if (pool.Exists(relic => relic.rarity == rarity))
                    return rarity;
            }

            RelicRarity best = RelicRarity.Common;
            foreach (RelicStaticData relic in pool)
            {
                if (relic.rarity > best)
                    best = relic.rarity;
            }

            return best;
        }

        private static RelicStaticData TakeRandom(List<RelicStaticData> pool, RelicRarity rarity)
        {
            List<RelicStaticData> fitting = pool.FindAll(relic => relic.rarity == rarity);
            RelicStaticData picked = fitting[Random.Range(0, fitting.Count)];
            pool.Remove(picked);
            return picked;
        }

        private List<RelicStaticData> Pool(Predicate<RelicStaticData> fits) =>
            _staticData.GetAllRelics().FindAll(relic => CanBeFound(relic) && fits(relic));

        private bool CanBeFound(RelicStaticData relic)
        {
            if (Relics == null || Has(relic.id)) return false;
            return relic.hero == HeroTypeId.Unknown || relic.hero == _progressService.Progress.worldData.selectedHero;
        }

        // Called in fights: no allocations.
        private RelicStaticData Find(RelicId id)
        {
            foreach (RelicStaticData relic in _staticData.GetAllRelics())
            {
                if (relic.id == id)
                    return relic;
            }

            return null;
        }

        private int IndexOf(RelicId id)
        {
            List<RelicEntry> relics = Relics;
            if (relics == null) return -1;

            for (int i = 0; i < relics.Count; i++)
            {
                if (relics[i].id == id)
                    return i;
            }

            return -1;
        }
    }
}
