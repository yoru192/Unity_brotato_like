using System;
using System.Threading.Tasks;
using CodeBase.Data;
using CodeBase.Infrastructure.Factory;
using CodeBase.Infrastructure.Services.RunLogging;
using CodeBase.Infrastructure.Services.ShopService;
using CodeBase.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CodeBase.Infrastructure.States
{
    public class PauseState : IState
    {
        private const string MenuScene = "Menu";

        private readonly IGameStateMachine _stateMachine;
        private readonly IGameFactory _gameFactory;
        private readonly IShopService _shopService;
        private GameObject _pauseScreen;

        public PauseState(IGameStateMachine stateMachine, IGameFactory gameFactory, IShopService shopService)
        {
            _stateMachine = stateMachine;
            _gameFactory = gameFactory;
            _shopService = shopService;
        }

        public void Enter()
        {
            Time.timeScale = 0f;
            SetHudVisible(false);
            _ = ShowPauseMenu();
        }

        public void Exit()
        {
            Time.timeScale = 1f;
            SetHudVisible(true);
            if (_pauseScreen != null)
                UnityEngine.Object.Destroy(_pauseScreen);
        }

        private async Task ShowPauseMenu()
        {
            try
            {
                _pauseScreen = await _gameFactory.CreatePauseScreen();
                _pauseScreen.GetComponent<PauseUI>().Construct(this);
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

        public void Continue() => _stateMachine.Enter<GameLoopState>();

        public void Restart()
        {
            RunLog.Current?.EndRun(RunOutcome.Restarted);
            _stateMachine.Enter<BootstrapState>();
        }

        public void GiveUp()
        {
            RunLog.Current?.EndRun(RunOutcome.GaveUp);
            _shopService.StopShopTimer();
            _stateMachine.Enter<MenuState>();
        }
    }
}
