using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CodeBase.Data;
using CodeBase.Infrastructure.Factory;
using CodeBase.Infrastructure.Services.RunLogging;
using CodeBase.Infrastructure.Services.WeaponMutation;
using CodeBase.StaticData.Weapon;
using CodeBase.UI.Elements;
using CodeBase.UI.Screens;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CodeBase.Infrastructure.States
{
    /// <summary>After a beaten elite: gives the transformation, shows it over the arena, then returns to the map.</summary>
    public class EliteRewardState : IPayloadedState<WeaponMutationStaticData>
    {
        private readonly IGameStateMachine _stateMachine;
        private readonly IGameFactory _gameFactory;
        private readonly IWeaponMutationService _weaponMutations;

        private GameObject _screen;

        public EliteRewardState(IGameStateMachine stateMachine, IGameFactory gameFactory,
            IWeaponMutationService weaponMutations)
        {
            _stateMachine = stateMachine;
            _gameFactory = gameFactory;
            _weaponMutations = weaponMutations;
        }

        public void Enter(WeaponMutationStaticData mutation)
        {
            Time.timeScale = 0f;
            SetHudVisible(false);

            int level = _weaponMutations.NextLevel(mutation);
            _weaponMutations.Take(mutation.id);
            // Nothing to choose here, but the log has to show what the elite gave.
            RunLog.Current?.ChoiceShown(ChoiceKind.Chest, () => RunOptions.Chest(mutation.TitleFor(level)));
            RunLog.Current?.ChoiceTaken(ChoiceKind.Chest, 0);
            RunLog.Current?.ChoiceClosed(ChoiceKind.Chest);
            _ = ShowReward(mutation, level);
        }

        public void Exit()
        {
            Time.timeScale = 1f;
            SetHudVisible(true);
            if (_screen != null)
                Object.Destroy(_screen);
        }

        private async Task ShowReward(WeaponMutationStaticData mutation, int level)
        {
            try
            {
                _screen = await _gameFactory.CreateRewardScreen();
                var rewards = new List<Reward> { Reward.Of(mutation, level) };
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
