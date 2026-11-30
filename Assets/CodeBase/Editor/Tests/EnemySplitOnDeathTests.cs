using System.Collections.Generic;
using CodeBase.Enemy;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class EnemySplitOnDeathTests
    {
        private readonly List<Vector2> _points = new List<Vector2>();

        [Test]
        public void PickSplitPoints_ReturnsExactlyCount()
        {
            EnemySplitOnDeath.PickSplitPoints(Vector2.zero, 3, 1.5f, 0f, _ => false, _points);
            Assert.AreEqual(3, _points.Count);
        }

        [Test]
        public void PickSplitPoints_OpenGround_AllOnScatterCircleAndSpreadEvenly()
        {
            Vector2 center = new Vector2(10f, -4f);
            EnemySplitOnDeath.PickSplitPoints(center, 3, 1.5f, 30f, _ => false, _points);

            foreach (Vector2 point in _points)
                Assert.AreEqual(1.5f, Vector2.Distance(center, point), 0.001f);

            // Three points 120° apart: every pair is the same distance from each other.
            float side = Vector2.Distance(_points[0], _points[1]);
            Assert.AreEqual(side, Vector2.Distance(_points[1], _points[2]), 0.001f);
            Assert.AreEqual(side, Vector2.Distance(_points[2], _points[0]), 0.001f);
        }

        [Test]
        public void PickSplitPoints_NeverReturnsABlockedPoint()
        {
            // A wall everywhere to the right of x = 0.5.
            bool Blocked(Vector2 p) => p.x > 0.5f;

            EnemySplitOnDeath.PickSplitPoints(Vector2.zero, 3, 1.5f, 0f, Blocked, _points);

            Assert.AreEqual(3, _points.Count);
            foreach (Vector2 point in _points)
            {
                Assert.IsFalse(Blocked(point), $"{point} is inside the wall");
                Assert.LessOrEqual(point.magnitude, 1.5f + 0.001f);
            }
        }

        [Test]
        public void PickSplitPoints_PullsBlockedPointToHalfDistanceWhenFree()
        {
            // The full-distance point to the right (1.5, 0) is blocked, half distance (0.75, 0) is free.
            bool Blocked(Vector2 p) => p.x > 1f;

            EnemySplitOnDeath.PickSplitPoints(Vector2.zero, 1, 1.5f, 0f, Blocked, _points);

            Assert.AreEqual(0.75f, _points[0].x, 0.001f);
        }

        [Test]
        public void PickSplitPoints_ZeroCount_ReturnsNothing()
        {
            EnemySplitOnDeath.PickSplitPoints(Vector2.zero, 0, 1.5f, 0f, _ => false, _points);
            Assert.AreEqual(0, _points.Count);
        }
    }
}
