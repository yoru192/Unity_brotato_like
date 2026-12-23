using CodeBase.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CodeBase.Editor.Tests
{
    public class SceneAndPauseTests
    {
        // Unity's default blue showed for a moment whenever a scene had nothing to draw yet.
        [TestCase("Initial")]
        [TestCase("Menu")]
        [TestCase("LoadoutSelect")]
        [TestCase("LevelMap")]
        [TestCase("Arena")]
        public void CameraClearsToADarkColour(string scene)
        {
            Scene preview = EditorSceneManager.OpenPreviewScene($"Assets/Scenes/{scene}.unity");
            try
            {
                foreach (GameObject root in preview.GetRootGameObjects())
                foreach (Camera camera in root.GetComponentsInChildren<Camera>(true))
                {
                    Assert.AreEqual(CameraClearFlags.SolidColor, camera.clearFlags);
                    Assert.Less(camera.backgroundColor.maxColorComponent, 0.25f);
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        [Test]
        public void PauseScreenShowsTheHeroStats()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources_moved/UI/PauseScreen.prefab");
            var panel = prefab.GetComponentInChildren<PauseStatsPanel>(true);
            Assert.IsTrue(panel);

            SerializedProperty field = new SerializedObject(panel).GetIterator();
            while (field.NextVisible(true))
                if (field.propertyType == SerializedPropertyType.ObjectReference)
                    Assert.IsTrue(field.objectReferenceValue, field.name);
        }

        [TestCase(0f, 1.5f, "1.5")]
        [TestCase(3f, 1.5f, "3")]
        [TestCase(0.756f, 1f, "0.76")]
        public void StatFallsBackToItsBaseValue(float value, float baseValue, string expected) =>
            Assert.AreEqual(expected, PauseStatsPanel.Format(value, baseValue));
    }
}
