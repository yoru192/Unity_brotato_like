using CodeBase.Weapon;
using NUnit.Framework;

namespace CodeBase.Editor.Tests
{
    public class VengeanceTests
    {
        private VengeanceCharge _charge;

        [SetUp]
        public void SetUp() => _charge = new VengeanceCharge();

        [Test]
        public void WithoutAHit_NothingIsCharged() => Assert.IsFalse(_charge.TryConsume(0f));

        [Test]
        public void AHitChargesOneAttack()
        {
            _charge.OnHit(10f);

            Assert.IsTrue(_charge.IsCharged(11f));
            Assert.IsTrue(_charge.TryConsume(11f));
            Assert.IsFalse(_charge.IsCharged(11f));
            Assert.IsFalse(_charge.TryConsume(11.5f));
        }

        [Test]
        public void TheChargeGoesOutAfterTwoSeconds()
        {
            _charge.OnHit(10f);
            Assert.IsFalse(_charge.TryConsume(12f));
        }

        [Test]
        public void TheNextHitWithinEightSecondsGivesNothing()
        {
            _charge.OnHit(10f);
            _charge.TryConsume(10.5f);
            _charge.OnHit(17.9f);
            Assert.IsFalse(_charge.TryConsume(18f));

            _charge.OnHit(18f);
            Assert.IsTrue(_charge.TryConsume(18.5f));
        }
    }
}
