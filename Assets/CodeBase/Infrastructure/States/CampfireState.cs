using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CodeBase.Data;
using CodeBase.Infrastructure.Factory;
using CodeBase.Infrastructure.Services.Audio;
using CodeBase.Infrastructure.Services.Map;
using CodeBase.Infrastructure.Services.MetaProgress;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.Relic;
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
    /// <summary>
    /// Campfire node, reached only from the level map. Opens as an overlay in the map scene with two
    /// choices: rest to heal 30% of max HP (more with the Campfire Warmth meta upgrade), or take a random
    /// perk (rolled and revealed on demand), more often a Rare or an Epic one than on a level-up.
    /// </summary>
    public class CampfireState : IState
    {
        private const float HealPercentOfMax = 0.30f;

        private readonly IGameStateMachine _stateMachine;
        private readonly IGameFactory _gameFactory;
        private readonly IMapService _mapService;
        private readonly IUpgradeService _upgradeService;
        private readonly IPersistentProgressService _persistentProgress;
        private readonly IAudioService _audioService;
        private readonly IMetaProgressService _metaProgress;
        private readonly IRelicService _relics;

        private GameObject _campfireUI;

        public CampfireState(IGameStateMachine stateMachine,
            IGameFactory gameFactory,
            IMapService mapService,
            IUpgradeService upgradeService,
            IPersistentProgressService persistentProgress,
            IAudioService audioService,
            IMetaProgressService metaProgress,
            IRelicService relics)
        {
            _relics = relics;
            _metaProgress = metaProgress;
            _stateMachine = stateMachine;
            _gameFactory = gameFactory;
            _mapService = mapService;
            _upgradeService = upgradeService;
            _persistentProgress = persistentProgress;
            _audioService = audioService;
        }

        public void Enter()
        {
            Time.timeScale = 0f;
            _audioService.PlayLoop(AudioClipId.Campfire);
            _ = ShowCampfire();
        }

        public void Exit()
        {
            Time.timeScale = 1f;
            _audioService.StopLoop(AudioClipId.Campfire);
            if (_campfireUI != null)
                Object.Destroy(_campfireUI);
        }

        private async Task ShowCampfire()
        {
            try
            {
                _campfireUI = await _gameFactory.CreateCampfireScreen();

                CampfireScreen screen = _campfireUI.GetComponentInChildren<CampfireScreen>();
                if (screen != null)
                {
                    screen.Construct(OnChooseRest, TakeRandomUpgrade, CloseToMap,
                        RelicRules.DescribeRest(_relics, HealPercent()));
                    RunLog.Current?.ChoiceShown(ChoiceKind.Campfire, RunOptions.Campfire);
                }
                else
                {
                    Debug.LogError("CampfireScreen component not found!");
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        // Rest: heal 30% of max HP (plus the meta upgrade bonus; relics can change it), then leave.
        private void OnChooseRest()
        {
            RunLog.Current?.ChoiceTaken(ChoiceKind.Campfire, RunOptions.CampfireRest);
            RelicRules.Rest(_relics, _persistentProgress.Progress.playerState, HealPercent());
            CloseToMap();
        }

        private float HealPercent() =>
            HealPercentOfMax + _metaProgress.GetUpgradeValue(MetaUpgradeId.CampfireWarmth) / 100f;


        private PerkOffer TakeRandomUpgrade()
        {
            RunLog.Current?.ChoiceTaken(ChoiceKind.Campfire, RunOptions.CampfireUpgrade);
            List<PerkOffer> options = _upgradeService.GenerateUpgradeOptions(1, PerkSource.Campfire);
            PerkOffer perk = options.Count > 0 ? options[0] : null;

            if (perk != null)
                _upgradeService.ApplyPerk(perk);

            RunLog.Current?.ChoiceRewarded(ChoiceKind.Campfire, perk);
            return perk;
        }

        private void CloseToMap()
        {
            // First: completing the node redraws the map, which opens the next choice. After a rest this runs twice.
            RunLog.Current?.ChoiceClosed(ChoiceKind.Campfire);
            _mapService.CompleteSelectedNode();
            _stateMachine.Enter<LevelMapState>();
        }
    }
}
