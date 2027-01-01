using System;
using System.Threading.Tasks;
using CodeBase.Data;
using CodeBase.Infrastructure.Factory;
using CodeBase.Infrastructure.Services.Balance;
using CodeBase.Infrastructure.Services.Map;
using CodeBase.Infrastructure.Services.RunLogging;
using CodeBase.StaticData;
using CodeBase.StaticData.Map;
using CodeBase.UI.Screens;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CodeBase.Infrastructure.States
{
    /// <summary>A treasure on the map: gives its gold, shows it over the map and returns to it.</summary>
    public class TreasureState : IState
    {
        private readonly IGameStateMachine _stateMachine;
        private readonly IGameFactory _gameFactory;
        private readonly IStaticDataService _staticData;
        private readonly IBalanceService _balanceService;
        private readonly IMapService _mapService;

        private GameObject _screen;

        public TreasureState(IGameStateMachine stateMachine, IGameFactory gameFactory, IStaticDataService staticData,
            IBalanceService balanceService, IMapService mapService)
        {
            _stateMachine = stateMachine;
            _gameFactory = gameFactory;
            _staticData = staticData;
            _balanceService = balanceService;
            _mapService = mapService;
        }

        public void Enter()
        {
            Time.timeScale = 0f;

            MapStaticData settings = _staticData.GetMapSettings();
            int gold = settings != null ? settings.treasureGold : 0;
            // Nothing to choose here, but the log has to show what the treasure gave.
            RunLog.Current?.ChoiceShown(ChoiceKind.Chest, () => RunOptions.Chest($"Gold {gold}"));
            RunLog.Current?.ChoiceTaken(ChoiceKind.Chest, 0);
            RunLog.Current?.ChoiceClosed(ChoiceKind.Chest);
            _balanceService.AddBalance(gold);
            _ = ShowTreasure(gold);
        }

        public void Exit()
        {
            Time.timeScale = 1f;
            if (_screen != null)
                Object.Destroy(_screen);
        }

        private async Task ShowTreasure(int gold)
        {
            try
            {
                _screen = await _gameFactory.CreateEventScreen();
                _screen.GetComponent<EventScreen>().ShowTreasure($"+{gold} gold", CloseToMap);
            }
            catch (Exception e)
            {
                // The gold is already given, so a broken screen must not stop the run.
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
