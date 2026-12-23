using CodeBase.Player;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class BowPoseTests
    {
        [TestCase(0.3f, 0.1f)]
        [TestCase(-0.2f, 0.25f)]
        [TestCase(0.05f, -0.4f)]
        public void HandReachesATargetWithinReach(float x, float y)
        {
            var target = new Vector2(x, y);
            BowPose.SolveElbow(target, 0.26f, 0.23f, out float upper, out float lower);
            Assert.Less(Vector2.Distance(target, Along(upper, 0.26f) + Along(lower, 0.23f)), 0.005f);
        }

        [Test]
        public void ArmStretchesStraightTowardATargetOutOfReach()
        {
            BowPose.SolveElbow(new Vector2(0f, 5f), 0.26f, 0.23f, out float upper, out float lower);
            Vector2 hand = Along(upper, 0.26f) + Along(lower, 0.23f);
            Assert.AreEqual(0.49f, hand.y, 0.005f);
            Assert.AreEqual(0f, hand.x, 0.005f);
        }

        [Test]
        public void StringIsPulledWhileDrawingAndSettlesAfterTheShot()
        {
            Assert.AreEqual(1f, BowPose.PullAmount(1f, 10f), 0.001f);
            Assert.Greater(BowPose.PullAmount(0.6f, 10f), BowPose.PullAmount(0.3f, 10f));
            Assert.Less(BowPose.PullAmount(0f, 0f), 0f);
            Assert.AreEqual(0f, BowPose.PullAmount(0f, 0.3f));
        }

        private static Vector2 Along(float degrees, float length) =>
            new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad)) * length;
    }
}
