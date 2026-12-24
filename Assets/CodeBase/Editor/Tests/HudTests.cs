using CodeBase.Data;
using CodeBase.UI;
using CodeBase.UI.Elements;
using CodeBase.UI.Screens;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class HudTests
    {
        [TestCase(10f, 10f, false)]
        [TestCase(9f, 10f, true)]
        [TestCase(0f, 10f, false)]
        public void EnemyBarShowsOnlyWhenWounded(float current, float max, bool visible) =>
            Assert.AreEqual(visible, HpBar.IsVisible(current, max));

        [TestCase(29f, 100f, true)]
        [TestCase(31f, 100f, false)]
        [TestCase(0f, 100f, false)]
        [TestCase(0f, 0f, false)]
        public void HealthPulsesOnlyWhenLow(float current, float max, bool low) =>
            Assert.AreEqual(low, HudUI.IsHealthLow(current, max, 0.3f));

        [Test]
        public void OldSettingsKeepTheCooldownIndicators() =>
            Assert.IsTrue(JsonUtility.FromJson<SettingsData>("{\"damageNumbers\":false}").cooldownIndicators);

        [Test]
        public void SettingsScreenHasTheCooldownSwitch()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources_moved/UI/SettingsScreen.prefab");
            var screen = new SerializedObject(prefab.GetComponent<SettingsScreen>());
            Object damageNumbers = screen.FindProperty("damageNumbersSwitch").objectReferenceValue;
            Object cooldowns = screen.FindProperty("cooldownIndicatorsSwitch").objectReferenceValue;
            Assert.IsTrue(cooldowns);
            Assert.AreNotEqual(damageNumbers, cooldowns);
        }
    }
}
