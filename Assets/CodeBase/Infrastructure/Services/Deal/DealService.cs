using System.Collections.Generic;
using CodeBase.Data;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.StaticData;
using CodeBase.StaticData.Deal;
using UnityEngine;

namespace CodeBase.Infrastructure.Services.Deal
{
    public class DealService : IDealService
    {
        private readonly IStaticDataService _staticData;
        private readonly IPersistentProgressService _progressService;

        public DealService(IStaticDataService staticData, IPersistentProgressService progressService)
        {
            _staticData = staticData;
            _progressService = progressService;
        }

        // Progress is created anew for every run, so it is read each time instead of being cached.
        private State RunState => _progressService.Progress?.playerState;

        public List<DealStaticData> GetOffers()
        {
            var offers = new List<DealStaticData>();
            State state = RunState;
            if (state == null) return offers;

            foreach (DealStaticData deal in _staticData.GetAllDeals())
            {
                if (!state.deals.Contains(deal.id))
                    offers.Add(deal);
            }

            return offers;
        }

        public void Take(DealId id)
        {
            DealStaticData deal = GetOffers().Find(offer => offer.id == id);
            if (deal == null) return;

            State state = RunState;
            state.deals.Add(id);
            if (deal.maxHealthFactor != 1f)
            {
                state.maxHealth = Mathf.Max(1f, Mathf.Round(state.maxHealth * deal.maxHealthFactor));
                state.currentHealth = Mathf.Min(state.currentHealth, state.maxHealth);
            }
        }

        public int TakenCount => RunState?.deals.Count ?? 0;

        public float DamageFactor
        {
            get
            {
                float factor = 1f;
                foreach (DealStaticData deal in _staticData.GetAllDeals())
                    if (IsTaken(deal)) factor *= deal.damageFactor;
                return factor;
            }
        }

        public float IncomingDamageFactor
        {
            get
            {
                float factor = 1f;
                foreach (DealStaticData deal in _staticData.GetAllDeals())
                    if (IsTaken(deal)) factor *= deal.incomingDamageFactor;
                return factor;
            }
        }

        public float GoldFactor
        {
            get
            {
                float factor = 1f;
                foreach (DealStaticData deal in _staticData.GetAllDeals())
                    if (IsTaken(deal)) factor *= deal.goldFactor;
                return factor;
            }
        }

        public float RollDamage(float damage)
        {
            float factor = DamageFactor;
            foreach (DealStaticData deal in _staticData.GetAllDeals())
            {
                if (IsTaken(deal) && deal.damageRoll != Vector2.one)
                    factor *= Random.Range(deal.damageRoll.x, deal.damageRoll.y);
            }

            // One decimal, like the other partial damage in the game.
            return factor == 1f ? damage : Mathf.Max(0.1f, Mathf.Round(damage * factor * 10f) / 10f);
        }

        private bool IsTaken(DealStaticData deal)
        {
            State state = RunState;
            return state != null && state.deals.Contains(deal.id);
        }
    }
}
