using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CodeBase.Data;
using CodeBase.Infrastructure.Factory;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.Infrastructure.Services.RunLogging;
using CodeBase.Infrastructure.Services.WeaponMutation;
using CodeBase.StaticData;
using CodeBase.StaticData.Perk;
using CodeBase.StaticData.Relic;
using CodeBase.StaticData.Weapon;
using CodeBase.UI.Elements;
using CodeBase.UI.Screens;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CodeBase.Infrastructure.States
{
    /// <summary>
    /// After a beaten elite, over the arena: a relic to choose, then the transformation when it was rolled (the payload,
    /// null = none), then back to the map.
    /// </summary>
    public class EliteRewardState : IPayloadedState<WeaponMutationStaticData>
    {
        private const int OffersCount = 3;

        private readonly IGameStateMachine _stateMachine;
        private readonly IGameFactory _gameFactory;
        private readonly IWeaponMutationService _weaponMutations;
        private readonly IRelicService _relics;
        private readonly RelicOffer _offer;

        private GameObject _screen;
        private WeaponMutationStaticData _mutation;
        private List<RelicStaticData> _offers;
        private int _picksLeft;

        public EliteRewardState(IGameStateMachine stateMachine, IGameFactory gameFactory,
            IWeaponMutationService weaponMutations, IRelicService relics)
        {
            _stateMachine = stateMachine;
            _gameFactory = gameFactory;
            _weaponMutations = weaponMutations;
            _relics = relics;
            _offer = new RelicOffer(gameFactory, relics);
        }

        public void Enter(WeaponMutationStaticData mutation)
        {
            Time.timeScale = 0f;
            SetHudVisible(false);

            _mutation = mutation;
            _offers = _relics.GetOffers(OffersCount);
            _picksLeft = RelicRules.EliteRelics(_relics);
            OfferRelics();
        }

        public void Exit()
        {
            Time.timeScale = 1f;
            SetHudVisible(true);
            _offer.Close();
            if (_screen != null)
                Object.Destroy(_screen);
        }

        private void OfferRelics()
        {
            string title = _picksLeft > 1 ? $"Choose {_picksLeft} Relics" : "Elite Reward";
            _offer.Show(title, _offers, canSkip: false, OnRelicTaken);
        }

        private void OnRelicTaken(RelicStaticData relic, List<PerkOffer> perks)
        {
            _offers.Remove(relic);
            _picksLeft--;
            if (relic != null && _picksLeft > 0 && _offers.Count > 0)
                OfferRelics();
            else if (_mutation != null)
                GiveMutation();
            else
                ReturnToMap();
        }

        private void GiveMutation()
        {
            int level = _weaponMutations.NextLevel(_mutation);
            _weaponMutations.Take(_mutation.id);
            // Nothing to choose here, but the log has to show what the elite gave.
            RunLog.Current?.ChoiceShown(ChoiceKind.Chest, () => RunOptions.Chest(_mutation.TitleFor(level)));
            RunLog.Current?.ChoiceTaken(ChoiceKind.Chest, 0);
            RunLog.Current?.ChoiceClosed(ChoiceKind.Chest);
            _ = ShowMutation(level);
        }

        private async Task ShowMutation(int level)
        {
            try
            {
                _screen = await _gameFactory.CreateRewardScreen();
                var rewards = new List<Reward> { Reward.Of(_mutation, level) };
                _screen.GetComponent<RewardScreen>().Construct("Elite Reward", rewards, _ => ReturnToMap());
            }
            catch (Exception e)
            {
                // The reward is already given, so a broken screen must not stop the run.
                Debug.LogException(e);
                ReturnToMap();
            }
        }

        private void ReturnToMap() => _stateMachine.Enter<LevelMapState>();

        private void SetHudVisible(bool visible)
        {
            if (_gameFactory.Hud != null)
                _gameFactory.Hud.SetVisible(visible);
        }
    }
}
