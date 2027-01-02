using System.Collections.Generic;
using System.Threading.Tasks;
using Duskward;
using CodeBase.Ability;
using CodeBase.Ability.Concrete;
using CodeBase.Enemy;
using CodeBase.Loot;
using CodeBase.Infrastructure.AssetManagement;
using CodeBase.Infrastructure.Map;
using CodeBase.Infrastructure.Services.Audio;
using CodeBase.Infrastructure.Services.Balance;
using CodeBase.Infrastructure.Services.Buff;
using CodeBase.Infrastructure.Services.CritDamage;
using CodeBase.Infrastructure.Services.Perk;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.ProgressService;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.Infrastructure.Services.RunLogging;
using CodeBase.Infrastructure.Services.SelectedLevel;
using CodeBase.Infrastructure.Services.ShopService;
using CodeBase.Infrastructure.Services.Upgrade;
using CodeBase.Infrastructure.Services.Vfx;
using CodeBase.Infrastructure.Services.WeaponMutation;
using CodeBase.Logic;
using CodeBase.Logic.Arena;
using CodeBase.Player;
using CodeBase.Player.Movement;
using CodeBase.StaticData;
using CodeBase.StaticData.Ability;
using CodeBase.StaticData.Arena;
using CodeBase.StaticData.Enemy;
using CodeBase.StaticData.Hero;
using CodeBase.StaticData.Weapon;
using CodeBase.UI;
using CodeBase.UI.Elements;
using CodeBase.Weapon;
using CodeBase.Weapon.ArrowWeapon;
using CodeBase.Weapon.Mutation;
using Pathfinding;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace CodeBase.Infrastructure.Factory
{
    public class GameFactory : IGameFactory
    {
        public List<ISavedProgressReader> ProgressReaders { get; } = new();
        public List<ISavedProgress> ProgressWriters { get; } = new();
        public GameObject PlayerGameObject { get; set; }
        public WaveController WaveController { get; private set; }
        public EnemySpawner EnemySpawner { get; private set; }
        public PauseInputHandler PauseInputHandler { get; private set; }
        
        public AbilityController AbilityController { get; private set; }
        public HudUI Hud { get; private set; }

        private readonly DuskwardStyle _style = Resources.Load<DuskwardStyle>("StaticData/DuskwardStyle");
        private ForestScenery _forest;
        private readonly IAssets _assets;
        private readonly IStaticDataService _staticData;
        private readonly IProgressService _progress;
        private readonly IPersistentProgressService _persistentProgress;
        private readonly IUpgradeService _upgradeService;
        private readonly IBalanceService _balanceService;
        private readonly IShopService _shopService;
        private readonly IBuffService _buffService;
        private readonly ISelectedLevelService _selectedLevel;
        private readonly ICritDamageService _critDamageService;
        private readonly IAudioService _audioService;
        private readonly IPerkService _perkService;
        private readonly IVfxService _vfxService;
        private readonly IWeaponMutationService _weaponMutations;
        private readonly IRelicService _relics;

        public GameFactory(IAssets assets,
            IStaticDataService staticData,
            IBalanceService balanceService,
            IProgressService progress,
            IPersistentProgressService progressService,
            IUpgradeService upgradeService,
            IShopService shopService,
            IBuffService buffService,
            ISelectedLevelService selectedLevel,
            ICritDamageService critDamageService,
            IAudioService audioService,
            IPerkService perkService,
            IVfxService vfxService,
            IWeaponMutationService weaponMutations,
            IRelicService relics)
        {
            _relics = relics;
            _weaponMutations = weaponMutations;
            _perkService = perkService;
            _vfxService = vfxService;
            _assets = assets;
            _staticData = staticData;
            _balanceService = balanceService;
            _progress = progress;
            _persistentProgress = progressService;
            _upgradeService = upgradeService;
            _shopService = shopService;
            _buffService = buffService;
            _selectedLevel = selectedLevel;
            _critDamageService = critDamageService;
            _audioService = audioService;
        }

        public async Task WarmUp()
        {
        }


        public async Task<ArenaLayout> CreateArena(string address, int seed, ArenaBiomeStaticData biome)
        {
            GameObject arenaObject = await InstantiateRegistered(address, Vector3.zero);
            ArenaLayout arena = arenaObject.GetComponent<ArenaLayout>();
            arena.SetBiome(biome);
            _forest = null;
            if (_style && biome && biome == _style.forest)
            {
                arena.UseCustomGround();
                _forest = arenaObject.AddComponent<ForestScenery>();
                _forest.BuildCombat(_style, arena, seed);
            }
            else
                await PlaceObstacles(arena, seed);
            return arena;
        }

        // How far outside the playable edge a border piece can be and still get fog.
        private const float EdgeFogBand = 3f;

        public async Task CreateAmbientEffects(ArenaBiomeStaticData biome, Transform follow)
        {
            if (_forest || biome == null || biome.ambientEffects == null || follow == null)
                return;

            foreach (AssetReferenceGameObject effect in biome.ambientEffects)
            {
                if (effect == null || !effect.RuntimeKeyIsValid())
                    continue;

                GameObject prefab = await _assets.Load<GameObject>(effect);
                if (follow == null)
                    return;
                // The emitter moves with the camera; its particles live in world space, so they stay put on screen
                // scroll. z = 0 puts them on the gameplay plane in front of the camera.
                GameObject instance = Object.Instantiate(prefab, follow);
                instance.transform.position = new Vector3(follow.position.x, follow.position.y, 0f);
            }
        }

        private async Task PlaceObstacles(ArenaLayout arena, int seed)
        {
            ArenaDressingStaticData dressing = arena.Dressing;
            if (dressing == null)
                return;

            List<ObstaclePlacement> obstacles =
                ArenaDressingGenerator.Generate(dressing, arena.Bounds, arena.HeroPosition, seed, arena.Shape);
            List<ObstaclePlacement> border = ArenaDressingGenerator.GenerateBorder(dressing, arena.Bounds, seed, arena.Shape);
            // Decor must stay off the border wall too.
            var solid = new List<ObstaclePlacement>(obstacles);
            solid.AddRange(border);
            List<ObstaclePlacement> decor =
                ArenaDressingGenerator.GenerateDecor(dressing, arena.Bounds, arena.HeroPosition, seed, solid, arena.Shape);

            var obstacleRefs = new List<AssetReferenceGameObject>(dressing.obstacles.Count);
            foreach (ArenaDressingStaticData.ObstacleEntry entry in dressing.obstacles)
                obstacleRefs.Add(entry.prefab);
            var borderRefs = new List<AssetReferenceGameObject>(dressing.border.Count);
            foreach (ArenaDressingStaticData.BorderEntry entry in dressing.border)
                borderRefs.Add(entry.prefab);
            var decorRefs = new List<AssetReferenceGameObject>(dressing.decor.Count);
            foreach (ArenaDressingStaticData.DecorEntry entry in dressing.decor)
                decorRefs.Add(entry.prefab);

            await SpawnDressing(obstacles, obstacleRefs, arena.ObstaclesRoot);
            await SpawnDressing(border, borderRefs, arena.ObstaclesRoot);
            await SpawnDressing(decor, decorRefs, arena.ObstaclesRoot);
            await PlaceLandmarks(dressing, arena);
            await PlaceEdgeFog(arena, border, seed);
        }

        private async Task PlaceLandmarks(ArenaDressingStaticData dressing, ArenaLayout arena)
        {
            foreach (ArenaDressingStaticData.LandmarkEntry landmark in dressing.landmarks)
            {
                GameObject prefab = await _assets.Load<GameObject>(landmark.prefab);
                if (arena == null)
                    return;
                Object.Instantiate(prefab, arena.Bounds.center + landmark.position, Quaternion.identity,
                    arena.ObstaclesRoot);
            }
        }

        /// <summary>Soft clouds over the border wall, every edgeFogSpacing units along it (only the pieces at the
        /// playable edge, not the filler rings in the corners of an elliptical arena).</summary>
        private async Task PlaceEdgeFog(ArenaLayout arena, List<ObstaclePlacement> border, int seed)
        {
            ArenaBiomeStaticData biome = arena.Biome;
            if (biome == null || biome.edgeFog == null || !biome.edgeFog.RuntimeKeyIsValid() || border.Count == 0)
                return;

            GameObject prefab = await _assets.Load<GameObject>(biome.edgeFog);
            if (arena == null)
                return;

            var random = new System.Random(unchecked(seed * 13 + 5));
            float minSqr = biome.edgeFogSpacing * biome.edgeFogSpacing;
            var placed = new List<Vector2>();
            foreach (ObstaclePlacement piece in border)
            {
                if (!arena.Shape.Contains(arena.Bounds, piece.Position, -EdgeFogBand))
                    continue;
                bool tooClose = false;
                foreach (Vector2 other in placed)
                    if ((other - piece.Position).sqrMagnitude < minSqr)
                    {
                        tooClose = true;
                        break;
                    }
                if (tooClose)
                    continue;

                placed.Add(piece.Position);
                GameObject fog = Object.Instantiate(prefab, piece.Position, Quaternion.identity, arena.ObstaclesRoot);
                float scale = 1.2f + (float)random.NextDouble() * 0.6f;
                fog.transform.localScale = new Vector3(random.Next(2) == 0 ? scale : -scale, scale, 1f);
                foreach (SpriteRenderer sprite in fog.GetComponentsInChildren<SpriteRenderer>())
                    sprite.color = biome.edgeFogColor;
            }
        }

        private async Task SpawnDressing(List<ObstaclePlacement> placements, List<AssetReferenceGameObject> prefabRefs,
            Transform parent)
        {
            var prefabs = new GameObject[prefabRefs.Count];
            foreach (ObstaclePlacement placement in placements)
            {
                if (prefabs[placement.EntryIndex] == null)
                    prefabs[placement.EntryIndex] = await _assets.Load<GameObject>(prefabRefs[placement.EntryIndex]);

                GameObject instance = Object.Instantiate(prefabs[placement.EntryIndex], placement.Position,
                    Quaternion.identity, parent);
                if (placement.FlipX)
                {
                    Vector3 scale = instance.transform.localScale;
                    instance.transform.localScale = new Vector3(-scale.x, scale.y, scale.z);
                }
            }
        }

        public async Task<GameObject> CreatePlayer(Vector3 at, HeroTypeId heroType)
        {
            PlayerGameObject = await InstantiateRegistered(AssetsAddress.PlayerPath, at);
            
            HeroStaticData   heroData   = _staticData.ForHero(heroType);
            // Before the parts that ask it: health, movement, weapons.
            HeroRelics relics = PlayerGameObject.AddComponent<HeroRelics>();
            relics.Construct(this);
            PlayerGameObject.GetComponent<PlayerMovement>().Construct(heroData);
            PlayerGameObject.GetComponent<PlayerStamina>()
                .Construct(_persistentProgress, _upgradeService, heroData);
            PlayerGameObject.GetComponent<PlayerHealth>().Construct(heroData, _persistentProgress);
            if (!PlayerGameObject.TryGetComponent<PlayerHitFeedback>(out _))
                PlayerGameObject.AddComponent<PlayerHitFeedback>();
            PlayerGameObject.AddComponent<HealthRegen>().Construct(heroData, _persistentProgress);
            // Before the weapons: they look for it when they are created.
            PlayerGameObject.AddComponent<Vengeance>();

            WeaponHolder weaponHolder = PlayerGameObject.GetComponentInChildren<WeaponHolder>();
            // First run uses the hero's starter weapons; later runs re-equip everything owned
            // (starters + anything bought at a shop node), which CreateAndEquipWeapon persists.
            List<WeaponTypeId> ownedWeapons = _persistentProgress.Progress.playerState.OwnedWeapons;
            List<WeaponTypeId> weaponsToEquip = ownedWeapons.Count > 0
                ? new List<WeaponTypeId>(ownedWeapons)
                : new List<WeaponTypeId>(heroData.startWeapons);
            foreach (WeaponTypeId weaponId in weaponsToEquip)
                await CreateAndEquipWeapon(weaponHolder, weaponId);

            if (_forest) _forest.Follow(PlayerGameObject.transform);
            if (_style)
                PlayerGameObject.AddComponent<DuskwardActor>()
                    .Attach(_style, heroType == HeroTypeId.Archer ? DuskwardSkin.Talon : DuskwardSkin.Abrams);

            AbilityController abilityController = PlayerGameObject.AddComponent<AbilityController>();
            PlayerAbilityInput abilityInput = PlayerGameObject.AddComponent<PlayerAbilityInput>();
            AbilityController = abilityController;
            
            Rigidbody2D playerRb = PlayerGameObject.GetComponent<Rigidbody2D>();
            PlayerMovement playerMovement = PlayerGameObject.GetComponent<PlayerMovement>();

            DashAbilityData dashData = _staticData.ForAbility(AbilityTypeId.Dash) as DashAbilityData;
            if (dashData != null)
            {
                DashAbility dashAbility = new DashAbility(
                    PlayerGameObject.transform,
                    playerRb,
                    playerMovement,
                    dashData,
                    _audioService,
                    _perkService,
                    _vfxService);
                abilityController.AddAbility(dashAbility);
                relics.Attach(dashAbility);
            }

            abilityInput.Construct(abilityController);
            PlayerGameObject.AddComponent<RunProbe>().Construct(RunLog.Current, this, abilityController);
            return PlayerGameObject;
        }

        private async Task CreateAndEquipWeapon(WeaponHolder holder, WeaponTypeId weaponId)
        {
            WeaponStaticData data = _staticData.ForWeapon(weaponId);
            GameObject prefab = await _assets.Load<GameObject>(data.prefabReference);
            GameObject weaponGo = Object.Instantiate(prefab, holder.transform);

            RegisterProgressWatchers(weaponGo);

            switch (weaponId)
            {
                case WeaponTypeId.Melee:
                    weaponGo.GetComponent<MeleeWeapon>()
                        .Construct(data.damage, data.cooldown, data.radius, data.attackAngle, data.critChance, data.critRate, _critDamageService);
                    break;

                case WeaponTypeId.Arrow:
                    ArrowAttack arrowAttack = weaponGo.GetComponent<ArrowAttack>();
                    arrowAttack.Construct(data.damage, data.shootRate, data.projectileSpeed, data.radius, data.critChance, data.critRate, _critDamageService);
                    break;
            }

            foreach (ISavedProgressReader reader in weaponGo.GetComponentsInChildren<ISavedProgressReader>())
                reader.LoadProgress(_persistentProgress.Progress);

            AttachMutation(weaponId, weaponGo);

            holder.AddWeapon(weaponId, weaponGo.GetComponent<WeaponBase>());

            var ownedWeapons = _persistentProgress.Progress.playerState.OwnedWeapons;
            if (!ownedWeapons.Contains(weaponId))
                ownedWeapons.Add(weaponId);
        }

        private void AttachMutation(WeaponTypeId weaponId, GameObject weapon)
        {
            if (!_weaponMutations.TryGet(weaponId, out WeaponMutationStaticData mutation, out int level)) return;

            WeaponMutationLevel numbers = RelicRules.SoftenPenalty(mutation.ForLevel(level), _relics);
            switch (mutation.id)
            {
                case WeaponMutationId.FireDragon:
                    weapon.AddComponent<FireDragonMutation>().Construct(numbers, mutation.effectPrefab);
                    break;
                case WeaponMutationId.Ricochet:
                    weapon.AddComponent<RicochetMutation>().Construct(numbers);
                    break;
                case WeaponMutationId.Whirlwind:
                    weapon.AddComponent<WhirlwindMutation>().Construct(numbers, mutation.effectPrefab);
                    break;
                case WeaponMutationId.ArrowRain:
                    weapon.AddComponent<ArrowRainMutation>().Construct(numbers, mutation.effectPrefab);
                    break;
            }
        }

        public async Task EquipWeapon(WeaponTypeId weaponId)
        {
            WeaponHolder holder = PlayerGameObject.GetComponentInChildren<WeaponHolder>();
            await CreateAndEquipWeapon(holder, weaponId);
        }

        public async Task<GameObject> CreateHud()
        {
            WeaponStaticData meleeWeaponData = _staticData.ForWeapon(WeaponTypeId.Melee);
            GameObject hud = await InstantiateRegistered(AssetsAddress.HudPath);
            PauseInputHandler = hud.AddComponent<PauseInputHandler>();
            HudUI hudUI = hud.GetComponent<HudUI>();
            Hud = hudUI;
            hudUI.Construct(
                _balanceService,
                _progress,
                _persistentProgress,
                PlayerGameObject.GetComponent<PlayerStamina>(),
                PlayerGameObject.GetComponent<PlayerHealth>(),
                meleeWeaponData,
                _upgradeService,
                _buffService,
                AbilityController
            );

            if (WaveController != null)
                hudUI.SetWaveController(WaveController);

            return hud;
        }

        public async Task<GameObject> CreateUpgradeScreen()
        {
            return await InstantiateRegistered(AssetsAddress.UpgradeScreenPath);
        }

        public async Task<GameObject> CreateShopScreen()
        {
            return await InstantiateRegistered(AssetsAddress.ShopScreenPath);
        }

        public async Task<GameObject> CreateRewardScreen()
        {
            return await InstantiateRegistered(AssetsAddress.RewardScreenPath);
        }

        public async Task<GameObject> CreateEventScreen()
        {
            return await InstantiateRegistered(AssetsAddress.EventScreenPath);
        }

        public async Task<GameObject> CreateCampfireScreen()
        {
            return await InstantiateRegistered(AssetsAddress.CampfireScreenPath);
        }

        public async Task<GameObject> CreateGameOverScreen()
        {
            return await InstantiateRegistered(AssetsAddress.GameOverScreenPath);
        }

        public async Task<GameObject> CreateWinScreen()
        {
            return await InstantiateRegistered(AssetsAddress.WinScreenPath);
        }

        public async Task<GameObject> CreatePauseScreen()
        {
            return await InstantiateRegistered(AssetsAddress.PauseScreenPath);
        }

        public async Task<GameObject> CreateEnemy(EnemyTypeId enemyId, Vector2 position)
        {
            EnemyStaticData enemyData = _staticData.ForEnemy(enemyId);
            GameObject prefab = await _assets.Load<GameObject>(enemyData.prefabReference);
            XpOrbSet xpOrbSet = await LoadXpOrbSet();

            bool isFirstSpawn = !ObjectPoolManager.HasPool(prefab);

            GameObject enemy = ObjectPoolManager.SpawnObject(
                prefab,
                position,
                Quaternion.identity,
                ObjectPoolManager.PoolType.Enemy
            );

            if (isFirstSpawn || !enemy.GetComponent<EnemyDeath>().IsConstructed)
            {
                SetupEnemy(enemy, enemyData, xpOrbSet);
            }
            
            // Deeper map rows have tougher enemies; bosses are tuned by hand.
            float healthMultiplier = enemy.GetComponent<BossBrain>() != null ? 1f : CurrentDifficulty().EnemyHealth;
            if (_selectedLevel.SelectedNode?.Type == NodeType.Elite)
                healthMultiplier *= RelicRules.EliteHealth(_relics);
            IHealth health = enemy.GetComponent<IHealth>();
            health.Current = enemyData.health * healthMultiplier;
            health.Max = enemyData.health * healthMultiplier;

            enemy.GetComponent<AIDestinationSetter>().target = PlayerGameObject.transform;
            
            foreach (var poolable in enemy.GetComponentsInChildren<IPoolable>())
                poolable.OnSpawn();

            return enemy;
        }

        private MapDifficulty CurrentDifficulty() =>
            MapDifficulty.For(_selectedLevel.SelectedNode, _staticData.GetMapSettings());

        public bool MakeChampion(GameObject enemy, EnemyTypeId enemyId)
        {
            ChampionStaticData data = _staticData.GetChampion();
            if (data == null || enemy == null || !data.Allows(enemyId) || enemy.GetComponent<BossBrain>() != null)
                return false;

            if (!enemy.TryGetComponent(out ChampionAura aura))
                aura = enemy.AddComponent<ChampionAura>();
            aura.Activate(ChampionAura.RandomKind(), data);
            return true;
        }

        private async Task<XpOrbSet> LoadXpOrbSet()
        {
            GameObject large = await _assets.Load<GameObject>(AssetsAddress.XpOrbLargePath);
            GameObject medium = await _assets.Load<GameObject>(AssetsAddress.XpOrbMediumPath);
            GameObject small = await _assets.Load<GameObject>(AssetsAddress.XpOrbSmallPath);
            return new XpOrbSet(large.GetComponent<XpOrb>(), medium.GetComponent<XpOrb>(), small.GetComponent<XpOrb>());
        }

        private void SetupEnemy(GameObject enemy, EnemyStaticData enemyData, XpOrbSet xpOrbSet)
        {
            RegisterProgressWatchers(enemy);

            // Before the attacks' Construct: they cache it for the champion Fury aura.
            if (!enemy.TryGetComponent<EnemyAuraBuffs>(out _))
                enemy.AddComponent<EnemyAuraBuffs>();

            if (enemy.TryGetComponent<EnemyKamikadzeAttack>(out var kamikadze))
                kamikadze.Construct(PlayerGameObject.transform, enemyData.damage, enemyData.radius,
                    enemyData.fuseTriggerRange, enemyData.fuseDuration, enemyData.fuseColor, enemyData.enemyTypeId);

            if (enemy.TryGetComponent<EnemyAttack>(out var attack))
                attack.Construct(PlayerGameObject.transform, enemyData.cooldown, enemyData.radius, enemyData.damage,
                    enemyData.enemyTypeId);

            if (enemy.TryGetComponent<EnemyChargerAttack>(out var charger))
                charger.Construct(PlayerGameObject.transform, enemyData);

            if (enemy.TryGetComponent<EnemyShield>(out var shield))
                shield.Construct(PlayerGameObject.transform, enemyData);

            if (enemy.TryGetComponent<EnemySplitOnDeath>(out var splitter))
                splitter.Construct(this, enemyData);

            if (enemy.TryGetComponent<EnemyHealer>(out var healer))
                healer.Construct(PlayerGameObject.transform, enemyData);

            if (enemy.TryGetComponent<EnemyCasterAttack>(out var caster))
                caster.Construct(PlayerGameObject.transform, enemyData);

            if (enemy.TryGetComponent<EnemyRangerAttack>(out var ranger))
                ranger.Construct(enemyData.damage, enemyData.cooldown, enemyData.projectileSpeed, enemyData.radius,
                    enemyData.enemyTypeId);

            if (enemy.TryGetComponent<BossBrain>(out var boss))
                boss.Construct(_staticData.ForBoss(enemyData.enemyTypeId), PlayerGameObject.transform);

            enemy.GetComponent<EnemyDeath>().Construct(_balanceService, _progress, enemyData, xpOrbSet, PlayerGameObject.transform);
            enemy.GetComponent<ActorUI>().Construct(enemy.GetComponent<IHealth>());
            enemy.GetComponentInChildren<EnemyGFX>().Construct(enemyData.spriteScale);

            if (_style && enemyData.enemyTypeId == EnemyTypeId.Base && !enemy.TryGetComponent<DuskwardActor>(out _))
                enemy.AddComponent<DuskwardActor>().Attach(_style, DuskwardSkin.Mouse, enemyData.spriteScale.y);
            else if (_style && _style.enemies != null && !enemy.GetComponentInChildren<ForestEnemyRig>())
            {
                foreach (var rig in _style.enemies)
                {
                    if (!rig || rig.kind != enemyData.enemyTypeId) continue;
                    ForestEnemyRig.Attach(enemy, rig, enemyData.spriteScale);
                    break;
                }
            }

            if (!enemy.TryGetComponent<EnemyHitFeedback>(out _))
                enemy.AddComponent<EnemyHitFeedback>();
            if (!enemy.TryGetComponent<EnemyStatusEffects>(out _))
                enemy.AddComponent<EnemyStatusEffects>();

            enemy.GetComponent<EnemyDeath>().IsConstructed = true;
        }

        public async Task<GameObject> CreateSpawner(List<Vector2> spawnPositions)
        {
            GameObject spawner = await InstantiateRegistered(AssetsAddress.SpawnerPath, Vector3.zero);
            WaveController = spawner.GetComponent<WaveController>();
            // Use the wave config of the node picked on the level map; fall back to the global
            // config when launched outside the map flow (e.g. direct play in the editor).
            WaveControllerStaticData waveConfig = _selectedLevel.SelectedWaveConfig ?? _staticData.GetWaveController();
            MapDifficulty difficulty = CurrentDifficulty();
            WaveController.Construct(waveConfig, difficulty.WaveBudget, _persistentProgress.Progress.runStats);
            if (PlayerGameObject != null && PlayerGameObject.TryGetComponent(out PlayerHealth playerHealth))
                playerHealth.IncomingDamageMultiplier = difficulty.EnemyDamage * waveConfig.heroDamageFactor;

            EnemySpawner enemySpawner = spawner.GetComponent<EnemySpawner>();
            EnemySpawner = enemySpawner;
            if (enemySpawner != null)
                enemySpawner.Construct(this, spawnPositions, PlayerGameObject.transform);

            return spawner;
        }

        public void Cleanup()
        {
            ProgressReaders.Clear();
            ProgressWriters.Clear();
        }

        public void Register(ISavedProgressReader progressReader)
        {
            if (progressReader is ISavedProgress progressWriter)
                ProgressWriters.Add(progressWriter);
            ProgressReaders.Add(progressReader);
        }

        private void RegisterProgressWatchers(GameObject gameObject)
        {
            foreach (ISavedProgressReader reader in gameObject.GetComponentsInChildren<ISavedProgressReader>())
                Register(reader);
        }

        private GameObject InstantiateRegisteredAsync(GameObject prefab, Vector3 position)
        {
            GameObject go = Object.Instantiate(prefab, position, Quaternion.identity);
            RegisterProgressWatchers(go);
            return go;
        }

        private GameObject InstantiateRegisteredAsync(GameObject prefab)
        {
            GameObject go = Object.Instantiate(prefab);
            RegisterProgressWatchers(go);
            return go;
        }

        private async Task<GameObject> InstantiateRegistered(string prefabPath, Vector3 position)
        {
            GameObject go = await _assets.Instantiate(prefabPath, position);
            RegisterProgressWatchers(go);
            return go;
        }

        private async Task<GameObject> InstantiateRegistered(string prefabPath)
        {
            GameObject go = await _assets.Instantiate(prefabPath);
            RegisterProgressWatchers(go);
            return go;
        }
    }
}
