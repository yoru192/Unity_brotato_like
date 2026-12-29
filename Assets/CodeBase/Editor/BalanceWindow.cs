using System.Collections.Generic;
using System.Linq;
using CodeBase.Enemy;
using CodeBase.Player.Movement;
using CodeBase.StaticData;
using CodeBase.StaticData.Enemy;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.Weapon;
using CodeBase.Weapon;
using UnityEditor;
using UnityEngine;

namespace CodeBase.Editor
{
    public class BalanceWindow : EditorWindow
    {
        private enum Tab
        {
            Player,
            Enemy,
            Weapon,
            Upgrade
        }

        private Tab _tab;

        private HeroStaticData[] _heroes;
        private EnemyStaticData[] _enemies;
        private WeaponStaticData[] _weapons;
        private UpgradeStaticData[] _upgrades;

        private int _selectedHero;
        private int _selectedEnemy;
        private int _selectedWeapon;
        private int _selectedUpgradeIndex;
        
        private StatModifierType _selectedUpgradeType;

        [MenuItem("Tools/Balance Window")]
        public static void Open() => GetWindow<BalanceWindow>("Balance");

        private void OnEnable() => Load();

        private void Load()
        {
            _heroes = Resources.LoadAll<HeroStaticData>("StaticData/Heroes");

            _enemies = Resources.LoadAll<EnemyStaticData>("StaticData");
            _weapons = Resources.LoadAll<WeaponStaticData>("StaticData");
            _upgrades = Resources.LoadAll<UpgradeStaticData>("StaticData");
        }

        private void OnGUI()
        {
            _tab = (Tab)GUILayout.Toolbar((int)_tab, new[] { "Player", "Enemy", "Weapon", "Upgrade" });
            GUILayout.Space(10);

            switch (_tab)
            {
                case Tab.Player: DrawPlayer(); break;
                case Tab.Enemy: DrawEnemy(); break;
                case Tab.Weapon: DrawWeapon(); break;
                case Tab.Upgrade: DrawUpgrade(); break;
            }
        }

        // ================= PLAYER =================

        private void DrawPlayer()
        {
            if (_heroes == null || _heroes.Length == 0)
            {
                EditorGUILayout.HelpBox("PlayerStaticData not found", MessageType.Warning);
                return;
            }
            
            string[] names = _heroes.Select(h => h.heroTypeId.ToString()).ToArray();
            _selectedHero = EditorGUILayout.Popup("Hero", _selectedHero, names);
            
            var hero = _heroes[_selectedHero];
            
            EditorGUI.BeginChangeCheck();

            GUILayout.Label("HERO SETTINGS", EditorStyles.boldLabel);

            hero.maxStamina = EditorGUILayout.FloatField("Max Stamina", hero.maxStamina);
            hero.regenRateStamina = EditorGUILayout.FloatField("Stamina Regen", hero.regenRateStamina);
            hero.maxHealth = EditorGUILayout.FloatField("Max HP", hero.maxHealth);
            hero.hpRegenPerMinute = EditorGUILayout.FloatField("HP Regen per minute", hero.hpRegenPerMinute);
            hero.moveSpeed = EditorGUILayout.FloatField("Move Speed", hero.moveSpeed);
            GUILayout.Space(5);
            GUILayout.Label("Start Weapons", EditorStyles.boldLabel);

            if (hero.startWeapons == null)
                hero.startWeapons = new List<WeaponTypeId>();

            int newSize = EditorGUILayout.IntField("Size", hero.startWeapons.Count);

            while (newSize > hero.startWeapons.Count)
                hero.startWeapons.Add(default);

            while (newSize < hero.startWeapons.Count)
                hero.startWeapons.RemoveAt(hero.startWeapons.Count - 1);

            for (int i = 0; i < hero.startWeapons.Count; i++)
            {
                hero.startWeapons[i] =
                    (WeaponTypeId)EditorGUILayout.EnumPopup($"Element {i}", hero.startWeapons[i]);
            }

            if (EditorGUI.EndChangeCheck())
            {
                EditorUtility.SetDirty(hero);
            }
        }

        // ================= ENEMY =================

        private void DrawEnemy()
        {
            if (_enemies == null || _enemies.Length == 0)
            {
                EditorGUILayout.HelpBox("EnemyStaticData not found", MessageType.Warning);
                return;
            }

            string[] names = _enemies.Select(e => e.enemyTypeId.ToString()).ToArray();
            _selectedEnemy = EditorGUILayout.Popup("Enemy", _selectedEnemy, names);

            var enemy = _enemies[_selectedEnemy];

            EditorGUI.BeginChangeCheck();

            GUILayout.Label("ENEMY SETTINGS", EditorStyles.boldLabel);

            enemy.health = EditorGUILayout.IntField("Health", enemy.health);
            enemy.damage = EditorGUILayout.IntField("Damage", enemy.damage);
            enemy.moveSpeed = EditorGUILayout.FloatField("Move Speed", enemy.moveSpeed);
            enemy.cooldown = EditorGUILayout.FloatField("Attack Cooldown", enemy.cooldown);
            enemy.radius = EditorGUILayout.FloatField("Attack Radius", enemy.radius);
            enemy.xpReward = EditorGUILayout.IntField("XP Reward", enemy.xpReward);
            enemy.balanceReward = EditorGUILayout.IntField("Gold Reward", enemy.balanceReward);

            if (EditorGUI.EndChangeCheck())
            {
                EditorUtility.SetDirty(enemy);
            }
        }

