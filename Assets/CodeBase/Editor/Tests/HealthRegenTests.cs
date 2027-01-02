using CodeBase.Data;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Player;
using CodeBase.StaticData.Hero;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class HealthRegenTests
    {
        private GameObject _object;
        private HeroStaticData _hero;
        private PersistentProgressService _progress;
        private PlayerHealth _health;

        private State State => _progress.Progress.playerState;

        [SetUp]
        public void SetUp()
        {
            _progress = new PersistentProgressService { Progress = new PlayerProgress("Arena") };
            State.maxHealth = 100f;
            State.currentHealth = 100f;
            _hero = ScriptableObject.CreateInstance<HeroStaticData>();
            _hero.hpRegenPerMinute = 6f;
            _object = new GameObject("Hero");
            _health = _object.AddComponent<PlayerHealth>();
            _health.Construct(_hero, _progress);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_object);
            Object.DestroyImmediate(_hero);
        }

        [TestCase(0.02f)]
        [TestCase(0.1f)]
        public void Clock_GivesWholePoints(float step)
        {
            var clock = new RegenClock();
            Assert.AreEqual(0, Run(clock, step, 9.8f));
            Assert.AreEqual(1, Run(clock, step, 0.4f));
            Assert.AreEqual(5, Run(clock, step, 50f));
        }

        [Test]
        public void Heal_StopsAtTheMaximumAndNeverRevives()
        {
            int events = 0;
            _health.Healed += () => events++;

            State.currentHealth = 99.5f;
            Assert.AreEqual(0.5f, _health.Heal(1f), 0.001f);
            Assert.AreEqual(100f, State.currentHealth);
            Assert.AreEqual(0f, _health.Heal(1f));

            State.currentHealth = 0f;
            Assert.AreEqual(0f, _health.Heal(5f));
            Assert.AreEqual(0f, State.currentHealth);
            Assert.AreEqual(1, events);
        }

        [Test]
        public void HeroWithoutASeededRate_GetsTheOwnOne()
        {
            _object.AddComponent<HealthRegen>().Construct(_hero, _progress);
            Assert.AreEqual(6f, State.hpRegenPerMinute);
        }

        [Test]
        public void ImprovedRate_IsKeptInTheNextFight()
        {
            State.hpRegenPerMinute = 10f;
            _object.AddComponent<HealthRegen>().Construct(_hero, _progress);
            Assert.AreEqual(10f, State.hpRegenPerMinute);
        }

        private static int Run(RegenClock clock, float step, float seconds)
        {
            int restored = 0;
            for (int i = 0; i < Mathf.RoundToInt(seconds / step); i++)
                restored += clock.Advance(6f, step);
            return restored;
        }
    }
}
