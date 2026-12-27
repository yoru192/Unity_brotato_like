using System;
using System.Threading.Tasks;
using CodeBase.Data;
using CodeBase.Infrastructure.Factory;
using CodeBase.Infrastructure.Services.MetaProgress;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.RunLogging;
using CodeBase.Infrastructure.Services.ShopService;
using CodeBase.StaticData;
using CodeBase.UI;
using UnityEngine;

namespace CodeBase.Infrastructure.States
{
    public class WinState : IState
    {
        private const string MenuScene = "Menu";

        private readonly IGameStateMachine _stateMachine;
        private readonly IGameFactory _gameFactory;
        private readonly IShopService _shopService;
        private readonly IMetaProgressService _metaProgress;
        private readonly IPersistentProgressService _persistentProgress;
        private readonly IStaticDataService _staticData;

        public WinState(IGameStateMachine stateMachine, IGameFactory gameFactory, IShopService shopService,
            IMetaProgressService metaProgress, IPersistentProgressService persistentProgress, IStaticDataService staticData)
        {
            _stateMachine = stateMachine;
            _gameFactory = gameFactory;
            _shopService = shopService;
            _metaProgress = metaProgress;
            _persistentProgress = persistentProgress;
            _staticData = staticData;
        }

        public void Enter()
        {
            Time.timeScale = 0f;
            SetHudVisible(false);
            RunLog.Current?.EndRun(RunOutcome.Won);
            RunSummary summary = _metaProgress.CompleteRun(won: true);
            RunReport report = RunReport.Create(_persistentProgress.Progress.runStats, _gameFactory.WaveController, _staticData);
            _ = ShowWinUI(summary, report);
        }

        public void Exit()
        {
            Time.timeScale = 1f;
            SetHudVisible(true);
            _shopService.StopShopTimer();
        }

        private async Task ShowWinUI(RunSummary summary, RunReport report)
        {
            try
            {
                GameObject winScreen = await _gameFactory.CreateWinScreen();
                winScreen.GetComponent<WinUI>().Construct(this, summary, report);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private void SetHudVisible(bool visible)
        {
            if (_gameFactory.Hud != null)
                _gameFactory.Hud.SetVisible(visible);
        }

        public void Restart()
        {
            _stateMachine.Enter<BootstrapState>();
        }

        public void ReturnToMenu()
        {
            _stateMachine.Enter<MenuState>();
        }
    }
}
