using System.Collections.Generic;
using CodeBase.Enemy;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class EnemyHealerTests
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
        public void HealAmount_IsShareOfMax() =>
            Assert.AreEqual(3f, EnemyHealer.HealAmount(10f, 0.3f), 0.001f);

        [Test]
        public void HealAmount_IsAtLeastOne() =>
            Assert.AreEqual(1f, EnemyHealer.HealAmount(2f, 0.3f), 0.001f);

        [Test]
        public void HealAmount_KeepsOneDecimal() =>
            Assert.AreEqual(2.4f, EnemyHealer.HealAmount(8f, 0.3f), 0.001f);

        [Test]
        public void IsHealTarget_WoundedAlly_IsHealed()
        {
            EnemyHealth healer = Enemy(5f, 5f);
            Assert.IsTrue(EnemyHealer.IsHealTarget(Enemy(3f, 10f), healer));
        }

        [Test]
        public void IsHealTarget_FullHealthAlly_IsSkipped()
        {
            EnemyHealth healer = Enemy(5f, 5f);
            Assert.IsFalse(EnemyHealer.IsHealTarget(Enemy(10f, 10f), healer));
        }

        [Test]
        public void IsHealTarget_DeadAlly_IsSkipped()
        {
            EnemyHealth healer = Enemy(5f, 5f);
            Assert.IsFalse(EnemyHealer.IsHealTarget(Enemy(0f, 10f), healer));
        }

        [Test]
        public void IsHealTarget_Itself_IsSkipped()
        {
            EnemyHealth healer = Enemy(2f, 5f);
            Assert.IsFalse(EnemyHealer.IsHealTarget(healer, healer));
        }

        [Test]
        public void IsHealTarget_Boss_IsSkipped()
        {
            EnemyHealth healer = Enemy(5f, 5f);
            EnemyHealth boss = Enemy(50f, 180f);
            boss.gameObject.AddComponent<BossBrain>();
            Assert.IsFalse(EnemyHealer.IsHealTarget(boss, healer));
        }

        [Test]
        public void PickEscape_StraightAwayIsFree_TakesIt() =>
            Assert.AreEqual(0, EnemyHealer.PickEscape(new[] { 5f, 5f, 5f, 5f, 5f }, 5f));

        [Test]
        public void PickEscape_WallBehind_TakesFirstSideWithRoom() =>
            Assert.AreEqual(2, EnemyHealer.PickEscape(new[] { 0.5f, 2f, 4f, 5f, 5f }, 5f));

        [Test]
        public void PickEscape_Cornered_TakesMostRoom() =>
            Assert.AreEqual(3, EnemyHealer.PickEscape(new[] { 0.2f, 1f, 0.5f, 2.5f, 1.5f }, 5f));

        private EnemyHealth Enemy(float current, float max)
        {
            var go = new GameObject("Enemy");
            _created.Add(go);
            EnemyHealth health = go.AddComponent<EnemyHealth>();
            health.Max = max;
            health.Current = current;
            return health;
        }
    }
}
