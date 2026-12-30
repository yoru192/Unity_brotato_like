using Duskward.Hero3D;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class Hero3DPreviewTests
    {
        private GameObject _parent;
        private Material _template;

        [SetUp]
        public void SetUp()
        {
            _parent = new GameObject("Hero3D test");
            _template = new Material(Shader.Find("Duskward/Hero3D/Toon"));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Renderer r in _parent.GetComponentsInChildren<Renderer>())
                Object.DestroyImmediate(r.sharedMaterial);
            Object.DestroyImmediate(_parent);
            Object.DestroyImmediate(_template);
        }

        [TestCase("Duskward/Hero3D/Toon")]
        [TestCase("Duskward/Hero3D/Canvas")]
        public void Shader_IsFoundAndCompiles(string name)
        {
            Shader shader = Shader.Find(name);
            Assert.IsNotNull(shader, name);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), name);
        }

        [Test]
        public void Placeholder_StandsOnTheOriginWithoutColliders()
        {
            Hero3DPlaceholder hero = Hero3DPlaceholder.Build(_parent.transform, _template);

            Renderer[] renderers = hero.Root.GetComponentsInChildren<Renderer>();
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);

            Assert.That(renderers.Length, Is.GreaterThan(10));
            Assert.That(b.min.y, Is.InRange(-.1f, .1f));
            Assert.That(b.size.y, Is.InRange(1.8f, 2.4f));
            Assert.IsEmpty(hero.Root.GetComponentsInChildren<Collider>());
            Assert.IsNotNull(hero.LeftLeg);
            Assert.IsNotNull(hero.RightArm);
        }
    }
}
