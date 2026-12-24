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

        public StaticData.Hero.HeroGrowth Current
        {
            get
            {
                PlayerProgress progress = _persistentProgress.Progress;
                if (progress == null) return null;

                HeroStaticData hero = _staticData.ForHero(progress.worldData.selectedHero);
                return hero != null && hero.growth != null && hero.growth.Exists ? hero.growth : null;
            }
        }

        public int Level => _persistentProgress.Progress != null
            ? _persistentProgress.Progress.playerState.currentLevel
            : 1;

        public float GetValue(HeroGrowthStat stat)
        {
            StaticData.Hero.HeroGrowth growth = Current;
            return growth != null && growth.stat == stat ? growth.ValueAt(Level) : 0f;
        }
    }
}
