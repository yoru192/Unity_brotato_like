using System.Collections.Generic;
using System.Threading.Tasks;
using CodeBase.Ability;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Logic;
using CodeBase.Logic.Arena;
using CodeBase.StaticData.Arena;
using CodeBase.StaticData;
using CodeBase.StaticData.Enemy;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.Weapon;
using CodeBase.UI;
using UnityEngine;

namespace CodeBase.Infrastructure.Factory
{
    public interface IGameFactory : IService
    {
        List<ISavedProgressReader> ProgressReaders { get; }
        List<ISavedProgress> ProgressWriters { get; }
        WaveController WaveController { get; }
        /// <summary>The spawner of the current level; null (destroyed) outside a combat scene.</summary>
        EnemySpawner EnemySpawner { get; }
        PauseInputHandler PauseInputHandler { get; }
        AbilityController AbilityController { get; }
        /// <summary>The HUD of the current level; null (destroyed) outside a combat scene.</summary>
        HudUI Hud { get; }
        GameObject PlayerGameObject { get; set; }
        Task WarmUp();
        void Cleanup();
        /// <summary>Creates the arena layout and places its obstacles deterministically for <paramref name="seed"/>;
        /// <paramref name="biome"/> (may be null) overrides the layout's own dressing, ground tint and light.</summary>
        Task<ArenaLayout> CreateArena(string address, int seed, ArenaBiomeStaticData biome);

        /// <summary>Attaches the biome's ambient particle effects to <paramref name="follow"/> (the camera).</summary>
        Task CreateAmbientEffects(ArenaBiomeStaticData biome, Transform follow);
        Task<GameObject> CreatePlayer(Vector3 at, HeroTypeId heroType);
        Task<GameObject> CreateEnemy(EnemyTypeId enemyId, Vector2 position);

        /// <summary>
        /// Turns a freshly created enemy into a champion with a random aura. False (and nothing changes) if the type
        /// cannot be a champion (bosses, excluded types) or the champion data is missing.
        /// </summary>
        bool MakeChampion(GameObject enemy, EnemyTypeId enemyId);
        Task<GameObject> CreateSpawner(List<Vector2> spawnPositions);
        Task<GameObject> CreateHud();
        Task<GameObject> CreateGameOverScreen();
        Task<GameObject> CreateWinScreen();
        Task<GameObject> CreatePauseScreen();
        Task<GameObject> CreateUpgradeScreen();
        Task<GameObject> CreateShopScreen();
        Task<GameObject> CreateMutationRewardScreen();
        Task<GameObject> CreateEventScreen();
        Task<GameObject> CreateCampfireScreen();
        Task EquipWeapon(WeaponTypeId weaponId);
    }
}