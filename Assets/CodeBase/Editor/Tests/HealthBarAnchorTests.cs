using CodeBase.Enemy;
using CodeBase.UI.Elements;
using Duskward;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class HealthBarAnchorTests
    {
        [TestCase("Tank", 1f)]
        [TestCase("Kamikadze", 0.4f)]
        [TestCase("Charger", 0.8f)]
        public void BarSitsRightAboveThePuppet(string kind, float scale)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Resources_moved/Enemy/{kind}.prefab");
            var style = Resources.Load<DuskwardStyle>("StaticData/DuskwardStyle");
            var rigPrefab = System.Array.Find(style.enemies, r => r.kind.ToString() == kind);
            GameObject enemy = Object.Instantiate(prefab);
            try
            {
                var gfx = enemy.GetComponentInChildren<EnemyGFX>();
                var rig = Object.Instantiate(rigPrefab, gfx.transform, false);
                rig.transform.localScale = new Vector3(1 / scale, 1 / scale, 1);
                enemy.AddComponent<HealthBarAnchor>().Attach(gfx, rig.transform, scale);

                float head = gfx.transform.position.y + HealthBarAnchor.Top(rigPrefab.transform, rigPrefab.transform);
                float bar = enemy.GetComponentInChildren<HpBar>().GetComponentInParent<Canvas>().transform.position.y;
                Assert.That(bar - head, Is.InRange(0.2f, 0.5f));
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }
    }
}
