using System;
using System.Reflection;
using CodeBase.Enemy;
using CodeBase.Logic;
using CodeBase.StaticData.Enemy;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CodeBase.Editor.Tests
{
    public class EnemySpawnerTests
    {
        private GameObject _spawnerObject;
        private GameObject _enemy;
        private EnemySpawner _spawner;
        private int _kills;

        [SetUp]
        public void SetUp()
        {
            _spawnerObject = new GameObject("Spawner");
            _spawner = _spawnerObject.AddComponent<EnemySpawner>();
            _enemy = new GameObject("Enemy");
            _enemy.AddComponent<EnemyHealth>();
            _enemy.AddComponent<EnemyDeath>();

            _kills = 0;
            _spawner.EnemyKilled += () => _kills++;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_spawnerObject);
            Object.DestroyImmediate(_enemy);
        }

        [Test]
        public void DeathIsCountedOnce()
        {
            _spawner.Track(_enemy, EnemyTypeId.Kamikadze);
            Die();

            Assert.AreEqual(1, _kills);
            Assert.AreEqual(0, _spawner.GetAliveEnemiesCount());
        }

        [Test]
        public void EnemyThatLeftWithoutDyingIsCountedOnceAfterItComesBack()
        {
            // A Kamikadze that explodes goes back to the pool without OnDying.
            _spawner.Track(_enemy, EnemyTypeId.Kamikadze);
            _enemy.SetActive(false);
            _spawner.CleanupDeadEnemies();
            Assert.AreEqual(0, _kills);
            Assert.AreEqual(0, _spawner.GetAliveEnemiesCount());

            _enemy.SetActive(true);
            _spawner.Track(_enemy, EnemyTypeId.Kamikadze);
            Die();

            Assert.AreEqual(1, _kills);
        }

        [Test]
        public void EnemyReusedBeforeTheCleanUpIsCountedOnce()
        {
            _spawner.Track(_enemy, EnemyTypeId.Kamikadze);
            _enemy.SetActive(false);
            _enemy.SetActive(true);
            _spawner.Track(_enemy, EnemyTypeId.Kamikadze);
            Die();

            Assert.AreEqual(1, _kills);
        }

        [Test]
        public void DestroyedEnemyDoesNotBreakTheCleanUp()
        {
            _spawner.Track(_enemy, EnemyTypeId.Kamikadze);
            Object.DestroyImmediate(_enemy);

            Assert.DoesNotThrow(() => _spawner.CleanupDeadEnemies());
            Assert.AreEqual(0, _spawner.GetAliveEnemiesCount());
        }

        [Test]
        public void CountAlive_FollowsTheTypeOfTheCurrentLife()
        {
            _spawner.Track(_enemy, EnemyTypeId.Kamikadze);
            Assert.AreEqual(1, _spawner.CountAlive(EnemyTypeId.Kamikadze));

            _enemy.SetActive(false);
            _spawner.CleanupDeadEnemies();
            Assert.AreEqual(0, _spawner.CountAlive(EnemyTypeId.Kamikadze));

            _enemy.SetActive(true);
            _spawner.Track(_enemy, EnemyTypeId.Ranger);
            Assert.AreEqual(0, _spawner.CountAlive(EnemyTypeId.Kamikadze));
            Assert.AreEqual(1, _spawner.CountAlive(EnemyTypeId.Ranger));
        }

        // The real death needs the whole game around it; the spawner only listens to this event.
        private void Die()
        {
            FieldInfo field = typeof(EnemyDeath).GetField(nameof(EnemyDeath.OnDying),
                BindingFlags.Instance | BindingFlags.NonPublic);
            ((Action)field.GetValue(_enemy.GetComponent<EnemyDeath>()))?.Invoke();
        }
    }
}
