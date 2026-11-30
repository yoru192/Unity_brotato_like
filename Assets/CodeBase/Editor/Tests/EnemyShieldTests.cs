using CodeBase.Enemy;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class EnemyShieldTests
    {
        [Test]
        public void IsInArc_SourceStraightAhead_IsBlocked() =>
            Assert.IsTrue(EnemyShield.IsInArc(0f, Vector2.right, 120f));

        [Test]
        public void IsInArc_SourceBehind_IsNotBlocked() =>
            Assert.IsFalse(EnemyShield.IsInArc(0f, Vector2.left, 120f));

        [Test]
        public void IsInArc_RespectsHalfWidth()
        {
            Vector2 at55 = new Vector2(Mathf.Cos(55f * Mathf.Deg2Rad), Mathf.Sin(55f * Mathf.Deg2Rad));
            Vector2 at65 = new Vector2(Mathf.Cos(65f * Mathf.Deg2Rad), Mathf.Sin(65f * Mathf.Deg2Rad));

            Assert.IsTrue(EnemyShield.IsInArc(0f, at55, 120f));
            Assert.IsFalse(EnemyShield.IsInArc(0f, at65, 120f));
        }

        [Test]
        public void IsInArc_WrapsAroundMinus180()
        {
            // Facing 170°, source at -170° (= 190°): 20° apart.
            Vector2 source = new Vector2(Mathf.Cos(-170f * Mathf.Deg2Rad), Mathf.Sin(-170f * Mathf.Deg2Rad));
            Assert.IsTrue(EnemyShield.IsInArc(170f, source, 60f));
        }

        [Test]
        public void TurnTowards_IsLimitedByMaxStep()
        {
            float facing = EnemyShield.TurnTowards(0f, Vector2.up, 30f);
            Assert.AreEqual(30f, facing, 0.001f);
        }

        [Test]
        public void TurnTowards_TakesTheShortWay()
        {
            float facing = EnemyShield.TurnTowards(170f, new Vector2(-1f, -0.1f), 5f);
            Assert.Greater(Mathf.DeltaAngle(170f, facing), 0f);
        }

        [Test]
        public void TurnTowards_StopsAtTarget()
        {
            float facing = EnemyShield.TurnTowards(80f, Vector2.up, 30f);
            Assert.AreEqual(90f, facing, 0.001f);
        }

        [Test]
        public void RoundDamage_KeepsOneDecimal() =>
            Assert.AreEqual(0.6f, EnemyShield.RoundDamage(3f * (1f - 0.8f)), 0.0001f);
    }
}
