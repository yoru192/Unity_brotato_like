using System;
using CodeBase.StaticData;
using CodeBase.StaticData.Enemy;
using UnityEngine;

namespace CodeBase.Logic.Waves
{
    /// <summary>
    /// Who may join a wave of a scenario (<see cref="WaveControllerStaticData.stages"/>). Limits are counted in places
    /// (slots): an enemy that splits takes the places of its children in advance, so the cap holds after its death.
    /// </summary>
    public static class SpawnPlan
    {
        /// <summary>How many places the next enemies may take.</summary>
        /// <param name="clearBetweenWaves">Do not bring more enemies than the wave still needs killed.</param>
        public static int Room(int cap, int usedSlots, int killsLeft, bool clearBetweenWaves)
        {
            int room = cap - usedSlots;
            return clearBetweenWaves ? Mathf.Min(room, killsLeft - usedSlots) : room;
        }

        public static bool CanSpawn(int slots, int typeCap, int aliveOfType, int room) =>
            slots <= room && (typeCap == 0 || aliveOfType < typeCap);

        /// <summary>Places taken by the living enemies. A type that is not in the wave (Splitling) takes one.</summary>
        public static int UsedSlots(WaveControllerStaticData.WaveStage stage, int alive, Func<EnemyTypeId, int> aliveOfType)
        {
            int used = alive;
            foreach (WaveControllerStaticData.StageEnemy enemy in stage.enemies)
            {
                if (enemy.slots > 1)
                    used += (enemy.slots - 1) * aliveOfType(enemy.enemyTypeId);
            }
            return used;
        }

        /// <summary>One of the types that fit now, by weight; null when none does.</summary>
        /// <param name="roll">0..1.</param>
        public static WaveControllerStaticData.StageEnemy Pick(WaveControllerStaticData.WaveStage stage, int room,
            Func<EnemyTypeId, int> aliveOfType, float roll)
        {
            float total = 0f;
            foreach (WaveControllerStaticData.StageEnemy enemy in stage.enemies)
            {
                if (Fits(enemy, room, aliveOfType))
                    total += enemy.weight;
            }

            float left = roll * total;
            WaveControllerStaticData.StageEnemy pick = null;
            foreach (WaveControllerStaticData.StageEnemy enemy in stage.enemies)
            {
                if (!Fits(enemy, room, aliveOfType)) continue;

                pick = enemy;
                left -= enemy.weight;
                if (left <= 0f) break;
            }
            return pick;
        }

        private static bool Fits(WaveControllerStaticData.StageEnemy enemy, int room, Func<EnemyTypeId, int> aliveOfType) =>
            CanSpawn(Mathf.Max(1, enemy.slots), enemy.maxAlive, aliveOfType(enemy.enemyTypeId), room);
    }
}
