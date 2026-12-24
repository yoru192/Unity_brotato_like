using CodeBase.StaticData.Hero;

namespace CodeBase.Infrastructure.Services.HeroGrowth
{
    /// <summary>The stat the run's hero improves by levelling up (<see cref="StaticData.Hero.HeroGrowth"/>).</summary>
    public interface IHeroGrowthService : IService
    {
        /// <summary>Growth of the selected hero; null when there is none.</summary>
        StaticData.Hero.HeroGrowth Current { get; }

        int Level { get; }

        /// <summary>Percent the hero has in this stat now; 0 when the hero grows another one.</summary>
        float GetValue(HeroGrowthStat stat);
    }
}
