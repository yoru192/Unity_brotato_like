using System;
using System.Threading.Tasks;
using CodeBase.Infrastructure.Factory;
using CodeBase.Infrastructure.Services.Loot;
using CodeBase.UI.Screens;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CodeBase.Infrastructure.States
{
    /// <summary>After a beaten elite: opens its chest (gives the rolled reward), shows it over the arena, then returns to the map.</summary>
    public class EliteRewardState : IPayloadedState<LootReward>
    {
        private readonly IGameStateMachine _stateMachine;
        private readonly IGameFactory _gameFactory;
        private readonly ILootService _loot;

        private GameObject _screen;

        public EliteRewardState(IGameStateMachine stateMachine, IGameFactory gameFactory, ILootService loot)
        {
            _stateMachine = stateMachine;
            _gameFactory = gameFactory;
            _loot = loot;
        }

        public void Enter(LootReward reward)
        {
            Time.timeScale = 0f;
            SetHudVisible(false);

            _loot.Grant(reward);
            _ = ShowReward(reward);
        }

        public void Exit()
        {
            Time.timeScale = 1f;
            SetHudVisible(true);
            if (_screen != null)
                Object.Destroy(_screen);
        }

        private async Task ShowReward(LootReward reward)
        {
            try
            {
                _screen = await _gameFactory.CreateMutationRewardScreen();
                _screen.GetComponent<MutationRewardScreen>()
                    .Construct(reward.Icon, reward.Title, reward.Description, ReturnToMap);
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
