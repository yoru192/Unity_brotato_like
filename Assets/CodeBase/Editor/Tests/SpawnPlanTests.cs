using System.Collections.Generic;
using System.Linq;
using CodeBase.Logic;
using CodeBase.Logic.Waves;
using CodeBase.StaticData;
using CodeBase.StaticData.Enemy;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    /// <summary>Limits of a wave scenario, and that the fights without one are played as before.</summary>
    public class SpawnPlanTests
    {
        private const string WavesFolder = "StaticData/Waves/";

        [TestCase(16, 14, 40, true, 2)]
        [TestCase(16, 4, 5, true, 1)]
        [TestCase(16, 5, 5, true, 0)]
        [TestCase(16, 5, 5, false, 11)]
        public void Room_IsTheCapOrTheKillsLeft(int cap, int used, int killsLeft, bool clear, int expected) =>
            Assert.AreEqual(expected, SpawnPlan.Room(cap, used, killsLeft, clear));

        [Test]
        public void EnemyThatSplits_NeedsAllItsPlaces()
        {
            Assert.IsFalse(SpawnPlan.CanSpawn(3, 1, 0, 2));
            Assert.IsTrue(SpawnPlan.CanSpawn(3, 1, 0, 3));
        }

        [Test]
        public void TypeCap_HoldsTheFourthBat()
        {
            Assert.IsTrue(SpawnPlan.CanSpawn(1, 3, 2, 10));
            Assert.IsFalse(SpawnPlan.CanSpawn(1, 3, 3, 10));
            Assert.IsTrue(SpawnPlan.CanSpawn(1, 0, 30, 10), "0 = no own limit");
        }

        [Test]
        public void UsedSlots_CountsTheChildrenInAdvance()
        {
            WaveControllerStaticData.WaveStage stage = Stage();
            var alive = new Dictionary<EnemyTypeId, int> { [EnemyTypeId.Base] = 5, [EnemyTypeId.Splitter] = 1 };
            Assert.AreEqual(8, SpawnPlan.UsedSlots(stage, 6, type => Count(alive, type)));

            // It died: three Splitlings, which are not in the wave's list, take the same places.
            alive = new Dictionary<EnemyTypeId, int> { [EnemyTypeId.Base] = 5, [EnemyTypeId.Splitling] = 3 };
            Assert.AreEqual(8, SpawnPlan.UsedSlots(stage, 8, type => Count(alive, type)));
        }

        [Test]
        public void Pick_TakesOnlyTypesThatFit()
        {
            WaveControllerStaticData.WaveStage stage = Stage();
            var alive = new Dictionary<EnemyTypeId, int> { [EnemyTypeId.Ranger] = 3 };
            for (float roll = 0f; roll <= 1f; roll += 0.05f)
                Assert.AreEqual(EnemyTypeId.Base, SpawnPlan.Pick(stage, 2, type => Count(alive, type), roll).enemyTypeId);

            Assert.IsNull(SpawnPlan.Pick(stage, 0, type => Count(alive, type), 0.5f));
        }

        [TestCase(0.1f, EnemyTypeId.Base)]
        [TestCase(0.6f, EnemyTypeId.Ranger)]
        [TestCase(1f, EnemyTypeId.Splitter)]
        public void Pick_FollowsTheWeights(float roll, EnemyTypeId expected) =>
            Assert.AreEqual(expected, SpawnPlan.Pick(Stage(), 10, _ => 0, roll).enemyTypeId);

        [Test]
        public void ConfigWithoutStages_UsesTheCommonFields()
        {
            var waves = ScriptableObject.CreateInstance<WaveControllerStaticData>();
            waves.maxAlive = 25;

            Assert.AreEqual(3, waves.WaveCount);
            Assert.IsNull(waves.StageFor(1));
            Assert.AreEqual(1f, waves.heroDamageFactor);
            CollectionAssert.AreEqual(new[] { 15, 20, 25 }, Enumerable.Range(1, waves.WaveCount)
                .Select(wave => WaveController.AliveCap(wave, waves.WaveCount, waves.maxAlive, waves.firstWaveAliveShare)));
            Object.DestroyImmediate(waves);
        }

        [Test]
        public void StageFor_StaysInsideTheList()
        {
            var waves = ScriptableObject.CreateInstance<WaveControllerStaticData>();
            waves.stages.Add(Stage());
            waves.stages.Add(Stage());

            Assert.AreEqual(2, waves.WaveCount);
            Assert.AreSame(waves.stages[1], waves.StageFor(2));
            // The Wave Controller window can jump past the last wave.
            Assert.AreSame(waves.stages[1], waves.StageFor(9));
            Object.DestroyImmediate(waves);
        }

        // Saved before the field existed: a missing factor must not read as 0, the hero would be immortal.
        [TestCase("Wave_Combat_Hard")]
        [TestCase("Wave_Elite")]
        [TestCase("Wave_Boss")]
        [TestCase("Wave_Shop")]
        [TestCase("WaveController")]
        public void OtherFights_KeepFullDamageAndTheOldSpawn(string asset)
        {
            WaveControllerStaticData waves = Resources.Load<WaveControllerStaticData>(WavesFolder + asset);

            Assert.AreEqual(1f, waves.heroDamageFactor);
            Assert.IsEmpty(waves.stages);
        }

        [Test]
        public void EasyScenario_AddsOneThingAWave()
        {
            WaveControllerStaticData easy = Resources.Load<WaveControllerStaticData>(WavesFolder + "Wave_Combat_Easy");

            CollectionAssert.AreEqual(new[] { 10, 13, 16 }, easy.stages.Select(stage => stage.maxAlive));
            CollectionAssert.AreEqual(new[] { EnemyTypeId.Base }, easy.stages[0].enemies.Select(enemy => enemy.enemyTypeId));
            CollectionAssert.AreEqual(new[] { EnemyTypeId.Base, EnemyTypeId.Ranger },
                easy.stages[1].enemies.Select(enemy => enemy.enemyTypeId));
            Assert.AreEqual(3, easy.stages[2].enemies.Single(enemy => enemy.enemyTypeId == EnemyTypeId.Splitter).slots);
            Assert.AreEqual(0.55f, easy.heroDamageFactor, 0.001f);
        }

        private static WaveControllerStaticData.WaveStage Stage() => new WaveControllerStaticData.WaveStage
        {
            enemies =
            {
                new WaveControllerStaticData.StageEnemy { enemyTypeId = EnemyTypeId.Base },
                new WaveControllerStaticData.StageEnemy { enemyTypeId = EnemyTypeId.Ranger, weight = 0.5f, maxAlive = 3 },
                new WaveControllerStaticData.StageEnemy
                {
                    enemyTypeId = EnemyTypeId.Splitter, weight = 0.35f, maxAlive = 1, slots = 3,
                },
            },
        };

        private static int Count(Dictionary<EnemyTypeId, int> alive, EnemyTypeId type) =>
            alive.TryGetValue(type, out int count) ? count : 0;
    }
}
