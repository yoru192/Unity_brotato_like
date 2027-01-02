using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CodeBase.Data;
using CodeBase.Infrastructure.Factory;
using CodeBase.Infrastructure.Services.Balance;
using CodeBase.Infrastructure.Services.HeroGrowth;
using CodeBase.Infrastructure.Services.MetaProgress;
using CodeBase.Infrastructure.Services.RunLogging;
using CodeBase.Infrastructure.Services.Upgrade;
using CodeBase.StaticData;
using CodeBase.StaticData.MetaUpgrade;
using CodeBase.StaticData.Perk;
using CodeBase.UI;
using CodeBase.UI.Screens;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CodeBase.Infrastructure.States
{
    public class UpgradeState : IState
    {
        private const int OptionsCount = 4;
        private const int BaseRerollCost = 5;
        private const int RerollCostStep = 5;

        private readonly IGameStateMachine _stateMachine;
        private readonly IGameFactory _gameFactory;
        private readonly IUpgradeService _upgradeService;
        private readonly IBalanceService _balanceService;
        private readonly IMetaProgressService _metaProgress;
        private readonly IHeroGrowthService _heroGrowth;

        private GameObject _upgradeUI;
        private UpgradeScreen _upgradeScreen;
        private List<PerkOffer> _options;
        private bool _perkTaken;
        private int _rerollCost;
        private int _freeRerolls;

        public UpgradeState(
            IGameStateMachine stateMachine,
            IGameFactory gameFactory,
            IUpgradeService upgradeService,
            IBalanceService balanceService,
            IMetaProgressService metaProgress,
            IHeroGrowthService heroGrowth)
        {
            _heroGrowth = heroGrowth;
            _metaProgress = metaProgress;
            _stateMachine = stateMachine;
            _gameFactory = gameFactory;
            _upgradeService = upgradeService;
            _balanceService = balanceService;
        }

        public void Enter()
        {
            _perkTaken = false;
            _rerollCost = BaseRerollCost;
            _freeRerolls = Mathf.RoundToInt(_metaProgress.GetUpgradeValue(MetaUpgradeId.FreeReroll));
            _ = ShowUpgradeOptions();
        }

        public void Exit()
        {
            Time.timeScale = 1f;

            _upgradeScreen = null;
            if (_upgradeUI != null)
                Object.Destroy(_upgradeUI);
        }

        private async Task ShowUpgradeOptions()
        {
            try
            {
                List<PerkOffer> options = _upgradeService.GenerateUpgradeOptions(OptionsCount, PerkSource.LevelUp);
                await CreateUpgradeUI(options);
                Time.timeScale = 0f;
                // Every perk is taken to the limit: only the stat is left.
                if (options.Count == 0)
                    TakePerk(-1);
            }
            catch (Exception e)
            {
                // A broken screen must not stop the run.
                Debug.LogException(e);
                ReturnToFight();
            }
        }

        private async Task CreateUpgradeUI(List<PerkOffer> options)
        {
            _upgradeUI = await _gameFactory.CreateUpgradeScreen();

            _upgradeScreen = _upgradeUI.GetComponentInChildren<UpgradeScreen>();
            if (_upgradeScreen != null)
            {
                _upgradeScreen.Construct(options, _upgradeService.GetPicks, OnPerkSelected, OnRerollRequested);
                _upgradeScreen.ShowGrowth(_heroGrowth.Current, _heroGrowth.Level, _upgradeService.WeaponDamage);
                UpdateRerollUI();
                ReportOptions(options);
            }
            else
            {
                throw new InvalidOperationException("UpgradeScreen component not found!");
            }
        }

        private void OnRerollRequested()
        {
            if (_perkTaken) return;

            // Free rerolls (Free Reroll meta upgrade) go first and do not escalate the price.
            // Paid reroll: charge first, then escalate the next price and re-roll the options.
            int paid = 0;
            if (_freeRerolls > 0)
            {
                _freeRerolls--;
            }
            else
            {
                if (!_balanceService.TryRemoveBalance(_rerollCost))
                    return;

                paid = _rerollCost;
                _rerollCost += RerollCostStep;
            }

            RunLog.Current?.ChoiceRerolled(ChoiceKind.Card, paid);
            List<PerkOffer> options = _upgradeService.GenerateUpgradeOptions(OptionsCount, PerkSource.LevelUp);
            _upgradeScreen.ShowOptions(options);
            UpdateRerollUI();
            ReportOptions(options);
        }

        private void ReportOptions(List<PerkOffer> options)
        {
            _options = options;
            RunLog.Current?.ChoiceShown(ChoiceKind.Card, () => RunOptions.Cards(options), _upgradeScreen.RevealSeconds);
        }

        private void UpdateRerollUI()
        {
            int cost = _freeRerolls > 0 ? 0 : _rerollCost;
            _upgradeScreen.SetRerollState(cost, _balanceService.CurrentBalance >= cost);
        }

        private void OnPerkSelected(PerkOffer perk)
        {
            // A card of the set before a reroll is on its way out and gives nothing.
            int index = _options.IndexOf(perk);
            if (index >= 0)
                TakePerk(index);
        }

        /// <param name="index">In the shown cards; -1 = there was nothing to take.</param>
        private void TakePerk(int index)
        {
            // The cards stay on the screen during the second step.
            if (_perkTaken) return;
            _perkTaken = true;

            RunLog.Current?.ChoiceTaken(ChoiceKind.Card, index);
            RunLog.Current?.ChoiceClosed(ChoiceKind.Card);
            try
            {
                if (index >= 0)
                    _upgradeService.ApplyPerk(_options[index]);
                ShowStatStep(index);
            }
            catch (Exception e)
            {
                // The cards do not react any more, so the only way out is back to the fight.
                Debug.LogException(e);
                ReturnToFight();
            }
        }

        private void ShowStatStep(int takenCard)
        {
            List<UpgradeStaticData> stats = _upgradeService.GenerateStatOptions();
            RunLog.Current?.ChoiceShown(ChoiceKind.Stat, () => RunOptions.Stats(stats));
            if (stats.Count == 0)
            {
                RunLog.Current?.ChoiceClosed(ChoiceKind.Stat);
                ReturnToFight();
                return;
            }

            _upgradeScreen.ShowStats(stats.ConvertAll(_upgradeService.PreviewStat), takenCard,
                index => OnStatSelected(stats, index));
        }

        private void OnStatSelected(List<UpgradeStaticData> stats, int index)
        {
            RunLog.Current?.ChoiceTaken(ChoiceKind.Stat, index);
            RunLog.Current?.ChoiceClosed(ChoiceKind.Stat);
            try
            {
                _upgradeService.ApplyUpgrade(stats[index]);
            }
            finally
            {
                ReturnToFight();
            }
        }

        private void ReturnToFight() => _stateMachine.Enter<GameLoopState>();
    }
}