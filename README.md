# Brotato-like Survivor

A 2D top-down roguelite survivor built in Unity 6. You pick a hero, choose a path across a branching map and fight hordes of monsters on procedurally dressed arenas. A run ends with the boss fight. Genre inspiration: [Brotato](https://store.steampowered.com/app/1942280/Brotato/), [Vampire Survivors](https://store.steampowered.com/app/1794680/Vampire_Survivors/), [Slay the Spire](https://store.steampowered.com/app/646570/Slay_the_Spire/) (the map).

> A pet project focused on clean architecture and data-driven game systems.

![Combat: a horde closing in on the hero](docs/screenshots/readme/combat-horde.jpg)

## Download

Windows builds are on the [Releases](../../releases/latest) page. The latest release (`v0.1.1-alpha`) is older than the current `main`. The new enemies, champions, arenas and the boss are not in it yet.

---

## The game

| | |
|---|---|
| ![Hero select](docs/screenshots/readme/heroes.jpg) | ![Level map](docs/screenshots/readme/level-map.jpg) |
| **Heroes.** Abrams (sword and shield, melee) and Talon (bow). | **Map.** A seeded 10-row branching map of Combat, Elite, Shop, Campfire and Boss nodes. |
| ![Upgrade cards](docs/screenshots/readme/upgrade-cards.jpg) | ![Brood Queen boss](docs/screenshots/readme/boss-brood-queen.jpg) |
| **Level-ups.** Pick 1 of 4 perk cards (Common, Rare or Epic), then a stat. Rerolls cost gold. | **Boss.** The Brood Queen spits acid, summons larvae and rains eggs, with a second phase. |

### A run

1. **Pick a hero** and head to the map. Every node you clear gives essence, the currency that persists between runs.
2. **Combat nodes** drop you onto an arena with rocks, decor and walls. Enemies come in packs from just off-screen, and a wave ends once you reach its kill goal. Further up the map, hordes get bigger and enemies hit harder.
3. **Collect XP orbs** to level up. Each level-up shows 4 perk cards, then 3 stats.
4. **Shop** nodes sell stat items and a second weapon. **Campfires** heal you or give a free perk.
5. **Elite** nodes add **champions**: bigger, tougher enemies with an aura (Haste, Armor or Fury) that buffs the allies around them.
6. **Boss** node: beat the Brood Queen to finish the run.

### Combat

- Weapons attack automatically. The **sword** swings in a sector; the **bow** fires arrows at the nearest enemy. Both have crits.
- You move, **sprint** (stamina; draining it to zero locks sprint until it refills) and **dash** (`Q`).
- Hit feel: hit-stop, camera shake, enemy recoil, damage numbers (white for hits, red for crits, coloured for burn, frost and heals) and pooled VFX.

### Enemies

| Enemy | Behaviour |
|---|---|
| **Rat** | Basic melee chaser |
| **Tank** | Slow, lots of HP |
| **Kamikaze** | Lights a fuse near you, shows the blast radius, then explodes. Kill it before the fuse runs out and it's a dud |
| **Bat** (Ranger) | Keeps its distance and fires sonic waves |
| **Boar** (Charger) | Wind-up with a lane telegraph, then a straight charge |
| **Scarab** (Shielded) | A front shield that turns toward you and blocks hits from that side |
| **Green parasite** (Splitter) | Splits into smaller splitlings on death |
| **Ghost** (Healer) | Stays behind its allies and heals them. Dashes away if you get close; hitting it interrupts the heal |
| **Ice parasite** (Caster) | Drops frost traps that slow you |
| **Brood Queen** (boss) | Acid spit fan, larva summons, egg barrage, phase-2 roar |

### Progression

- **Perks** (in-run upgrade cards): Multishot, Wide Swing, Vampirism, Deadly Dash, Magnet, Ignite, Frost, Death Explosion, Thorns, Berserk, Second Chance, Vengeance, Point Blank. Each card is Common, Rare or Epic.
- **Meta upgrade tree** (permanent, bought with essence): three branches, Survival, Combat and Cunning, each with a capstone that unlocks after 5 levels in its branch.

![Meta upgrade tree](docs/screenshots/readme/meta-upgrades.jpg)

---

## Architecture

**State machine** plus a small **Service Locator**, without a DI framework. All game code is in `Assets/CodeBase/`.

### Game flow

```
Bootstrap → LoadProgress → LoadoutSelect → LevelMap → LoadLevel → GameLoop
                                              ↑                      │
                                              └── Upgrade / Shop / Campfire / Pause
                                                                     ↓
                                                             Win / GameOver → Menu
```

Every scene change goes through a state (`IState` / `IPayloadedState<T>`), so `Exit` always runs: time scale is restored and screens are cleaned up.

### Services

| Service | Responsibility |
|---|---|
| `IGameFactory` / `IAssets` | Spawning everything through Addressables, arena building, enemy setup |
| `IStaticDataService` | Loading and caching ScriptableObject configs |
| `IMapService` / `ISelectedLevelService` | Seeded map generation, node selection, wave config for the picked node |
| `IUpgradeService` / `IPerkService` | Weighted perk and stat rolls, perk rarity, availability rules, per-run perk stacks |
| `IMetaProgressService` | Essence, unlocked heroes, meta upgrade tree, run bonuses (saved to `PlayerPrefs`) |
| `IProgressService` / `IPersistentProgressService` | XP and levels, in-memory run state |
| `IBalanceService` / `IShopService` | Gold, shop stock and purchases |
| `ICritDamageService` / `IHitFeelService` / `IVfxService` | Crits, hit-stop and shake, pooled VFX |
| `IAudioService` / `IMusicService` / `ISettingsService` | SFX, music tracks, saved settings |

### Key systems

- **Data-driven content.** Heroes, weapons, enemies, waves, upgrades, perks, meta upgrades, the boss, champions, arena dressing and VFX are ScriptableObjects under `Resources/StaticData`. Balancing means editing assets, not code.
- **Perks without per-perk classes.** A perk is an id with stacks. Behaviour reads `IPerkService.GetValue(PerkId)` where it happens (weapon, dash, orb, enemy death…).
- **Waves.** Packs spawn just off-screen up to an alive cap until the wave's objective is met (`IWaveObjective`, kill count for now). Enemies left far behind are moved back near the player. Difficulty scales with the map row.
- **Procedural map.** Generated from a seed, so the seed plus the completed node ids describe the whole map.
- **Arenas.** An `ArenaLayout` prefab plus `ArenaDressingGenerator`: seeded obstacle formations that never stack, walk-through decor and Y-sorted props, with the biome picked by map row. The A* graph is rescanned after the build.
- **Enemy AI.** A* Pathfinding `FollowerEntity` agents. Attacks are separate components (`IAttackWithCooldown`); status effects (burn, slow) and champion auras stack as relative multipliers.
- **Boss brain.** `BossBrain` cycles Chase → Telegraph → Attack → Recover, with all numbers in `BossStaticData`.
- **Object pooling.** Enemies, projectiles, XP orbs, damage numbers, telegraphs and VFX go through `ObjectPoolManager` and `IPoolable` (`OnSpawn` / `OnDespawn`).
- **Persistence.** Only settings and meta progress are saved (`PlayerPrefs`); each run starts fresh.

### Tests

About 100 EditMode NUnit tests in `Assets/CodeBase/Editor/Tests/` cover arena dressing and biomes, difficulty scaling, wave objectives, meta progress, champions, enemy behaviours (shield, splitter, healer, caster slow) and the sprite-sheet cutter. They use a `FakeStaticDataService` instead of `Resources`.

### Editor tooling

`BalanceWindow`, `WaveControllerWindow`, map regeneration debug, custom shop item drawers, and a sprite-sheet cutter for AI-generated art (`Tools > Art > Cut Sprite Sheet`).

---

## Tech stack

| | |
|---|---|
| **Engine** | Unity 6 (6000.3.8f1), URP 2D |
| **Language** | C# |
| **Pathfinding** | A* Pathfinding Project (`FollowerEntity`) |
| **Feedbacks** | Feel (MMFeedbacks) |
| **VFX** | Cartoon FX Remaster |
| **Input** | Unity Input System |
| **Asset loading** | Addressables |
| **UI** | uGUI + TextMeshPro, Layer Lab GUI kit |
| **Tests** | Unity Test Framework (NUnit, EditMode) |

## Project structure

```
Assets/CodeBase/
├── Infrastructure/   # GameBootstrapper, state machine, services, factory, asset loading, map generator
├── StaticData/       # ScriptableObject configs (*StaticData) and *TypeId enums
├── Data/             # Serializable progress data
├── Player/           # Movement, health, stamina, hit feedback
├── Weapon/           # Melee sector and arrows
├── Ability/          # Dash
├── Enemy/            # Attacks, shield, healer, splitter, status effects, champion auras, boss brain
├── Loot/             # XP orbs
├── Logic/            # Wave controller, spawner, object pool, arena, telegraphs
├── CameraLogic/      # Camera follow
├── UI/               # HUD, map view, loadout, upgrade cards, shop, meta upgrade tree
└── Editor/           # Editor windows, drawers, EditMode tests
```

## Running the project

1. Open the project in **Unity 6000.3.8f1**.
2. Open `Assets/Scenes/Initial.unity` and press Play; it bootstraps the game.
3. Tests: `Window > General > Test Runner > EditMode`.

Third-party assets (Feel, A* Pathfinding Project, Cartoon FX, Layer Lab, Fantasy Monsters) are paid Asset Store packages. They are in the repo for convenience and keep their own licenses.

---

## What I learned building this

- Building a Unity project around a state machine, services and a factory instead of scene-wired singletons
- Addressables loading and releasing handles between levels
- Object pooling with explicit state reset for hundreds of enemies, projectiles and effects
- Data-driven design: new content usually means a new asset, not new code
- Deterministic procedural generation (map and arena dressing) with test coverage
- Enemy AI on top of A* `FollowerEntity`, and the gotchas of driving it by script
- Game feel: telegraphs, hit-stop, recoil, damage numbers, card animations
- Balancing through playtest rounds and iteration
