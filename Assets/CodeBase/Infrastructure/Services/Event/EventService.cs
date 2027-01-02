using System.Collections.Generic;
using System.Globalization;
using CodeBase.Data;
using CodeBase.Infrastructure.Map;
using CodeBase.Infrastructure.Services.Balance;
using CodeBase.Infrastructure.Services.Deal;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.Infrastructure.Services.Upgrade;
using CodeBase.StaticData;
using CodeBase.StaticData.Deal;
using CodeBase.StaticData.Event;
using CodeBase.StaticData.Perk;
using CodeBase.StaticData.Relic;
using UnityEngine;

namespace CodeBase.Infrastructure.Services.Event
{
    public class EventService : IEventService
    {
        private const string GainColor = "#8FD694";
        private const string LossColor = "#F26B61";

        private readonly IStaticDataService _staticData;
        private readonly IPersistentProgressService _persistentProgress;
        private readonly IBalanceService _balance;
        private readonly IUpgradeService _upgrades;
        private readonly IDealService _deals;
        private readonly IRelicService _relics;

        public EventService(IStaticDataService staticData, IPersistentProgressService persistentProgress,
            IBalanceService balance, IUpgradeService upgrades, IDealService deals, IRelicService relics)
        {
            _relics = relics;
            _staticData = staticData;
            _persistentProgress = persistentProgress;
            _balance = balance;
            _upgrades = upgrades;
            _deals = deals;
        }

        private State Hero => _persistentProgress.Progress.playerState;

        // ---------- Which event ----------

        public EventVisit Open(MapNode node)
        {
            MapProgress progress = _persistentProgress.Progress.mapProgress;
            List<DealStaticData> deals = _deals.GetOffers();
            List<EventStaticData> fitting = _staticData.GetAllEvents().FindAll(item => !item.OffersDeal || deals.Count > 0);
            if (fitting.Count == 0) return null;

            List<EventStaticData> unseen = fitting.FindAll(item => !progress.seenEvents.Contains(item.id));
            if (unseen.Count == 0)
            {
                progress.seenEvents.Clear();
                unseen = fitting;
            }

            var random = new System.Random(unchecked(progress.seed * 27644437 ^ node.Id * 67867967));
            EventStaticData picked = unseen[random.Next(unseen.Count)];
            progress.seenEvents.Add(picked.id);
            return new EventVisit(picked, picked.OffersDeal ? deals[random.Next(deals.Count)] : null);
        }

        // ---------- What the options cost and give ----------

        public string Describe(EventVisit visit, EventOption option)
        {
            List<string> parts = DescribeAll(visit, option.effects);
            if (option.IsGamble)
                parts.Add($"{Mathf.RoundToInt(option.luckyChance * 100f)}%: " +
                          string.Join(", ", DescribeAll(visit, option.luckyEffects)));
            return string.Join("   ", parts);
        }

        public int GoldPrice(EventVisit visit, EventOption option)
        {
            int price = 0;
            foreach (EventEffect effect in option.effects)
            {
                if (effect.kind == EventEffectKind.Gold && effect.value < 0f)
                    price -= Mathf.RoundToInt(effect.value);
                else if (effect.kind == EventEffectKind.Deal)
                    price += visit.Deal.price;
            }

            return price;
        }

        public string WhyBlocked(EventVisit visit, EventOption option)
        {
            if (GoldPrice(visit, option) > _balance.CurrentBalance)
                return "Not enough gold";

            foreach (EventEffect effect in option.effects)
            {
                if (effect.kind == EventEffectKind.Relic && _relics.Has(effect.relic))
                    return "You already have the relic";
                if (effect.kind == EventEffectKind.RandomRelic && _relics.GetOffers(1).Count == 0)
                    return "No relics are left";
            }

            float lost = 0f;
            bool onlyHeals = !option.IsGamble;
            foreach (EventEffect effect in option.effects)
            {
                bool isPrice = effect.value < 0f;
                if (effect.kind == EventEffectKind.Health && isPrice)
                    lost -= HealthChange(effect);
                if (effect.kind != EventEffectKind.Health && !(effect.kind == EventEffectKind.Gold && isPrice))
                    onlyHeals = false;
            }

            // An event never kills the hero.
            if (lost > 0f)
                return lost >= Hero.currentHealth ? "Not enough health" : null;

            return onlyHeals && Hero.currentHealth >= Hero.maxHealth ? "Health is already full" : null;
        }