        // ================= WEAPON =================

        private void DrawWeapon()
        {
            if (_weapons == null || _weapons.Length == 0)
            {
                EditorGUILayout.HelpBox("WeaponStaticData not found", MessageType.Warning);
                return;
            }

            string[] names = _weapons.Select(w => w.weaponTypeId.ToString()).ToArray();
            _selectedWeapon = EditorGUILayout.Popup("Weapon", _selectedWeapon, names);

            var weapon = _weapons[_selectedWeapon];

            EditorGUI.BeginChangeCheck();

            GUILayout.Label("GENERAL WEAPON SETTINGS", EditorStyles.boldLabel);

            weapon.damage = EditorGUILayout.IntField("Damage", weapon.damage);
            weapon.radius = EditorGUILayout.FloatField("Radius", weapon.radius);
            
            GUILayout.Label("Only Melee", EditorStyles.boldLabel);
            
            weapon.attackAngle = EditorGUILayout.FloatField("Attack angle", weapon.attackAngle);
            weapon.cooldown = EditorGUILayout.FloatField("Cooldown", weapon.cooldown);
            
            GUILayout.Label("Only Ranged", EditorStyles.boldLabel);
            
            weapon.projectileSpeed = EditorGUILayout.FloatField("Projectile speed", weapon.projectileSpeed);
            weapon.shootRate = EditorGUILayout.FloatField("Shoot rate", weapon.shootRate);
            if (EditorGUI.EndChangeCheck())
            {
                EditorUtility.SetDirty(weapon);
            }
        }

        // ================= Upgrades =================

        private void DrawUpgrade()
        {
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Create New Upgrade", GUILayout.Width(150)))
            {
                CreateNewUpgrade();
            }

            GUILayout.EndHorizontal();
            GUILayout.Space(10);

            if (_upgrades == null || _upgrades.Length == 0)
            {
                EditorGUILayout.HelpBox("UpgradeStaticData not found", MessageType.Warning);
                return;
            }

            EditorGUI.BeginChangeCheck();
            _selectedUpgradeType = (StatModifierType)EditorGUILayout.EnumPopup("Upgrade Type", _selectedUpgradeType);
            if (EditorGUI.EndChangeCheck())
            {
                _selectedUpgradeIndex = 0;
            }

            var filteredUpgrades = _upgrades.Where(u => u.modifierType == _selectedUpgradeType).ToArray();

            if (filteredUpgrades.Length == 0)
            {
                EditorGUILayout.HelpBox($"No upgrades found for type: {_selectedUpgradeType}", MessageType.Info);
                return;
            }

            string[] upgradeNames = filteredUpgrades.Select(u => u.upgradeName).ToArray();
            _selectedUpgradeIndex = EditorGUILayout.Popup("Select Upgrade", _selectedUpgradeIndex, upgradeNames);
            _selectedUpgradeIndex = Mathf.Clamp(_selectedUpgradeIndex, 0, filteredUpgrades.Length - 1);

            var upgrade = filteredUpgrades[_selectedUpgradeIndex];

            EditorGUI.BeginChangeCheck();

            GUILayout.Label("UPGRADE SETTINGS", EditorStyles.boldLabel);

            upgrade.upgradeName = EditorGUILayout.TextField("Upgrade Name", upgrade.upgradeName);
            upgrade.description = EditorGUILayout.TextField("Description", upgrade.description);
            upgrade.icon = EditorGUILayout.ObjectField("Icon", upgrade.icon, typeof(Sprite), false) as Sprite;
            upgrade.background = EditorGUILayout.ObjectField("Background", upgrade.background, typeof(Sprite), false) as Sprite;
            upgrade.value = EditorGUILayout.FloatField("Value", upgrade.value);
            if (upgrade.kind == UpgradeKind.Perk)
            {
                upgrade.rareValue = EditorGUILayout.FloatField("Rare Value", upgrade.rareValue);
                upgrade.epicValue = EditorGUILayout.FloatField("Epic Value", upgrade.epicValue);
            }
            upgrade.maxPicks = EditorGUILayout.IntField("Max Picks", upgrade.maxPicks);
            upgrade.weight = EditorGUILayout.IntField("Weight", upgrade.weight);

            if (EditorGUI.EndChangeCheck())
            {
                EditorUtility.SetDirty(upgrade);
            }
        }

        private void CreateNewUpgrade()
        {
            UpgradeStaticData newUpgrade = ScriptableObject.CreateInstance<UpgradeStaticData>();

            newUpgrade.upgradeName = "New Upgrade";
            newUpgrade.description = "Description";
            newUpgrade.modifierType = _selectedUpgradeType;
            newUpgrade.value = 1f;
            newUpgrade.weight = 1;

            string path = "Assets/Resources/StaticData/Upgrades/Upgrade_" + _selectedUpgradeType + "_" +
                          System.DateTime.Now.Ticks + ".asset";
            path = AssetDatabase.GenerateUniqueAssetPath(path);

            AssetDatabase.CreateAsset(newUpgrade, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.FocusProjectWindow();
            Selection.activeObject = newUpgrade;

            Load();

            Debug.Log($"Created new upgrade at: {path}");
        }
    }
}