using System.Collections.Generic;
using CodeBase.Data;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.MetaProgress;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.MetaUpgrade;
using UnityEditor;
using UnityEngine;

namespace CodeBase.Editor
{
    /// <summary>
    /// Tools > Meta Progress: wipes the saved progress between runs or buys everything in it. Works in Play Mode too;
    /// the stats of a hero are set when the run starts, so a run in progress keeps its old ones.
    /// </summary>
    public static class MetaProgressTools
    {
        private const string Title = "Meta Progress";
        private const int MaxedEssence = 9999;

        [MenuItem("Tools/Meta Progress/Reset", priority = 0)]
        private static void Reset()
        {
            if (EditorUtility.DisplayDialog(Title,
                    "Скинути есенцію, апгрейди, відкритих героїв і статистику забігів? Повернути їх не можна.",
                    "Скинути", "Скасувати"))
                Apply(new MetaProgress());
        }

        [MenuItem("Tools/Meta Progress/Max Out", priority = 1)]
        private static void MaxOut()
        {
            if (!EditorUtility.DisplayDialog(Title,
                    $"Прокачати всі апгрейди до максимуму, відкрити всіх героїв і дати {MaxedEssence} есенції? " +
                    "Статистика забігів лишиться, а куплені зараз рівні повернути не можна.",
                    "Прокачати", "Скасувати"))
                return;

            MetaProgress data = Read();
            MaxOut(data, Resources.LoadAll<HeroStaticData>("StaticData/Heroes"),
                Resources.LoadAll<MetaUpgradeStaticData>("StaticData/MetaUpgrades"));
            Apply(data);
        }

        /// <summary>Every upgrade at its last level, every paid hero unlocked; run stats stay as they are.</summary>
        public static void MaxOut(MetaProgress data, IEnumerable<HeroStaticData> heroes,
            IEnumerable<MetaUpgradeStaticData> upgrades)
        {
            data.essence = Mathf.Max(data.essence, MaxedEssence);

            data.unlockedHeroes = new List<HeroTypeId>();
            foreach (HeroStaticData hero in heroes)
            {
                if (hero.unlockCost > 0)
                    data.unlockedHeroes.Add(hero.heroTypeId);
            }

            data.upgrades = new List<MetaUpgradeEntry>();
            foreach (MetaUpgradeStaticData upgrade in upgrades)
                data.upgrades.Add(new MetaUpgradeEntry { id = upgrade.id, level = upgrade.MaxLevel });
        }

        private static MetaProgress Read()
        {
            string json = PlayerPrefs.GetString(MetaProgressService.PrefsKey, string.Empty);
            MetaProgress data = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<MetaProgress>(json);
            return data ?? new MetaProgress();
        }

        private static void Apply(MetaProgress data)
        {
            PlayerPrefs.SetString(MetaProgressService.PrefsKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();

            // The running game holds its own copy and would write it back at the end of the run.
            if (Application.isPlaying)
                AllServices.Container.Single<IMetaProgressService>()?.Load();

            Debug.Log($"Meta progress: {data.essence} essence, {data.upgrades.Count} upgrades, " +
                      $"{data.unlockedHeroes.Count} bought heroes.");
        }
    }
}
