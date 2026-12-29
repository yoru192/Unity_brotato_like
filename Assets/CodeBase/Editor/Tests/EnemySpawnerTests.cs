using System;
using System.Collections.Generic;
using System.Reflection;
using CodeBase.Enemy;
using CodeBase.Logic;
using CodeBase.StaticData.Enemy;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CodeBase.Editor.Tests
{
    /// <summary>Which enemies the spawner counts as alive and as killed, also when they come back from the pool.</summary>
    public class EnemySpawnerTests
    {
        private readonly List<Object> _created = new List<Object>();
        private EnemySpawner _spawner;
        private int _kills;

        [SetUp]
        public void SetUp()
        {
            _spawner = CreateObject("Spawner").AddComponent<EnemySpawner>();
            _kills = 0;
            _spawner.EnemyKilled += () => _kills++;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object item in _created)
                Object.DestroyImmediate(item);
            _created.Clear();
        }

        [Test]
        public void DeadEnemy_IsOneKill()
        {
            GameObject enemy = Enemy();
            _spawner.Track(enemy, EnemyTypeId.Base);
            Die(enemy);

            Assert.AreEqual(1, _kills);
            Assert.AreEqual(0, _spawner.GetAliveEnemiesCount());
        }

        [Test]
        public void EnemyThatLeftWithoutDying_IsOneKillInItsNextLife()
        {
            GameObject bomb = Enemy();
            for (int life = 0; life < 3; life++)
            {
                _spawner.Track(bomb, EnemyTypeId.Kamikadze);
                // It blew itself up: back in the pool, nobody killed it.
                bomb.SetActive(false);
                _spawner.CleanupDeadEnemies();
                bomb.SetActive(true);
            }
            Assert.AreEqual(0, _kills);

            _spawner.Track(bomb, EnemyTypeId.Kamikadze);
            Die(bomb);

            Assert.AreEqual(1, _kills);
        }

        [Test]
        public void CountAlive_FollowsTheTypeOfTheCurrentLife()
        {
            GameObject bomb = Enemy();
            GameObject bat = Enemy();
            _spawner.Track(bomb, EnemyTypeId.Kamikadze);
            _spawner.Track(bat, EnemyTypeId.Ranger);
            Assert.AreEqual(1, _spawner.CountAlive(EnemyTypeId.Kamikadze));

            bomb.SetActive(false);
            _spawner.CleanupDeadEnemies();
            Assert.AreEqual(0, _spawner.CountAlive(EnemyTypeId.Kamikadze));
            Assert.AreEqual(1, _spawner.CountAlive(EnemyTypeId.Ranger));

            Die(bat);
            Assert.AreEqual(0, _spawner.CountAlive(EnemyTypeId.Ranger));
        }

        private GameObject Enemy()
        {
            GameObject enemy = CreateObject("Enemy");
            enemy.AddComponent<EnemyHealth>();
            enemy.AddComponent<EnemyDeath>();
            return enemy;
        }

        // The real death needs the services and an animator; the spawner only listens to this event.
        private static void Die(GameObject enemy)
        {
            FieldInfo dying = typeof(EnemyDeath).GetField("OnDying", BindingFlags.NonPublic | BindingFlags.Instance);
            ((Action)dying.GetValue(enemy.GetComponent<EnemyDeath>()))?.Invoke();
        }

        private GameObject CreateObject(string name)
        {
            var item = new GameObject(name);
            _created.Add(item);
            return item;
        }
    }
}
