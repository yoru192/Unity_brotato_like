using CodeBase.StaticData.Map;

namespace CodeBase.Infrastructure.Map
{
    /// <summary>
    /// How much harder a combat node is than row 0: multipliers grow linearly with the node's row
    /// (numbers in <see cref="MapStaticData"/>). Boss nodes and runs outside the map flow are not scaled.
    /// </summary>
    public readonly struct MapDifficulty
    {
        public static readonly MapDifficulty None = new MapDifficulty(1f, 1f, 1f);

        public readonly float EnemyHealth;
        public readonly float EnemyDamage;
        public readonly float WaveBudget;

        public MapDifficulty(float enemyHealth, float enemyDamage, float waveBudget)
        {
            EnemyHealth = enemyHealth;
            EnemyDamage = enemyDamage;
            WaveBudget = waveBudget;
        }

        public static MapDifficulty For(MapNode node, MapStaticData data)
        {
            if (node == null || data == null || node.IsBoss || node.Row <= 0)
                return None;

            return new MapDifficulty(
                1f + data.enemyHealthPerRow * node.Row,
                1f + data.enemyDamagePerRow * node.Row,
                1f + data.waveBudgetPerRow * node.Row);
        }
    }
}
