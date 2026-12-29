using CodeBase.Weapon;
using NUnit.Framework;

namespace CodeBase.Editor.Tests
{
    public class PointBlankTests
    {
        [TestCase(3f, 1.6f)]
        [TestCase(4f, 1f)]
        [TestCase(7f, 1f)]
        [TestCase(10f, 1f)]
        [TestCase(12f, 0.7f)]
        public void FactorDependsOnTheDistance(float distance, float factor) =>
            Assert.AreEqual(factor, PointBlank.Factor(distance, 60f), 0.001f);

        [TestCase(3f)]
        [TestCase(12f)]
        public void WithoutThePerkNothingChanges(float distance) =>
            Assert.AreEqual(1f, PointBlank.Factor(distance, 0f));
    }
}
