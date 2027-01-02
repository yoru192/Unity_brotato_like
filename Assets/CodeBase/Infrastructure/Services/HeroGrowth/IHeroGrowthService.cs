using System.Collections.Generic;
using CodeBase.StaticData.Hero;

namespace CodeBase.Infrastructure.Services.HeroGrowth
{
    /// <summary>The stats the run's hero improves by levelling up (<see cref="StaticData.Hero.HeroGrowth"/>).</summary>
    public interface IHeroGrowthService : IService
    {
        /// <summary>Growing stats of the selected hero; empty when there are none.</summary>
        IReadOnlyList<StaticData.Hero.HeroGrowth> Current { get; }

        int Level { get; }

        /// <summary>What the level gives in this stat now; 0 when the hero does not grow it.</summary>
        float GetValue(HeroGrowthStat stat);
    }
}
