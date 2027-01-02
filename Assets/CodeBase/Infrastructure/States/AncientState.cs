using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CodeBase.Infrastructure.Factory;
using CodeBase.Infrastructure.Services.Map;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.StaticData;
using CodeBase.StaticData.Perk;
using CodeBase.StaticData.Relic;
using CodeBase.UI.Screens;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CodeBase.Infrastructure.States
{
    /// <summary>The Ancient at the start of the map: one of three strong relics, over the map.</summary>
    public class AncientState : IState
    {
        private const int OffersCount = 3;

        private readonly IGameStateMachine _stateMachine;
        private readonly IGameFactory _gameFactory;
        private readonly IRelicService _relics;
        private readonly IMapService _mapService;
        private readonly RelicOffer _offer;

        private GameObject _resultScreen;

        public AncientState(IGameStateMachine stateMachine, IGameFactory gameFactory, IRelicService relics,
            IMapService mapService)
        {
            _stateMachine = stateMachine;
            _gameFactory = gameFactory;
            _relics = relics;
            _mapService = mapService;
            _offer = new RelicOffer(gameFactory, relics);
        }

        public void Enter()
        {
            Time.timeScale = 0f;
            _offer.Show("The Ancient's Gift", _relics.GetOffers(OffersCount, RelicRarity.Ancient), canSkip: false, OnTaken);
        }

        public void Exit()
        {
            Time.timeScale = 1f;
            _offer.Close();
            if (_resultScreen != null)
                Object.Destroy(_resultScreen);
        }

        private void OnTaken(RelicStaticData relic, List<PerkOffer> perks)
        {
            if (perks.Count > 0)
                _ = ShowPerks(relic, perks);
            else
                CloseToMap();
        }

        private async Task ShowPerks(RelicStaticData relic, List<PerkOffer> perks)
        {
            try
            {
                _resultScreen = await _gameFactory.CreateEventScreen();
                string details = string.Join("\n", perks.ConvertAll(perk => $"{perk.Perk.upgradeName}: {perk.Description}"));
                _resultScreen.GetComponent<EventScreen>()
                    .ShowResult(relic.displayName, relic.Description, relic.icon, details, CloseToMap);
            }
            catch (Exception e)
            {
                // The perks are already given, so a broken screen must not stop the run.
                Debug.LogException(e);
                CloseToMap();
            }
        }

        private void CloseToMap()
        {
            _mapService.CompleteSelectedNode();
            _stateMachine.Enter<LevelMapState>();
        }
    }
}
