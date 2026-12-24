using System;
using CodeBase.StaticData.Enemy;

namespace CodeBase.Data
{
    /// <summary>What happened in the fights of the current run, for the result screens.</summary>
    [Serializable]
    public class RunStats
    {
        public int kills;

        /// <summary>Time spent in fights, in game seconds: pauses, the map and the shop do not count.</summary>
        public float fightSeconds;

        /// <summary>The enemy that hit the hero last. Valid when <see cref="hasAttacker"/> is set.</summary>
        public EnemyTypeId lastAttacker;
        public bool hasAttacker;

        public void RecordAttacker(EnemyTypeId attacker)
        {
            lastAttacker = attacker;
            hasAttacker = true;
        }
    }
}
