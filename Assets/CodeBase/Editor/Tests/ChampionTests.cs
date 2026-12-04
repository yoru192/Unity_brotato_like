using System.Collections.Generic;
using CodeBase.Enemy;
using CodeBase.Logic;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class ChampionTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _created)
                Object.DestroyImmediate(go);
            _created.Clear();
        }

        [Test]
        public void GuaranteedChampions_TwoOverThreeWaves_ComeInWavesOneAndTwo()
        {
            Assert.AreEqual(1, WaveController.GuaranteedChampionsInWave(2, 3, 1));
            Assert.AreEqual(1, WaveController.GuaranteedChampionsInWave(2, 3, 2));
            Assert.AreEqual(0, WaveController.GuaranteedChampionsInWave(2, 3, 3));
        }

        [Test]
        public void GuaranteedChampions_NoneBeforeTheFirstWave() =>
            Assert.AreEqual(0, WaveController.GuaranteedChampionsInWave(2, 3, 0));

        [Test]
        public void GuaranteedChampions_MoreThanWaves_AllArePlaced()
        {
            int total = 0;
            for (int wave = 1; wave <= 2; wave++)
                total += WaveController.GuaranteedChampionsInWave(5, 2, wave);
            Assert.AreEqual(5, total);
        }

        [Test]
        public void ChampionThreshold_OneChampion_IsHalfwayThroughTheWave() =>
            Assert.AreEqual(15, WaveController.ChampionKillThreshold(0, 1, 30));

        [Test]
        public void ChampionThreshold_TwoChampions_AtThirds()
        {
            Assert.AreEqual(10, WaveController.ChampionKillThreshold(0, 2, 30));
            Assert.AreEqual(20, WaveController.ChampionKillThreshold(1, 2, 30));
        }

        [Test]
        public void BuffTarget_LivingAlly_IsBuffed() =>
            Assert.IsTrue(ChampionAura.IsBuffTarget(Enemy(5f), Enemy(20f)));

        [Test]
        public void BuffTarget_Itself_IsSkipped()
        {
            EnemyHealth champion = Enemy(20f);
            Assert.IsFalse(ChampionAura.IsBuffTarget(champion, champion));
        }

        [Test]
        public void BuffTarget_DeadAlly_IsSkipped() =>
            Assert.IsFalse(ChampionAura.IsBuffTarget(Enemy(0f), Enemy(20f)));

        [Test]
        public void BuffTarget_Boss_IsSkipped()
        {
            EnemyHealth boss = Enemy(100f);
            boss.gameObject.AddComponent<BossBrain>();
            Assert.IsFalse(ChampionAura.IsBuffTarget(boss, Enemy(20f)));
        }

        [Test]
        public void ArmorMultiplier_ReducesHitDamage()
        {
            EnemyHealth enemy = Enemy(10f);
            enemy.DamageTakenMultiplier = 0.6f;
            enemy.TakeDamage(5f, false);
            Assert.AreEqual(7f, enemy.Current, 0.001f);
        }

        [Test]
        public void ArmorMultiplier_DoesNotReduceStatusDamage()
        {
            EnemyHealth enemy = Enemy(10f);
            enemy.DamageTakenMultiplier = 0.6f;
            enemy.TakeStatusDamage(10f, DamageElement.Physical);
            Assert.AreEqual(0f, enemy.Current, 0.001f);
        }

        private EnemyHealth Enemy(float current)
        {
            var go = new GameObject("Enemy");
            _created.Add(go);
            EnemyHealth health = go.AddComponent<EnemyHealth>();
            health.Max = Mathf.Max(current, 1f);
            health.Current = current;
            return health;
        }
    }
}
