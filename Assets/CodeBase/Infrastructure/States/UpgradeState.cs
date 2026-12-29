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
        private List<UpgradeStaticData> _options;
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
                List<UpgradeStaticData> options = _upgradeService.GenerateUpgradeOptions(OptionsCount);
                await CreateUpgradeUI(options);
                Time.timeScale = 0f;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private async Task CreateUpgradeUI(List<UpgradeStaticData> options)
        {
            _upgradeUI = await _gameFactory.CreateUpgradeScreen();

            _upgradeScreen = _upgradeUI.GetComponentInChildren<UpgradeScreen>();
            if (_upgradeScreen != null)
            {
                _upgradeScreen.Construct(options, OnUpgradeSelected, OnRerollRequested);
                _upgradeScreen.ShowGrowth(_heroGrowth.Current, _heroGrowth.Level, _upgradeService.WeaponDamage);
                UpdateRerollUI();
                ReportOptions(options);
            }
            else
            {
                Debug.LogError("UpgradeScreen component not found!");
            }
        }

        private void OnRerollRequested()
        {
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
            List<UpgradeStaticData> options = _upgradeService.GenerateUpgradeOptions(OptionsCount);
            _upgradeScreen.ShowOptions(options);
            UpdateRerollUI();
            ReportOptions(options);
        }

        private void ReportOptions(List<UpgradeStaticData> options)
        {
            _options = options;
            RunLog.Current?.ChoiceShown(ChoiceKind.Card, () => RunOptions.Cards(options), _upgradeScreen.RevealSeconds);
        }

        private void UpdateRerollUI()
        {
            int cost = _freeRerolls > 0 ? 0 : _rerollCost;
            _upgradeScreen.SetRerollState(cost, _balanceService.CurrentBalance >= cost);
        }

        private void OnUpgradeSelected(UpgradeStaticData selectedUpgrade)
        {
            RunLog.Current?.ChoiceTaken(ChoiceKind.Card, _options.IndexOf(selectedUpgrade));
            RunLog.Current?.ChoiceClosed(ChoiceKind.Card);
            _upgradeService.ApplyUpgrade(selectedUpgrade);
            _stateMachine.Enter<GameLoopState>();
        }

    }
}