        private List<string> DescribeAll(EventVisit visit, List<EventEffect> effects)
        {
            var parts = new List<string>();
            foreach (EventEffect effect in effects)
                parts.Add(Describe(visit, effect));
            return parts;
        }

        private string Describe(EventVisit visit, EventEffect effect)
        {
            switch (effect.kind)
            {
                case EventEffectKind.Gold: return Signed(effect.value, "gold");
                case EventEffectKind.Health: return Signed(HealthChange(effect), "HP");
                case EventEffectKind.MaxHealth: return Signed(effect.value, "max HP");
                case EventEffectKind.RandomPerk: return Gain("Random perk");
                case EventEffectKind.Relic: return Describe(FindRelic(effect.relic));
                case EventEffectKind.RandomRelic: return Gain("Random relic");
                case EventEffectKind.Deal:
                    DealStaticData deal = visit.Deal;
                    string price = deal.price > 0 ? "   " + Signed(-deal.price, "gold") : "";
                    return $"{deal.displayName}: {Gain(deal.benefit)}   {Loss(deal.drawback)}{price}";
                default: return "";
            }
        }

        private static string Describe(RelicStaticData relic) => $"{Gain(relic.displayName)}: {relic.Description}";

        private RelicStaticData FindRelic(RelicId id) => _staticData.GetAllRelics().Find(relic => relic.id == id);

        private float HealthChange(EventEffect effect) => Mathf.Round(Hero.maxHealth * effect.value / 100f);

        // ---------- Taking an option ----------

        public EventOutcome Take(EventVisit visit, EventOption option)
        {
            if (WhyBlocked(visit, option) != null) return null;

            int goldPaid = GoldPrice(visit, option);
            var details = new List<string>();
            foreach (EventEffect effect in option.effects)
                details.Add(Apply(visit, effect));

            bool isLucky = option.IsGamble && Random.value < option.luckyChance;
            if (isLucky)
            {
                foreach (EventEffect effect in option.luckyEffects)
                    details.Add(Apply(visit, effect));
            }

            return new EventOutcome
            {
                Text = option.IsGamble && !isLucky ? option.unluckyResult : option.result,
                Details = string.Join("\n", details),
                GoldPaid = goldPaid,
            };
        }

        /// <returns>What happened, for the result screen.</returns>
        private string Apply(EventVisit visit, EventEffect effect)
        {
            string line = Describe(visit, effect);
            switch (effect.kind)
            {
                case EventEffectKind.Gold:
                    ChangeGold(Mathf.RoundToInt(effect.value));
                    break;
                case EventEffectKind.Health:
                    float before = Hero.currentHealth;
                    Hero.Heal(HealthChange(effect));
                    line = Signed(Hero.currentHealth - before, "HP");
                    break;
                case EventEffectKind.MaxHealth:
                    Hero.maxHealth = Mathf.Max(1f, Hero.maxHealth + effect.value);
                    Hero.Heal(Mathf.Max(0f, effect.value));
                    break;
                case EventEffectKind.RandomPerk:
                    List<PerkOffer> rolled = _upgrades.GenerateUpgradeOptions(1, PerkSource.LevelUp);
                    if (rolled.Count == 0) return "";
                    PerkOffer perk = rolled[0];
                    _upgrades.ApplyPerk(perk);
                    line = $"{Gain(perk.Perk.upgradeName)}: {perk.Description}";
                    break;
                case EventEffectKind.Deal:
                    ChangeGold(-visit.Deal.price);
                    _deals.Take(visit.Deal.id);
                    break;
                case EventEffectKind.Relic:
                    _relics.Take(effect.relic);
                    break;
                case EventEffectKind.RandomRelic:
                    List<RelicStaticData> offers = _relics.GetOffers(1);
                    if (offers.Count == 0) return "";
                    _relics.Take(offers[0].id);
                    line = Describe(offers[0]);
                    break;
            }

            return line;
        }

        private void ChangeGold(int amount)
        {
            if (amount >= 0)
                _balance.AddBalance(amount);
            else
                _balance.TryRemoveBalance(-amount);
        }

        private static string Signed(float value, string unit)
        {
            string number = Mathf.Abs(value).ToString("0.#", CultureInfo.InvariantCulture);
            return value < 0f ? Loss($"-{number} {unit}") : Gain($"+{number} {unit}");
        }

        private static string Gain(string text) => $"<color={GainColor}>{text}</color>";
        private static string Loss(string text) => $"<color={LossColor}>{text}</color>";
    }
}
