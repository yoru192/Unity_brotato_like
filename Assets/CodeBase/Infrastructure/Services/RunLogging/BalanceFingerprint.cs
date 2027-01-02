using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace CodeBase.Infrastructure.Services.RunLogging
{
    /// <summary>
    /// All balance numbers of the static data as lines "Enemy/Ranger.damage=2" and a short hash of them: two runs with
    /// the same hash were played on the same numbers. New fields get in by themselves. Texts, colours, curves and
    /// references to assets are skipped, so a new icon or description does not change the hash.
    /// </summary>
    public static class BalanceFingerprint
    {
        private const string Root = "StaticData/";
        private const int MaxDepth = 6;

        private static readonly string[] Folders =
        {
            "Abilities", "Bosses", "Champion", "Deals", "Enemy", "Events", "Heroes", "Loot", "Map", "MetaUpgrades", "Perks",
            "Relics", "ShopItems", "Upgrades", "Waves", "WeaponMutations", "Weapons",
        };

        public static List<string> ReadGame()
        {
            var lines = new List<string>();
            foreach (string folder in Folders)
            foreach (ScriptableObject asset in Resources.LoadAll<ScriptableObject>(Root + folder))
                AddAsset(lines, $"{folder}/{asset.name}", asset);

            Sort(lines);
            return lines;
        }

        /// <summary>Adds the lines of one asset; call <see cref="Sort"/> after the last one.</summary>
        public static void AddAsset(List<string> lines, string path, ScriptableObject asset) =>
            AddFields(lines, path, asset, 0);

        public static void Sort(List<string> lines) => lines.Sort(StringComparer.Ordinal);

        /// <summary>FNV-1a, 32 bits, 8 hex digits. string.GetHashCode may differ between computers.</summary>
        public static string Hash(List<string> lines)
        {
            uint hash = 2166136261;
            foreach (byte value in Encoding.UTF8.GetBytes(string.Join("\n", lines)))
                hash = unchecked((hash ^ value) * 16777619);
            return hash.ToString("x8", CultureInfo.InvariantCulture);
        }

        private static void AddFields(List<string> lines, string path, object owner, int depth)
        {
            if (depth > MaxDepth) return;

            foreach (FieldInfo field in owner.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!field.IsNotSerialized)
                    AddValue(lines, $"{path}.{field.Name}", field.GetValue(owner), depth);
            }
        }

        private static void AddValue(List<string> lines, string path, object value, int depth)
        {
            switch (value)
            {
                case null:
                case string _:
                case UnityEngine.Object _:
                    return;
                case int number:
                    lines.Add($"{path}={number.ToString(CultureInfo.InvariantCulture)}");
                    return;
                case float number:
                    lines.Add($"{path}={Format(number)}");
                    return;
                case bool flag:
                    lines.Add($"{path}={(flag ? "true" : "false")}");
                    return;
                case Enum option:
                    lines.Add($"{path}={option}");
                    return;
                case Vector2 vector:
                    lines.Add($"{path}={Format(vector.x)};{Format(vector.y)}");
                    return;
                case IList list:
                    for (int i = 0; i < list.Count; i++)
                        AddValue(lines, $"{path}[{i}]", list[i], depth + 1);
                    return;
            }

            // Own nested data only: this skips Color, AnimationCurve, AssetReference...
            Type type = value.GetType();
            if (type.IsSerializable && type.Namespace != null && type.Namespace.StartsWith("CodeBase"))
                AddFields(lines, path, value, depth + 1);
        }

        private static string Format(float number) => number.ToString("0.####", CultureInfo.InvariantCulture);
    }
}
