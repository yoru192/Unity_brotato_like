using CodeBase.Logic;
using CodeBase.Logic.Waves;
using NUnit.Framework;

namespace CodeBase.Editor.Tests
{
    public class WaveObjectiveTests
    {
        [Test]
        public void KillTarget_GrowsPerWave()
        {
            Assert.AreEqual(20, KillCountObjective.TargetFor(1, 20, 10, 1f));
            Assert.AreEqual(40, KillCountObjective.TargetFor(3, 20, 10, 1f));
        }

        [Test]
        public void KillTarget_ScalesWithTheRowMultiplier() =>
            Assert.AreEqual(25, KillCountObjective.TargetFor(1, 20, 10, 1.25f));

        [Test]
        public void KillObjective_CompletesAtTarget()
        {
            var objective = new KillCountObjective(2);
            objective.OnEnemyKilled();
            Assert.IsFalse(objective.IsComplete);
            objective.OnEnemyKilled();
            Assert.IsTrue(objective.IsComplete);
            Assert.AreEqual("2/2", objective.ProgressText);
        }

        [Test]
        public void KillObjective_ProgressTextNeverOvershoots()
        {
            var objective = new KillCountObjective(1);
            objective.OnEnemyKilled();
            objective.OnEnemyKilled();
            Assert.AreEqual("1/1", objective.ProgressText);
        }

        [Test]
        public void AliveCap_GrowsFromTheFirstWaveShareToMax()
        {
            Assert.AreEqual(15, WaveController.AliveCap(1, 3, 25, 0.6f));
            Assert.AreEqual(20, WaveController.AliveCap(2, 3, 25, 0.6f));
            Assert.AreEqual(25, WaveController.AliveCap(3, 3, 25, 0.6f));
        }

        [Test]
        public void AliveCap_SingleWave_IsMax() =>
            Assert.AreEqual(25, WaveController.AliveCap(1, 1, 25, 0.6f));

        [Test]
        public void Recycle_JustOffScreen_IsKept() =>
            Assert.IsFalse(EnemySpawner.IsFarOutsideView(new UnityEngine.Vector2(25f, 0f), new UnityEngine.Vector2(20f, 11f), 14f));

        [Test]
        public void Recycle_FarBehind_IsMoved() =>
            Assert.IsTrue(EnemySpawner.IsFarOutsideView(new UnityEngine.Vector2(0f, -30f), new UnityEngine.Vector2(20f, 11f), 14f));
    }
}
