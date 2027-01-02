using System;
using System.Collections.Generic;
using CodeBase.Data;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.StaticData;
using CodeBase.StaticData.Hero;

namespace CodeBase.Infrastructure.Services.HeroGrowth
{
    /// <summary>Derived from the hero and the current level, so nothing extra is stored in the run state.</summary>
    public class HeroGrowthService : IHeroGrowthService
    {
        private readonly IPersistentProgressService _persistentProgress;
        private readonly IStaticDataService _staticData;

        public HeroGrowthService(IPersistentProgressService persistentProgress, IStaticDataService staticData)
        {
            _persistentProgress = persistentProgress;
            _staticData = staticData;
        }

        public IReadOnlyList<StaticData.Hero.HeroGrowth> Current
        {
            get
            {
                PlayerProgress progress = _persistentProgress.Progress;
                HeroStaticData hero = progress != null ? _staticData.ForHero(progress.worldData.selectedHero) : null;
                if (hero != null && hero.growths != null)
                    return hero.growths;
                return Array.Empty<StaticData.Hero.HeroGrowth>();
            }
        }

        public int Level => _persistentProgress.Progress != null
            ? _persistentProgress.Progress.playerState.currentLevel
            : 1;

        public float GetValue(HeroGrowthStat stat)
        {
            // Asked for on every hit, so a plain loop.
            IReadOnlyList<StaticData.Hero.HeroGrowth> growths = Current;
            for (int i = 0; i < growths.Count; i++)
            {
                if (growths[i].stat == stat)
                    return growths[i].ValueAt(Level);
            }

            return 0f;
        }
    }
}
