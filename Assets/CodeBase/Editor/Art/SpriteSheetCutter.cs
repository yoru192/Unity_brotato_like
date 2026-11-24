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
        private const int HardWhite = 45;        // whiteness distance treated as background
        private const int SoftWhite = 140;       // fringe fades out up to this distance
        private const float MinObjectShare = 0.004f;
        private const int Padding = 6;

        [MenuItem("Tools/Art/Cut Sprite Sheet (white background)...")]
        private static void CutFromMenu()
        {
            string source = EditorUtility.OpenFilePanel("Sprite sheet on white background", "", "png,jpg,jpeg,jfif");
            if (string.IsNullOrEmpty(source))
                return;

            string outDir = EditorUtility.SaveFolderPanel("Output folder (inside Assets)", "Assets/Art", "");
            if (string.IsNullOrEmpty(outDir))
                return;

            string prefix = Path.GetFileNameWithoutExtension(source) + "_";
            List<string> files = Cut(source, ToProjectPath(outDir), prefix, removeLightInside: false);
            Debug.Log($"SpriteSheetCutter: {files.Count} sprites saved to {outDir}");
        }

        /// <param name="removeLightInside">Also clears near-white pixels inside objects (gaps between leaves
        /// that the border flood fill can't reach). Only for objects that have no white of their own.</param>
        public static List<string> Cut(string sourcePath, string outDir, string prefix, bool removeLightInside)
        {
            Color32[] pixels = LoadRgba(sourcePath, out int width, out int height);

            RemoveBackground(pixels, width, height);
            if (removeLightInside)
                RemoveLightInside(pixels);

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
        private static Color32[] LoadRgba(string path, out int width, out int height)
        {
            var source = new Texture2D(2, 2);
            source.LoadImage(File.ReadAllBytes(path));
            width = source.width;
            height = source.height;
            Color32[] pixels = source.GetPixels32();
            Object.DestroyImmediate(source);
            for (int i = 0; i < pixels.Length; i++)
                pixels[i].a = 255;
            return pixels;
        }

        private static int Whiteness(Color32 c) => (255 - c.r) + (255 - c.g) + (255 - c.b);

        private static void RemoveBackground(Color32[] pixels, int width, int height)
        {
            var background = new bool[pixels.Length];
            var queue = new Queue<int>();
            for (int x = 0; x < width; x++)
            {
                queue.Enqueue(x);
                queue.Enqueue((height - 1) * width + x);
            }
            for (int y = 0; y < height; y++)
            {
                queue.Enqueue(y * width);
                queue.Enqueue(y * width + width - 1);
            }

            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                if (background[i] || Whiteness(pixels[i]) > HardWhite)
                    continue;
                background[i] = true;
                int x = i % width, y = i / width;
                if (x > 0) queue.Enqueue(i - 1);
                if (x < width - 1) queue.Enqueue(i + 1);
                if (y > 0) queue.Enqueue(i - width);
                if (y < height - 1) queue.Enqueue(i + width);
            }

            for (int i = 0; i < pixels.Length; i++)
            {
                if (background[i])
                {
                    pixels[i] = new Color32(0, 0, 0, 0);
                    continue;
                }

                int x = i % width, y = i / width;
                bool edge = (x > 0 && background[i - 1]) || (x < width - 1 && background[i + 1])
                    || (y > 0 && background[i - width]) || (y < height - 1 && background[i + width]);
                int whiteness = Whiteness(pixels[i]);
                if (edge && whiteness < SoftWhite)
                    pixels[i].a = (byte)Mathf.Clamp(255f * (whiteness - HardWhite) / (SoftWhite - HardWhite), 0f, 255f);
            }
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
