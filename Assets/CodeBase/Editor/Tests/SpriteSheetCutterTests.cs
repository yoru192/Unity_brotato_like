using CodeBase.Editor.Art;
using NUnit.Framework;
using UnityEngine;

namespace CodeBase.Editor.Tests
{
    public class SpriteSheetCutterTests
    {
        private const int Size = 100;
        private static readonly Color32 White = new Color32(255, 255, 255, 255);
        private static readonly Color32 Outline = new Color32(30, 30, 30, 255);
        private static readonly Color32 Bone = new Color32(215, 205, 180, 255);

        private Color32[] _pixels;

        // White sheet with a dark-outlined ring: a big white hole in the middle (a gap between stems),
        // a light "bone" band with a tiny pure-white highlight, and a light halo outside the outline.
        [SetUp]
        public void SetUp()
        {
            _pixels = new Color32[Size * Size];
            for (int i = 0; i < _pixels.Length; i++)
                _pixels[i] = White;

            Fill(20, 20, 80, 80, Outline);
            Fill(23, 23, 77, 77, Bone);
            Fill(35, 35, 65, 65, Outline);
            Fill(38, 38, 62, 62, White);        // enclosed gap: 24x24 pure white
            Fill(26, 26, 28, 28, White);        // highlight on the bone: 3x3 pure white
            Fill(10, 45, 19, 55, new Color32(240, 245, 238, 255)); // pale halo touching the outline
        }

        [Test]
        public void BorderBackground_IsCleared()
        {
            SpriteSheetCutter.RemoveBackground(_pixels, Size, Size);

            Assert.AreEqual(0, At(2, 2).a);
        }

        [Test]
        public void EnclosedWhiteGap_IsCleared()
        {
            SpriteSheetCutter.RemoveBackground(_pixels, Size, Size);

            Assert.AreEqual(0, At(50, 50).a);
        }

        [Test]
        public void LightHalo_IsCleared()
        {
            SpriteSheetCutter.RemoveBackground(_pixels, Size, Size);

            Assert.AreEqual(0, At(15, 50).a);
        }

        [Test]
        public void LightObjectAndSmallHighlight_AreKept()
        {
            SpriteSheetCutter.RemoveBackground(_pixels, Size, Size);

            Assert.AreEqual(255, At(30, 50).a, "bone");
            Assert.AreEqual(255, At(27, 27).a, "highlight");
            Assert.AreEqual(255, At(21, 50).a, "outline");
        }

        [Test]
        public void SmallGapInsideOutline_IsCleared()
        {
            Fill(84, 84, 96, 96, Outline);
            Fill(88, 88, 92, 92, White); // 4x4 gap between thorns

            SpriteSheetCutter.RemoveBackground(_pixels, Size, Size);

            Assert.AreEqual(0, At(89, 89).a);
        }

        [Test]
        public void SmallHighlightOnColouredObject_IsKept()
        {
            Fill(84, 84, 96, 96, new Color32(200, 130, 40, 255)); // amber, no outline around the highlight
            Fill(88, 88, 92, 92, White);

            SpriteSheetCutter.RemoveBackground(_pixels, Size, Size);

            Assert.AreEqual(255, At(89, 89).a);
        }

        [Test]
        public void EnclosedLightObjectWithWhiteShading_IsKept()
        {
            // An eggshell: outlined, light lavender shading with a lot of pure white mixed in.
            var shell = new Color32[Size * Size];
            for (int i = 0; i < shell.Length; i++)
                shell[i] = White;
            _pixels = shell;
            Fill(30, 30, 70, 70, Outline);
            for (int y = 33; y < 67; y++)
                for (int x = 33; x < 67; x++)
                    Set(x, y, (x + y) % 3 == 0 ? White : new Color32(238, 232, 245, 255));

            SpriteSheetCutter.RemoveBackground(_pixels, Size, Size);

            Assert.AreEqual(255, At(50, 51).a);
        }

        [Test]
        public void EdgePixel_LosesTheWhiteMixedIntoIt()
        {
            // Half outline, half white: should come out as the outline colour at half alpha.
            Set(20, 30, new Color32(142, 142, 142, 255));

            SpriteSheetCutter.RemoveBackground(_pixels, Size, Size);

            Color32 edge = At(20, 30);
            Assert.Less(edge.a, 255);
            Assert.Greater(edge.a, 0);
            Assert.Less(edge.r, 80, "white was not un-blended");
        }

        private void Fill(int x0, int y0, int x1, int y1, Color32 color)
        {
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                    Set(x, y, color);
        }

        private void Set(int x, int y, Color32 color) => _pixels[y * Size + x] = color;

        private Color32 At(int x, int y) => _pixels[y * Size + x];
    }
}
