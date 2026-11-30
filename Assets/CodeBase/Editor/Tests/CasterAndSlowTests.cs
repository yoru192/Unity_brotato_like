using CodeBase.Enemy;
using CodeBase.Logic;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class CasterAndSlowTests
    {
        // ---------- SlowEffect ----------

        [Test]
        public void Slow_NotApplied_MultiplierIsOne()
        {
            var slow = new SlowEffect();
            Assert.IsFalse(slow.IsActive);
            Assert.AreEqual(1f, slow.Multiplier, 0.0001f);
        }

        [Test]
        public void Slow_Applied_ReducesMultiplier()
        {
            var slow = new SlowEffect();
            slow.Apply(0.45f, 2.5f);
            Assert.AreEqual(0.55f, slow.Multiplier, 0.0001f);
        }

        [Test]
        public void Slow_RunsOut_ReturnsToOneAndReportsTheEnd()
        {
            var slow = new SlowEffect();
            slow.Apply(0.45f, 1f);

            Assert.IsFalse(slow.Tick(0.6f));
            Assert.IsTrue(slow.Tick(0.6f));
            Assert.AreEqual(1f, slow.Multiplier, 0.0001f);
            Assert.IsFalse(slow.Tick(0.6f));
        }

        [Test]
        public void Slow_StrongerWins_WeakerDoesNotOverride()
        {
            var slow = new SlowEffect();
            slow.Apply(0.45f, 2f);
            slow.Apply(0.2f, 2f);
            Assert.AreEqual(0.55f, slow.Multiplier, 0.0001f);

            slow.Apply(0.6f, 1f);
            Assert.AreEqual(0.4f, slow.Multiplier, 0.0001f);
        }

        [Test]
        public void Slow_NewOneExtendsTime_DoesNotStack()
        {
            var slow = new SlowEffect();
            slow.Apply(0.45f, 1f);
            slow.Tick(0.8f);
            slow.Apply(0.45f, 1f);

            Assert.IsFalse(slow.Tick(0.5f), "the second slow restarted the timer");
            Assert.AreEqual(0.55f, slow.Multiplier, 0.0001f, "two slows do not stack");
        }

        // ---------- Caster ----------

        [Test]
        public void KeepDistance_TooClose_StepsAway()
        {
            Vector2 destination = EnemyCasterAttack.KeepDistanceDestination(new Vector2(3f, 0f), Vector2.zero, 9.5f);
            Assert.Greater(destination.x, 3f);
        }

        [Test]
        public void KeepDistance_TooFar_ComesToPreferredDistance()
        {
            Vector2 destination = EnemyCasterAttack.KeepDistanceDestination(new Vector2(20f, 0f), Vector2.zero, 9.5f);
            Assert.AreEqual(9.5f, destination.magnitude, 0.001f);
        }

        [Test]
        public void KeepDistance_InsideBand_Holds()
        {
            Vector2 position = new Vector2(0f, 10f);
            Assert.AreEqual(position, EnemyCasterAttack.KeepDistanceDestination(position, Vector2.zero, 9.5f));
        }

        [Test]
        public void Trap_HitsInsideAndMissesOutside()
        {
            Assert.IsTrue(EnemyCasterAttack.IsInsideTrap(new Vector2(2f, 0f), Vector2.zero, 2.5f));
            Assert.IsFalse(EnemyCasterAttack.IsInsideTrap(new Vector2(2.6f, 0f), Vector2.zero, 2.5f));
        }
    }
}
