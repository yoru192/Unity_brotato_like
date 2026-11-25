using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CodeBase.Editor.Art
{
    /// <summary>
    /// Cuts an AI-generated sprite sheet (objects on a flat white background, PNG or JPEG) into separate
    /// transparent PNGs: removes the background by flood fill from the borders, fades the light fringe,
    /// drops small specks and text labels, and saves every big object as its own file.
    /// </summary>
    public static class SpriteSheetCutter
    {
        // Distances from white (largest channel distance, 0..255).
        private const int PureWhite = 12;        // JPEG-noisy pure white: what a background gap is made of
        private const int LightWhite = 40;       // light enough to belong to a background region (halos, gradients)
        private const int EdgeWhite = 200;       // edge pixels lighter than this (outlines are ~220+) are part white: faded and un-blended
        private const int EdgeBand = 2;          // how many pixels into the object the edge fade reaches
        private const byte TransparentAlpha = 20; // in an already transparent sheet, pixels below this count as background
        // An enclosed light region is background when it has this many pure-white pixels (highlights are smaller).
        private const int MinHoleSeedPixels = 40;
        private const float MinHoleSeedShare = 0.00004f;
        private const float MinHolePureShare = 0.6f;
        // Smaller enclosed gaps count only when ringed by dark outline pixels.
        private const int MinSmallGapSeeds = 3;
        private const float MinSmallGapPureShare = 0.3f;
        private const int MaxSmallGapPixels = 600;
        private const int GapRingWidth = 3;
        private const float DarkLuminance = 95f;
        private const float MinGapDarkShare = 0.25f;
        private const float MinObjectShare = 0.004f;
        private const int Padding = 6;

        [MenuItem("Tools/Art/Cut Sprite Sheet (white background)...")]
        private static void CutFromMenu()
        {
            string source = EditorUtility.OpenFilePanel("Sprite sheet (white or already transparent background)", "", "png,jpg,jpeg,jfif");
            if (string.IsNullOrEmpty(source))
                return;

            string outDir = EditorUtility.SaveFolderPanel("Output folder (inside Assets)", "Assets/Art", "");
            if (string.IsNullOrEmpty(outDir))
                return;

            string prefix = Path.GetFileNameWithoutExtension(source) + "_";
            List<string> files = Cut(source, ToProjectPath(outDir), prefix, removeLightInside: false);
            Debug.Log($"SpriteSheetCutter: {files.Count} sprites saved to {outDir}");
        }

        /// <param name="sourcePath">A sheet on a white background, or a PNG whose background was already removed
        /// (e.g. by localbg.app, which handles gaps between leaves and soft edges better): then its alpha is used
        /// as is and only the splitting into objects is done.</param>
        /// <param name="removeLightInside">Also clears near-white pixels inside objects (gaps between leaves
        /// that the border flood fill can't reach). Only for objects that have no white of their own.</param>
        public static List<string> Cut(string sourcePath, string outDir, string prefix, bool removeLightInside)
        {
            Color32[] pixels = LoadRgba(sourcePath, out int width, out int height, out bool hasTransparency);

            if (hasTransparency)
            {
                CleanTransparentSheet(pixels, width, height);
            }
            else
            {
                RemoveBackground(pixels, width, height);
                if (removeLightInside)
                    RemoveLightInside(pixels);
            }

            List<int[]> objects = FindObjects(pixels, width, height);
            Directory.CreateDirectory(outDir);

            var saved = new List<string>();
            for (int i = 0; i < objects.Count; i++)
            {
                string path = Path.Combine(outDir, prefix + i + ".png").Replace('\\', '/');
                SaveCrop(pixels, width, height, objects[i], path);
                saved.Add(path);
            }

            AssetDatabase.Refresh();
            return saved;
        }

        // LoadImage switches the texture to RGB24 for JPEGs, so copy into an RGBA buffer explicitly.
        private static Color32[] LoadRgba(string path, out int width, out int height, out bool hasTransparency)
        {
            var source = new Texture2D(2, 2);
            source.LoadImage(File.ReadAllBytes(path));
            width = source.width;
            height = source.height;
            bool alphaFormat = source.format == TextureFormat.RGBA32 || source.format == TextureFormat.ARGB32;
            Color32[] pixels = source.GetPixels32();
            Object.DestroyImmediate(source);

            hasTransparency = false;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (!alphaFormat)
                    pixels[i].a = 255;
                else if (pixels[i].a < 255)
                    hasTransparency = true;
            }
            return pixels;
        }

        /// <summary>How far a pixel is from pure white: the largest channel distance (0 = white, 255 = has a black channel).</summary>
        private static int DistanceFromWhite(Color32 c) => 255 - Mathf.Min(c.r, Mathf.Min(c.g, c.b));

        /// <summary>
        /// Clears the white background, including white gaps enclosed by the object (between stems, bones,
        /// branches) and soft light halos, then fades the edge and removes the white mixed into edge pixels.
        /// <para>Light pixels are grouped into connected regions; a region is background if it touches the
        /// image border, or if it is enclosed but big and almost all near-pure white. The style's dark outlines
        /// separate regions, so light parts of objects (bones, eggs, pale caps) stay: they are shaded, and their
        /// pure white is only highlights.</para>
        /// </summary>
        public static void RemoveBackground(Color32[] pixels, int width, int height)
        {
            var distance = new int[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
                distance[i] = DistanceFromWhite(pixels[i]);

            bool[] background = FindBackground(distance, pixels, width, height);

            int[] stepsToBackground = StepsToBackground(background, width, height, EdgeBand);
            for (int i = 0; i < pixels.Length; i++)
            {
                if (background[i])
                {
                    pixels[i] = new Color32(0, 0, 0, 0);
                    continue;
                }

                if (stepsToBackground[i] > EdgeBand || distance[i] >= EdgeWhite)
                    continue;

                // The pixel is a mix of the object colour and white: alpha from how far it is from white,
                // colour un-blended from white so no light rim is left on dark ground.
                float alpha = Mathf.Clamp01((float)distance[i] / EdgeWhite);
                Color32 c = pixels[i];
                pixels[i] = new Color32(Unblend(c.r, alpha), Unblend(c.g, alpha), Unblend(c.b, alpha),
                    (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }

        /// <summary>
        /// Cleans a sheet whose background was already removed by an AI remover (localbg.app). The remover
        /// handles soft halos and JPEG noise well, but keeps the white-mixed colour in soft edge pixels (a light
        /// rim on dark ground) and misses small white gaps inside objects (between reeds, thorns). So the sheet
        /// is laid back onto pure white and run through <see cref="RemoveBackground"/>, which un-blends the
        /// rim and finds enclosed gaps; the result keeps the lower of the two alphas.
        /// </summary>
        public static void CleanTransparentSheet(Color32[] pixels, int width, int height)
        {
            var removerAlpha = new byte[pixels.Length];
            var overWhite = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 c = pixels[i];
                removerAlpha[i] = c.a;
                float a = c.a / 255f;
                overWhite[i] = new Color32(OverWhite(c.r, a), OverWhite(c.g, a), OverWhite(c.b, a), 255);
                pixels[i] = overWhite[i];
            }

            RemoveBackground(pixels, width, height);

            for (int i = 0; i < pixels.Length; i++)
            {
                byte alpha = removerAlpha[i];
                if (alpha >= pixels[i].a)
                    continue;
                if (alpha < TransparentAlpha)
                {
                    pixels[i] = new Color32(0, 0, 0, 0);
                    continue;
                }

                // The remover's alpha is the lower one: un-blend the white with it instead.
                Color32 c = overWhite[i];
                float a = alpha / 255f;
                pixels[i] = new Color32(Unblend(c.r, a), Unblend(c.g, a), Unblend(c.b, a), alpha);
            }
        }

        private static byte OverWhite(byte value, float alpha) =>
            (byte)Mathf.RoundToInt(value * alpha + 255f * (1f - alpha));

        private static byte Unblend(byte value, float alpha) =>
            (byte)Mathf.Clamp(Mathf.RoundToInt(255f - (255f - value) / Mathf.Max(alpha, 0.01f)), 0, 255);

        private static bool[] FindBackground(int[] distance, Color32[] pixels, int width, int height)
        {
            var region = new int[distance.Length];
            var background = new bool[distance.Length];
            var members = new List<int>();
            var queue = new Queue<int>();
            int minHoleSeeds = Mathf.Max(MinHoleSeedPixels, Mathf.RoundToInt(distance.Length * MinHoleSeedShare));
            int next = 0;

            for (int start = 0; start < distance.Length; start++)
            {
                if (region[start] != 0 || distance[start] >= LightWhite)
                    continue;

                next++;
                members.Clear();
                int seeds = 0;
                bool touchesBorder = false;
                region[start] = next;
                queue.Enqueue(start);
                while (queue.Count > 0)
                {
                    int i = queue.Dequeue();
                    members.Add(i);
                    if (distance[i] < PureWhite)
                        seeds++;
                    int x = i % width, y = i / width;
                    if (x == 0 || y == 0 || x == width - 1 || y == height - 1)
                        touchesBorder = true;
                    Visit(x > 0 ? i - 1 : -1);
                    Visit(x < width - 1 ? i + 1 : -1);
                    Visit(y > 0 ? i - width : -1);
                    Visit(y < height - 1 ? i + width : -1);
                }

                // An enclosed gap is almost all pure white; a light object (eggshell, bone) is shaded with some white.
                // Small gaps (between thorns, leaves, reeds) are told from highlights by their surroundings:
                // a gap sits inside the dark outline, a highlight inside the object's own colour.
                float pureShare = (float)seeds / members.Count;
                bool bigGap = seeds >= minHoleSeeds && pureShare >= MinHolePureShare;
                bool smallGap = !bigGap && members.Count <= MaxSmallGapPixels && seeds >= MinSmallGapSeeds
                                && pureShare >= MinSmallGapPureShare
                                && DarkShareAround(members, region, next, pixels, width, height) >= MinGapDarkShare;
                if (touchesBorder || bigGap || smallGap)
                    foreach (int i in members)
                        background[i] = true;

                void Visit(int j)
                {
                    if (j >= 0 && region[j] == 0 && distance[j] < LightWhite)
                    {
                        region[j] = next;
                        queue.Enqueue(j);
                    }
                }
            }

            return background;
        }

        /// <summary>
        /// Share of dark (outline) pixels in a band <see cref="GapRingWidth"/> pixels wide around a region.
        /// The band is wider than one pixel because the pixels right next to a gap are the light anti-aliased
        /// transition; the outline starts a pixel or two further out.
        /// </summary>
        private static float DarkShareAround(List<int> members, int[] region, int id, Color32[] pixels, int width, int height)
        {
            var visited = new HashSet<int>(members);
            var frontier = new List<int>(members);
            var nextFrontier = new List<int>();
            int dark = 0, total = 0;

            for (int ring = 0; ring < GapRingWidth; ring++)
            {
                nextFrontier.Clear();
                foreach (int i in frontier)
                {
                    int x = i % width, y = i / width;
                    Add(x > 0 ? i - 1 : -1);
                    Add(x < width - 1 ? i + 1 : -1);
                    Add(y > 0 ? i - width : -1);
                    Add(y < height - 1 ? i + width : -1);
                }
                frontier.Clear();
                frontier.AddRange(nextFrontier);
            }

            return total > 0 ? (float)dark / total : 0f;

            void Add(int j)
            {
                if (j < 0 || region[j] == id || !visited.Add(j))
                    return;
                nextFrontier.Add(j);
                Color32 c = pixels[j];
                total++;
                if (0.299f * c.r + 0.587f * c.g + 0.114f * c.b < DarkLuminance)
                    dark++;
            }
        }

        /// <summary>4-neighbour steps from every pixel to the nearest background pixel, capped at maxSteps + 1.</summary>
        private static int[] StepsToBackground(bool[] background, int width, int height, int maxSteps)
        {
            var steps = new int[background.Length];
            for (int i = 0; i < steps.Length; i++)
                steps[i] = background[i] ? 0 : maxSteps + 1;

            for (int step = 1; step <= maxSteps; step++)
            {
                for (int i = 0; i < steps.Length; i++)
                {
                    if (steps[i] <= step)
                        continue;
                    int x = i % width, y = i / width;
                    if ((x > 0 && steps[i - 1] == step - 1) || (x < width - 1 && steps[i + 1] == step - 1)
                        || (y > 0 && steps[i - width] == step - 1) || (y < height - 1 && steps[i + width] == step - 1))
                        steps[i] = step;
                }
            }

            return steps;
        }

        private static void RemoveLightInside(Color32[] pixels)
        {
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 c = pixels[i];
                if (c.a == 0)
                    continue;
                int max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                int min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                if (max - min > 40)
                    continue;
                int luminance = (c.r + c.g + c.b) / 3;
                if (luminance > 185)
                    pixels[i] = new Color32(0, 0, 0, 0);
                else if (luminance > 150)
                    pixels[i].a = (byte)Mathf.Min(c.a, (185 - luminance) * 7);
            }
        }

        /// <summary>Bounding boxes (minX, minY, maxX, maxY) of the big opaque blobs, top-to-bottom, left-to-right.
        /// Small pieces inside or right next to a big blob (leaves, blades of grass) are merged into it;
        /// everything else small (labels, specks) is cleared.</summary>
        private static List<int[]> FindObjects(Color32[] pixels, int width, int height)
        {
            var label = new int[pixels.Length];
            var blobs = new List<int[]>(); // minX, minY, maxX, maxY, count, id
            var queue = new Queue<int>();
            int next = 0;

            for (int start = 0; start < pixels.Length; start++)
            {
                if (pixels[start].a < 20 || label[start] != 0)
                    continue;

                next++;
                int minX = width, minY = height, maxX = 0, maxY = 0, count = 0;
                label[start] = next;
                queue.Enqueue(start);
                while (queue.Count > 0)
                {
                    int i = queue.Dequeue();
                    int x = i % width, y = i / width;
                    count++;
                    minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                    minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                    TryVisit(x > 0 ? i - 1 : -1);
                    TryVisit(x < width - 1 ? i + 1 : -1);
                    TryVisit(y > 0 ? i - width : -1);
                    TryVisit(y < height - 1 ? i + width : -1);
                }
                blobs.Add(new[] { minX, minY, maxX, maxY, count, next });

                void TryVisit(int j)
                {
                    if (j >= 0 && label[j] == 0 && pixels[j].a >= 20)
                    {
                        label[j] = next;
                        queue.Enqueue(j);
                    }
                }
            }

            blobs.Sort((a, b) => b[4].CompareTo(a[4]));
            List<int[]> big = blobs.FindAll(b => b[4] > pixels.Length * MinObjectShare);
            var keep = new HashSet<int>();
            foreach (int[] b in big)
                keep.Add(b[5]);

            const int near = 12;
            foreach (int[] small in blobs)
            {
                if (keep.Contains(small[5]))
                    continue;
                foreach (int[] b in big)
                {
                    if (small[0] < b[0] - near || small[2] > b[2] + near || small[1] < b[1] - near || small[3] > b[3] + near)
                        continue;
                    b[0] = Mathf.Min(b[0], small[0]); b[1] = Mathf.Min(b[1], small[1]);
                    b[2] = Mathf.Max(b[2], small[2]); b[3] = Mathf.Max(b[3], small[3]);
                    keep.Add(small[5]);
                    break;
                }
            }

            for (int i = 0; i < pixels.Length; i++)
                if (label[i] != 0 && !keep.Contains(label[i]))
                    pixels[i] = new Color32(0, 0, 0, 0);

            int rowHeight = Mathf.Max(1, height / 3);
            big.Sort((a, b) =>
            {
                int rowA = (height - a[3]) / rowHeight, rowB = (height - b[3]) / rowHeight;
                return rowA != rowB ? rowA.CompareTo(rowB) : a[0].CompareTo(b[0]);
            });
            return big;
        }

        private static void SaveCrop(Color32[] pixels, int width, int height, int[] box, string path)
        {
            int x0 = Mathf.Max(0, box[0] - Padding), y0 = Mathf.Max(0, box[1] - Padding);
            int x1 = Mathf.Min(width - 1, box[2] + Padding), y1 = Mathf.Min(height - 1, box[3] + Padding);
            int cropWidth = x1 - x0 + 1, cropHeight = y1 - y0 + 1;

            var crop = new Color32[cropWidth * cropHeight];
            for (int y = 0; y < cropHeight; y++)
                System.Array.Copy(pixels, (y0 + y) * width + x0, crop, y * cropWidth, cropWidth);

            var texture = new Texture2D(cropWidth, cropHeight, TextureFormat.RGBA32, false);
            texture.SetPixels32(crop);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        private static string ToProjectPath(string absolute)
        {
            string root = Path.GetFullPath(Application.dataPath + "/..").Replace('\\', '/');
            absolute = absolute.Replace('\\', '/');
            return absolute.StartsWith(root) ? absolute.Substring(root.Length + 1) : absolute;
        }
    }
}
