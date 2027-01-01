using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CodeBase.Data;
using CodeBase.Infrastructure.Factory;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.Infrastructure.Services.RunLogging;
using CodeBase.StaticData;
using CodeBase.StaticData.Relic;
using CodeBase.UI.Elements;
using CodeBase.UI.Screens;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CodeBase.Infrastructure.States
{
    /// <summary>Relics to take one of, for the states that give them (elite, treasure, Ancient).</summary>
    public class RelicOffer
    {
        private readonly IGameFactory _gameFactory;
        private readonly IRelicService _relics;

        private GameObject _screen;

        public RelicOffer(IGameFactory gameFactory, IRelicService relics)
        {
            _gameFactory = gameFactory;
            _relics = relics;
        }

        /// <param name="onDone">
        /// Gets the relic taken (null = skipped, or nothing was left to offer) and the perks that came with it.
        /// </param>
        public void Show(string title, List<RelicStaticData> offers, bool canSkip,
            Action<RelicStaticData, List<UpgradeStaticData>> onDone)
        {
            if (offers.Count == 0)
                onDone(null, new List<UpgradeStaticData>());
            else
                _ = ShowScreen(title, offers, canSkip, onDone);
        }

        public void Close()
        {
            if (_screen != null)
                Object.Destroy(_screen);
            _screen = null;
        }

        private async Task ShowScreen(string title, List<RelicStaticData> offers, bool canSkip,
            Action<RelicStaticData, List<UpgradeStaticData>> onDone)
        {
            try
            {
                _screen = await _gameFactory.CreateRewardScreen();
                Action onSkipped = canSkip ? () => Finish(offers, offers.Count, onDone) : null;
                _screen.GetComponent<RewardScreen>()
                    .Construct(title, offers.ConvertAll(Reward.Of), index => Finish(offers, index, onDone), onSkipped);
                RunLog.Current?.ChoiceShown(ChoiceKind.Relic, () => RunOptions.Relics(offers, canSkip));
            }
            catch (Exception e)
            {
                // Nothing was taken yet: a broken screen must not stop the run.
                Debug.LogException(e);
                Close();
                onDone(null, new List<UpgradeStaticData>());
            }
        }

        private void Finish(List<RelicStaticData> offers, int index,
            Action<RelicStaticData, List<UpgradeStaticData>> onDone)
        {
            RunLog.Current?.ChoiceTaken(ChoiceKind.Relic, index);
            RelicStaticData taken = index < offers.Count ? offers[index] : null;
            List<UpgradeStaticData> perks = taken != null ? _relics.Take(taken.id) : new List<UpgradeStaticData>();
            RunLog.Current?.ChoiceClosed(ChoiceKind.Relic);
            Close();
            onDone(taken, perks);
        }
    }
}
