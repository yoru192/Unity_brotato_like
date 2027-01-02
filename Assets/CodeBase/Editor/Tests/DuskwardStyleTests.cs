using CodeBase.Common;
using CodeBase.Logic;
using CodeBase.Player;
using CodeBase.StaticData.Arena;
using Duskward;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CodeBase.Editor.Tests
{
    public class DuskwardStyleTests
    {
        private DuskwardStyle _style;

        [SetUp]
        public void LoadStyle()
        {
            _style = Resources.Load<DuskwardStyle>("StaticData/DuskwardStyle");
            Assert.IsNotNull(_style);
        }

        [Test]
        public void FirstBiomeUsesTheForestSheetAndBossKeepsItsLayout()
        {
            var library = Resources.Load<ArenaBiomeLibrary>("StaticData/Arena/ArenaBiomeLibrary");
            Assert.IsNotNull(_style.forest);
            Assert.AreSame(_style.forest, library.ForNode(0, 10, false));
            Assert.AreNotSame(_style.forest, library.ForNode(9, 10, true));
            Assert.AreNotSame(_style.forest, library.ForNode(6, 10, false));
            Assert.IsNotNull(_style.forest.dressing);
            Assert.IsNotNull(_style.shadow);
            Assert.IsNotNull(_style.arc);
            Assert.IsNotNull(_style.soil);
            Assert.AreEqual(1254, _style.landmarks.width);
            Assert.AreEqual(1254, _style.landmarks.height);
        }

        [Test]
        public void ForestPropsAreSolidPrefabs()
        {
            Assert.AreEqual(7, _style.forestSites.Length);
            var props = new System.Collections.Generic.List<ForestProp>(_style.forestSites) { _style.forestTree, _style.forestThicket };
            foreach (var prop in props)
            {
                Assert.IsTrue(prop);
                Assert.IsTrue(prop.View, prop.name);
                Assert.IsTrue(prop.View.sprite, prop.name);
                foreach (var glow in prop.Lights)
                    Assert.IsTrue(glow, prop.name);
                var solids = prop.GetComponentsInChildren<Collider2D>(true);
                Assert.IsNotEmpty(solids, prop.name);
                foreach (var solid in solids)
                    Assert.AreEqual(PhysicsLayers.Walls, solid.gameObject.layer, prop.name);
            }
        }

        [Test]
        public void ArenaBoundsAreOnTheWallsLayer()
        {
            // The forest border is only decoration, so enemy wall checks rely on these colliders.
            var arena = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources_moved/Arena/Arena_Default.prefab");
            Assert.IsNotNull(arena);
            var bounds = arena.GetComponentInChildren<ArenaBounds>(true);
            Assert.IsNotNull(bounds);
            Assert.AreEqual(PhysicsLayers.Walls, bounds.gameObject.layer);
        }

        [TestCase("Tank")]
        [TestCase("Kamikadze")]
        [TestCase("Ranger")]
        [TestCase("Charger")]
        [TestCase("Healer")]
        [TestCase("Caster")]
        public void ForestPuppetIsUniqueAndVisualOnly(string kind)
        {
            var matches = System.Array.FindAll(_style.enemies, r => r && r.kind.ToString() == kind);
            Assert.AreEqual(1, matches.Length);
            var rig = matches[0];
            Assert.IsNotNull(rig.GetComponent<SortingGroup>());
            Assert.IsEmpty(rig.GetComponentsInChildren<Collider2D>(true));
            Assert.IsNotNull(rig.body);
            Assert.IsNotNull(rig.left);
            Assert.IsNotNull(rig.right);
            Assert.IsNotNull(rig.prop);
            if (kind == "Kamikadze") Assert.IsNotNull(rig.extra);
            else Assert.IsNotNull(rig.head);
            if (kind == "Tank" || kind == "Charger")
            {
                Assert.IsNotNull(rig.rearLeft);
                Assert.IsNotNull(rig.rearRight);
            }
            foreach (var part in rig.GetComponentsInChildren<SpriteRenderer>(true))
                Assert.IsNotNull(part.sprite, part.name);
        }

        [TestCase("Shielded", 0)]
        [TestCase("Splitter", 4)]
        [TestCase("Splitling", 2)]
        [TestCase("Larva", 3)]
        [TestCase("BroodQueen", 2)]
        public void SwarmPuppetIsUniqueVisualOnlyAndComplete(string kind, int feet)
        {
            var matches = System.Array.FindAll(_style.enemies, r => r && r.kind.ToString() == kind);
            Assert.AreEqual(1, matches.Length);
            var rig = matches[0];
            Assert.IsNotNull(rig.GetComponent<SortingGroup>());
            Assert.IsEmpty(rig.GetComponentsInChildren<Collider2D>(true));
            Assert.IsNotNull(rig.body);
            Assert.AreEqual(feet, rig.feet.Length);
            CollectionAssert.AllItemsAreNotNull(rig.feet);
            if (kind != "Splitling") Assert.IsNotNull(rig.head);
            if (kind == "Shielded") { Assert.IsNotNull(rig.prop); Assert.IsNotNull(rig.left); Assert.IsNotNull(rig.right); }
            if (kind == "Larva") Assert.IsNotNull(rig.extra);
            if (kind == "BroodQueen")
                CollectionAssert.AllItemsAreNotNull(new[] { rig.left, rig.right, rig.prop, rig.extra, rig.rearLeft, rig.rearRight, rig.jawLeft, rig.jawRight });
            foreach (var part in rig.GetComponentsInChildren<SpriteRenderer>(true))
                Assert.IsNotNull(part.sprite, part.name);
        }

        [Test]
        public void TalonHasEveryPartTheBowPoseMoves()
        {
            var rig = _style.talon.GetComponent<ArcherRig>();
            Assert.IsNotNull(rig);
            var property = new SerializedObject(rig).GetIterator();
            while (property.NextVisible(true))
                if (property.propertyType == SerializedPropertyType.ObjectReference)
                    Assert.IsTrue(property.objectReferenceValue, property.name);
            foreach (var part in rig.GetComponentsInChildren<SpriteRenderer>(true))
                Assert.IsNotNull(part.sprite, part.name);
        }

        [TestCase(DuskwardSkin.Mouse, "Bite")]
        [TestCase(DuskwardSkin.Abrams, "Slash")]
        [TestCase(DuskwardSkin.Talon, "Slash")]
        public void VisualRigHasNoGameplayCollidersAndDefinesCombatClips(DuskwardSkin skin, string attack)
        {
            var rig = _style.SkinPrefab(skin);
            Assert.IsNotNull(rig);
            Assert.IsNotNull(rig.GetComponent<SortingGroup>());
            Assert.IsEmpty(rig.GetComponentsInChildren<Collider2D>(true));
            var clips = rig.runtimeAnimatorController.animationClips;
            foreach (var name in new[] { "Idle", "Run", attack })
                Assert.IsTrue(System.Array.Exists(clips, c => c.name == name), name);
        }
    }
}
