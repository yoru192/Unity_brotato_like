# Gameplay backlog

Boss work and battlefield ideas, collected on 2026-11-23. Tick items off or delete them as they are done.

## Session handoff (2027-01-01) — start here

Branch `feat/easy-scenario`, committed locally and not pushed. It holds everything after `a5d2cf35`: the run log, the Slay the Spire 2 sized map, `?` events, treasure, and 25 relics with all their sources. Details, decisions and per-step notes: [map-relics-plan.md](map-relics-plan.md); the relic list: [relics-draft.md](relics-draft.md).

**Next steps**
1. The 7 relics that need new mechanics: Storm Bell, Twin Moon, Blood Chalice, Shadow Cloak, Grave Lantern, Gravedigger's Spade (campfire Dig), Knight's Signet (third answer of the Wounded Knight event).
2. Art by Astra: relic icons, a coloured chest, event pictures (list in `ui-design-backlog.md`).
3. Older next steps are in the 2026-12-24 handoff below.

**Not checked yet** (everything was played by scripts only)
- A full run by hand with the new map, events and relics, for both heroes.
- The elite reward after a real elite win: the script opened the screen itself.
- Relics in a real horde: Frozen Tear's slow radius (4), Executioner's Coin with the awakened weapon forms, Moon Crest's block being noticeable.
- Forge Token with each of the four transformations; only Whirlwind was measured.
- Run log: a build, closing the window in the middle of a run, `Compare run logs` on real files.

**Balance (the user's own work):** relic numbers and prices, event prices, difficulty of the last map rows, essence of a longer run. All are first guesses; the label is `v0.4 реліквії`.

Left uncommitted on purpose: `art-drafts/`, two JMO Cartoon FX prefabs, the ProBuilder `Settings.json`.

## Session handoff (2026-12-24)

All work up to Whirlwind and Arrow Rain (`a5d2cf35`) is on GitHub, branch `main` (pushed 2026-12-24). Later pushes only when the user asks.

Left uncommitted in the working tree:
- `art-drafts/`: untracked on purpose, Astra's (Codex/GPT) drafts, art only. They exist only on the user's computer, no backup.
- `PlayerProjectile.prefab`, `EnemyRangerProjectile.prefab`: Unity wrote the default of the Ricochet field `_bounceArcFactor` (0.35) into them. Harmless, can be committed.
- JMO Cartoon FX prefabs and the ProBuilder `Settings.json`: re-saved by Unity, never commit.

### Done 2026-12-24
- **Talon in the Duskward style** (variant 2, confirmed by the user): `Assets/DuskwardArt/Talon` (sheet cut by `parts.md`, prefab, Idle / Run / Slash clips, portrait on the hero select screen).
  - `DuskwardActor.Attach` takes a `DuskwardSkin`; `ArcherRig` on the prefab fills the `BowRig` for `BowPose`. Pull length, string and arrow settings are now part of `BowRig`.
  - Arrows leave from the string (`ProjectileLauncher.Muzzle`), because the old hidden hand is behind the new art. `PlayerProjectile` uses Talon's arrow.
  - If he ever gets a sword (weapons are no longer sold), it appears in the drawing hand only for the swing (Abrams' blade).
  - The old HeroEditor look (`HeroAppearance`, `HeroLook`, `HeroStaticData.look`) is deleted.
  - Checked in the arena: four directions, target behind, shooting while running, 0.3 s cooldown with MultiShot, sword swing.

- **Weapons are no longer sold** (user's decision): the Sword and Bow shop items are deleted, the multi-weapon code stays.
- **Enemies faced away from the player**: the rat, tank, bomb and bat prefabs turn the old art by Y 180 and the puppets inherited it; `ForestEnemyRig` / `DuskwardActor` now cancel it. Standing enemies turn to their target (`EnemyGFX`), the caster always looks at the player.

### UI redraw by Astra (all 5 stages are in the game)
- Brief: `docs/ui-art-brief.md` (4 stages). Concept done, the user picked **variant A "Lantern"** (2026-12-24). Stage 4 (backgrounds) is in the game: `Assets/DuskwardArt/UI/Backgrounds`, used by Shop, Campfire and Heroes.
- Stage 2 (frames) is in the game: `Assets/DuskwardArt/UI/Frames.png`, on every screen (see "Style reference" in `ui-design-backlog.md`).
- Stage 3 (icons) is in the game: `Assets/DuskwardArt/UI/IconsUI.png`, `IconsMap.png`, `IconsUpgrades.png`.
- Stage 5 is in the game: menu, loading and map backgrounds (`Assets/DuskwardArt/UI/Backgrounds`), `Banners.png` (Win / Game Over), `LoadingMoon.png` (rotated by `UISpin`), `IconsWeapons.png` (weapon transformations).

### Brood Queen's lair (in the game, 2026-12-24)
- Art: `Assets/DuskwardArt/Lair` (brief: `docs/lair-art-brief.md`). Prefabs `Resources_moved/Arena/Props/Lair_*` (Addressables `Arena_Lair_*`), used by `ArenaDressing_BossLair`. The hive biome keeps the old `Hive_*` props.
- The ground is overridden in `Arena_Boss` (Patches layer off, no tints). Lair ground and props are unlit like the forest, so `ambientColor` only affects orbs and projectiles.
- **Landmarks:** `ArenaDressingStaticData.landmarks` places a big prop at a fixed spot (the nest at the top wall). Obstacles keep `minPassage` from its `footprint`, decor stays off it. The footprint must match the prefab collider and reach the wall, so nothing gets stuck behind it.
- Checked: 40 seeds without closed pockets, spit / larvae / egg circles readable. The fight was not played to the end.

### Hero level growth (2026-12-24, extended 2026-12-29, not checked in Unity yet)
- Every hero has two own stats that improve with the level, on top of the cards: Talon **Accuracy** (miss chance cut), Abrams **Armor** (less damage taken), both **Damage**. Data: `HeroStaticData.growths` (`stat`, `displayName`, `icon`, `perLevel`, `max`, `everyLevels`, `isPercent`). The rest of the level-up is in `game-context.md`, "Ріст героя".
- `IHeroGrowthService.GetValue(HeroGrowthStat)` derives the value from the level; it is read in `ArrowAttack.MissChance`, `PlayerHealth.Incoming` and `AttackDamage` of the weapons. Shown on hero select, the level-up screen and the pause panel.
- **New hero:** fill `growths` in its asset (`HeroGrowthTests` fails without it). A new kind of stat: add a value to the END of `HeroGrowthStat` and read it where the behaviour happens.

### After Astra's design review (2026-12-24)
- Report: `art-drafts/review/report.md` (untracked). Done from it: the result screens, the shop heal, the pause panel.
- **Result screens:** `RunStats` (in `PlayerProgress`, filled by `WaveController` and `PlayerHealth`) → `RunReport` → `RunReportView`: kills and fight time, after a death also the wave, its progress and "Slain by". Damage from an enemy must go through `PlayerHealth.TakeDamage(damage, attackerType)`; projectiles carry `Attacker`. New enemy: fill `EnemyStaticData.displayName` (`RunReportTests` fails without it).
- **Shop:** a heal shows what it restores now and cannot be bought at full health (`IShopService.TryGetHeal` / `IsUseful`).
- **Pause:** stats only for owned weapons, plus transformations and perks with pick counts (`BuildEntry.Collect`).
- **Balance ideas from the review (the user will balance the game personally, do not change numbers):** first level at 15 XP instead of 50, 0.2 s of protection between projectile hits, at most one health card per level-up, heal price 30 → 15.

### HUD polish (2026-12-24)
- The HUD is in the Duskward style. Boss bar has a frame and a crimson fill; the dash cooldown stays inside its button; below 30% health the HP bar and heart pulse (`HudUI._lowHealthFraction`).
- Enemy HP bars show only on wounded enemies (`HpBar.IsVisible`). It toggles the images, not the object: the Brood Queen's prefab keeps its world bar object switched off.
- The circle above enemies (`CooldownIndicator`, attack ready) is for the developer: Settings → "Attack Indicators" (`SettingsData.cooldownIndicators`, on by default). The user will remove it later.
- Decided: no HUD icon for the hero's slow, the particles are enough.

### Next steps
1. Other biomes in the Duskward style.
2. Own icons for Whirlwind, Arrow Rain and the three deals (list in `ui-design-backlog.md`).
3. Own sounds for the transformations. Astra's synthesized sounds were rejected, so another source is needed.
4. Shop ideas for later: swap a perk, paid reroll (see "Shop: built").

### Not checked yet
- Hero dash next to the forest mini-locations; XP orbs visibility under foliage.
- **A full run by hand** with the new shop, deals and transformations.
- **The elite reward after a real elite victory**: the screen was only opened by a script that ended the run.
- Whirlwind and Arrow Rain together with Ignite, Frost and Vampirism, on a moving hero, against the Brood Queen, and the frame time with a full horde. Only short fights with a standing hero were played (both steps, plus Multishot and Wide Swing).
- **Readability:** awakened forms hit many enemies several times a second, so damage numbers pile up over the group (seen on screenshots). Decide after a real run whether to merge or thin them out.

### Postponed by the user
- **Balance and first-minute pacing**: the user will do it personally, do not touch.

### Done 2026-12-23
- Bow shot: `BowPose` (visual only) reads `ArrowAttack.DrawProgress` / `AimDirection` / `Shot`; the draw happens at the end of the cooldown, so the fire rate is unchanged (1.50 s measured). The body turns to a target behind only when there is no sword in hand.
- Arrows: a pooled trail no longer starts at the previous hit, and the first frame already faces the target (`ProjectileVisual.Initialize`; also used by the enemy spit).
- Duskward look for the Brood Queen, larva, scarab and splitters; HP bars fit the new art; tall trees fade over enemies; hero stats moved to the pause screen; no blue flash on start.
- Removed Feel's HDRP default volume and profile (12 missing script warnings per start). They come back if Feel is re-imported: delete them again, the project is URP.

## Playtest feedback (2026-11-29)

From the user's first hand-played run on `feat/arena-layout`. None of it is started yet. UI items are also listed in `docs/ui-design-backlog.md`.

### Bugs

- ~~Upgrade screen card flip~~ (fixed 2026-11-29, `ac12f9e5`): Feel's `MMTwoSidedUI` initialised the sides inverted, so the mirrored front showed through the whole flip. `UpgradeButton.prefab` now uses `CardTwoSidedUI`.
- ~~Obstacle heaps~~ (fixed 2026-11-29): a formation member was checked only against its anchor, so it could land almost on top of another member. Big formations (10–12 members) became heaps of overlapping props. Now members keep their centres ≥ 0.5 × (r1 + r2) apart (`ArenaDressingGenerator.MinMemberDistance`, test `Formations_DoNotPileMembersOnTopOfEachOther`). Over 200 seeds the densest 24×24 cell dropped from ~40% to ~27% coverage. Side effect: formations are smaller than `clusterMinMembers..clusterMaxMembers` (avg ~6 in the forest, ~4 in the swamp), because the "overlap or keep `minPassage`" rule leaves little room once stacking is not allowed. If the arenas feel too empty, raise `clusterCount` / scatter counts rather than loosening the rule.

### Balance / feel

- ~~**Too few enemies for an arena this big.**~~ Done 2026-12-04 ("horde", the user's choice). Alive caps Easy 25 / Hard 40 / Elite 50 / Boss 25 (were 6/10/14/8); `waveValueMultiplier` 16/24/30/10; enemies come in packs (`packSizeMin..Max` 2–4 / 3–5 / 3–6 / 2–4, `packScatter` 2) from one off-screen point (`EnemySpawner.PickSpawnPosition` + `TrySpawnEnemyAt`). Easy also has Kamikaze (cost 2), Splitter (3), Tank (4). XP and gold per kill roughly halved (Base 3 XP / 2 gold, Tank 8/6, Shielded 7/4, others 5/3, Ranger 3/4, Kamikaze 4/3, Splitling 1/1). **Difficulty by map row** (`MapDifficulty`, numbers in `MapStaticData`): enemy max HP +10%/row (factory, bosses excluded), damage the hero takes +5%/row (`PlayerHealth.IncomingDamageMultiplier`, set in `CreateSpawner`), wave budget +5%/row; boss nodes are not scaled. `MapLevelLibrary` first rolls a difficulty (`WaveControllerStaticData.difficulty`: Easy / Normal / Hard) with the chances of the node's row (`difficultyByRow` of the Combat pool, since 2027-01-02), then picks any config of that difficulty. Covered by `MapDifficultyTests`. FPS in the Editor: ~85 with 14 enemies, ~57 average with 54 (one ~1 s hitch when 40 were spawned at once by the test script). Not played by the user yet: hero damage vs. the bigger crowds is the main open question.
- **Wave objective + endless spawning** (2026-12-04, the user's design, inspired by Vampire Survivors / Brotato): a wave ends when its objective is met, not when every enemy is dead. Only `KillCountObjective` exists (`Logic/Waves/IWaveObjective`, `WaveObjectiveKind` — add new kinds at the END, e.g. survive N s, kill the champion); kills = `firstWaveKills + killsPerWave × (wave − 1)`, × the row multiplier (`MapStaticData.waveBudgetPerRow`, name kept for serialization). Enemies keep coming in packs every `spawnInterval` up to an alive cap that grows from `firstWaveAliveShare × maxAlive` (wave 1) to `maxAlive` (last wave); below `minAlive` packs come ~3× faster. Types are picked with weight 1 / `cost`. Enemies alive at a wave change stay; after the last wave the leftovers vanish (`EnemySpawner.KillAll(withRewards: false)`), then `_runCompletedDelay` (15 s on the prefab) before the map. Guaranteed champions come at even kill counts inside their wave (`ChampionKillThreshold`). Boss fights: no objective, background spawning only. HUD: "Wave 1/3  Kills 7/20" in the wave panel (widened to 420 px; `HudUI._objectiveColor`). Numbers: Easy 3 waves 20+10 kills, cap 25, minAlive 8; Hard 4 waves 25+10, cap 40, minAlive 12; Elite 3 waves 30+15, cap 50, minAlive 15. Old fields `waveValueMultiplier`, `maxEnemiesPerWave`, `waveDuration` are gone. Covered by `WaveObjectiveTests`.
- **Recycling far enemies** (2026-12-04, like Vampire Survivors): `EnemySpawner` checks every 0.5 s; a tracked enemy more than `recycleMargin` (14) outside the camera view is teleported (`FollowerEntity.Teleport`) to a fresh off-screen spot. Skips enemies in a scripted move (`simulateMovement` false: Charger dash, Healer escape) and dying ones; bosses are untracked. Checked in Play Mode: after moving the hero 60 units, 13 of 15 enemies were far and all 15 were back by the view within 2 s.
- **Profile with a horde** (2026-12-04, 60 immortal enemies, Editor, profiler on): 28 ms/frame, of which EditorLoop ~13 ms (absent in a build). PlayerLoop ~14.6 ms: rendering ~3.9, scripts ~2.4 (EnemyGFX/EnemyMover/EnemyHealer ~0.3 each), **UGUI canvases ~1.7** (enemy health bars), **Animators ~3** (Director + Animators.Update), **A* (Entities SimulationSystemGroup) only ~1.4**, Physics2D ~0.8, SortingGroups ~0.3. So pathfinding is NOT the bottleneck; candidates if FPS matters: animator culling off-screen, health bars only after the first hit, then rendering.
- ~~Stamina "exhausted" state~~ (done 2026-11-29): `PlayerStamina.IsExhausted` is set when sprint drains stamina to 0 and cleared when it is full again; sprint is locked meanwhile. The HUD stamina fill uses `HudUI._staminaExhaustedColor` while exhausted. Still possible: a blink, or tuning the drain rate (`_staminaUnregenRate` 10/s is hardcoded; move it to `HeroStaticData`).

### Enemies

- ~~Kamikaze rethink~~ (done 2026-11-29): no contact or on-death blast any more. Within `EnemyStaticData.fuseTriggerRange` (1.9) it stops and lights a fuse (`fuseDuration` 1 s): a `GroundTelegraph` circle of the blast `radius` (2.5) that follows it (other enemies push it), plus a red pulse that speeds up. In a crowd it may never get that close: if it is within radius + 1 and has not got 0.15 closer for 0.5 s, it lights the fuse anyway. (The first version used 1.4, which is the body contact distance, so many kamikazes never triggered.) Then it explodes (`VfxId.DeathExplosion`, shake, `damage` if the player is inside) and returns to the pool without rewards. Killed before that, it is a dud. The same session fixed `GroundTelegraph` drawing its disc one radius to the right of the ring (the UI-kit circle sprite has its pivot on the left edge); boss egg warnings had the same offset. Still to tune by hand: fuse length vs. melee reach. Original note:
- **Rethink the Kamikaze: with only a sword it can't really be killed.** `EnemyKamikadzeAttack` explodes on contact, and melee range means contact. Options:
  - a fuse: it stops near the player, flashes (telegraph) and blows up after ~1 s, so you can step away or kill it during the fuse;
  - it doesn't explode when killed in melee, or the death explosion is smaller and delayed;
  - the dash passes through it safely, or knockback pushes it away.
  
  Also `SpawnExplosion` uses `Instantiate`/`Destroy`. Move it to `IVfxService`.
- ~~Ranger (bat) projectile~~ (done 2026-11-29): the bat fires a sonic wave instead of an arrow. `Resources/Weapons/BatSonicWave.prefab` (flies straight, `ProjectileLauncher._arcHeight` 0 on `Ranger.prefab`, no shadow) draws a quad with the custom shader `Art/Enemies/Bat/SonicWave.shader` (`Game/Enemy/SonicWave`: unlit additive crescents that run toward the flight direction; colours, ring count/width, speed, arc angle, wobble on `SonicWave.mat`). `EnemyRangerProjectile` (arrow) is still used by the Brood Queen's spit. `Ranger.asset` `projectileSpeed` 30 -> 18 so the wave is readable and dodgeable. Original note:
- **Rethink the Ranger (bat) visual: a bat shooting arrows looks odd.** Either give the bat a fitting projectile (sonic wave / spit / blood drop, with its own sprite and VFX), or give the ranged role to an archer-type monster and use the bat for something else (a fast swooping flier).
- ~~Charger~~ (done 2026-11-29): `EnemyTypeId.Charger` = 6, a boar (`Resources_moved/Enemy/Charger.prefab`, Addressables `Charger`, data `StaticData/Enemy/Charger.asset`, in `Wave_Combat_Hard` and `Wave_Elite` at cost 3). `EnemyChargerAttack`: chase; when ready and within `radius` (7), it stands still for `chargeWindup` (0.7 s), pulsing red, with a lane on the ground showing the dash. Then it dashes `chargeDistance` (9) at `chargeSpeed` (20), stopping at Walls and hitting the player once within `chargeHitRadius`. Then it stands for `chargeRecover` (0.8 s) and the `cooldown` (3.5 s) starts. Gotchas found on the way:
  - Steering the dash with pathfinding (far destination + high max speed) barely moves the agent, so the dash uses `FollowerEntity.Move` with `simulateMovement` off and a CircleCast against `PhysicsLayers.WallsMask`.
  - `isStopped` only brakes smoothly (it drifted ~2.5 units).
  - With `positionSmoothing` 0.5 the transform trails the agent (~1.8 units), so the windup teleports the agent to the visual first.
  - The Boar art faces left, hence `spriteScale.x` = -0.8.
  - `CooldownIndicator` now finds any `IAttackWithCooldown`.
- ~~Shielded~~ (done 2026-11-30): `EnemyTypeId.Shielded` = 7, a Scarab (`Resources_moved/Enemy/Shielded.prefab`, Addressables `Shielded`, data `StaticData/Enemy/Shielded.asset`, in `Wave_Combat_Hard` and `Wave_Elite` at cost 3; HP 8, damage 2, `FollowerEntity.maxSpeed` 3.5). `EnemyShield`: a front arc (`shieldArc` 120°) that turns toward the player at `shieldTurnSpeed` (45°/s; 90 felt overpowered in the first playtest), so you can get round it; hits from inside the arc lose `shieldBlockFraction` (80%), shown as a grey "Block -0.6" number and a `VfxId.ShieldBlock` spark. The shield drops while it swings (`EnemyAttack.IsAttacking`) and on death; burn (`TakeStatusDamage`) ignores it. The hit direction is the player's position (sword, dash and arrows all come from the player; a neighbour's Death Explosion is judged the same way). The arc is a procedural mesh with `Sprite-Unlit-Default`; the sprite faces the shield via `EnemyGFX.SetFacingOverride`. Scarab art faces left (`spriteScale.x` -0.85) and has no `AttackEnded` event (`_endAttackOnHitEvent` on). Covered by `EnemyShieldTests`. Still to tune by hand: turn speed vs. flanking, the open window (only the ~0.5 s windup before the bite).
- ~~Splitter~~ (done 2026-11-30): `EnemyTypeId.Splitter` = 8 and `Splitling` = 9, both GreenParasite (`Resources_moved/Enemy/Splitter.prefab` / `Splitling.prefab`, Addressables by type name, data `StaticData/Enemy/Splitter.asset` / `Splitling.asset`; the Splitter is in `Wave_Combat_Hard` and `Wave_Elite` at cost 3). Splitter: HP 10, damage 2, speed 3. Splitling: HP 2, damage 1, speed 6.5, does not split. `EnemySplitOnDeath` listens to `EnemyDeath.OnDying` and spawns `splitCount` (3) `splitIntoTypeId` on a circle of `splitScatter` (1.5) around the corpse; a point inside `Walls` is pulled to half the distance, then to the corpse (`PickSplitPoints`, covered by `EnemySplitOnDeathTests`). Plays `VfxId.Split` (CFXR2 Blood Shape Splash). Children are registered with `EnemySpawner.Track` (exposed as `IGameFactory.EnemySpawner`), so the wave waits for them and `KillAll` reaches them; `maxAlive` does not apply to them. `KillAll` sets `EnemyDeath.SuppressOnDeathEffects`, so a clean-up kill does not split and does not trigger Death Explosion (reset in `OnEnable`). GreenParasite art faces left (negative `spriteScale.x`) and has no `AttackEnded` event (`_endAttackOnHitEvent` on). Known gap: children already loading when `KillAll` runs still appear (Addressables are cached, so the window is a frame or two).
- ~~Healer~~ (done 2026-11-30): `EnemyTypeId.Healer` = 10, a Ghost (`Resources_moved/Enemy/Healer.prefab`, Addressables `Healer`, data `StaticData/Enemy/Healer.asset`, in `Wave_Combat_Hard` and `Wave_Elite` at cost 3; HP 5, no attack, `FollowerEntity.maxSpeed` 3.5). `EnemyHealer` (the prefab removes `EnemyAttack` and disables `AIDestinationSetter` at runtime): every 0.3 s it picks its own destination — flee if the player is closer than `keepAwayDistance` (6), else stand 2 units behind the nearest ally, else hold at `keepAwayDistance`. Every `healInterval` (4 s), once a wounded ally is within `healRadius` (5), it stands for `healWindup` (0.8 s) with a green pulse and a pooled `GroundTelegraph` circle, then heals every wounded ally in range by `healFraction` (30%) of their max HP, at least 1 (`EnemyHealth.Heal`, green "+N", `VfxId.VampirismHeal` on each, `VfxId.HealPulse` on itself). Any hit during the windup (`EnemyHealth.Damaged`) cancels it and restarts the interval. Never heals itself or a boss (`BossBrain`). The heal cooldown shows on `CooldownIndicator` (`IAttackWithCooldown`). Escape dash (2026-12-04, after the user found it too easy to reach): player within `escapeTriggerDistance` (3.5) → a straight dash of `escapeDistance` (5) at `escapeSpeed` (16), cooldown `escapeCooldown` (4 s, 0 = off); the agent is held (`simulateMovement` false) and moved with `FollowerEntity.Move`; direction = straight away or ±40°/±80°, the first with 70% of the distance free (`PickEscape`). Covered by `EnemyHealerTests`.
- ~~Caster~~ (done 2026-11-30): `EnemyTypeId.Caster` = 11, an IceParasite (`Resources_moved/Enemy/Caster.prefab`, Addressables `Caster`, data `StaticData/Enemy/Caster.asset`, in `Wave_Combat_Hard` and `Wave_Elite` at cost 3; HP 6, trap damage 1, cast range `radius` 13, `cooldown` 4 s). `EnemyCasterAttack` (no `EnemyAttack`; disables `AIDestinationSetter`) keeps `preferredDistance` (9.5 ± 1.5) from the player using `FollowerEntity.position` (the transform trails it; computing "hold here" from the transform pulled the agent back). Cast: stands `castWindup` (0.4 s, blue pulse), then marks the player's current position with a pooled `GroundTelegraph` of `castRadius` (2.7, was 2.2 until the 2026-12-04 playtest: "rarely hits"). After `castDelay` (1 s) the trap lands through the telegraph's new `onComplete` callback (so it lands even if the caster died): `VfxId.FrostHit`, `damage` and `PlayerMovement.ApplySlow(slowFraction 0.45, slowDuration 2.5)` if the hero is inside. Slow: `Logic/SlowEffect` (strongest wins, a new one extends the time, no stacking; covered by `CasterAndSlowTests`), a separate multiplier from the sprint's `SpeedMultiplier`; the dash ignores it. While slowed the hero shows `VfxId.Chilled` (`Resources_moved/Vfx/Chilled.prefab`, our blue copy of CFXR2 Shiny Item at sorting order 110). Caster and Healer prefabs use `FollowerEntity.stopDistance` 0.5 (the base 3 made them stop 3 units short of their chosen spot). IceParasite art faces left (`spriteScale.x` -0.6).
- ~~**More enemy types.**~~ Shielded, Splitter, Healer, Caster and the Champion modifier are done (2026-11-30 … 12-04). New types go to the END of `EnemyTypeId`.
- **Champions** (done 2026-12-04): a modifier on any normal enemy, not a type. `ChampionStaticData` (`Resources/StaticData/Champion/Champion.asset`): HP ×4, sprite ×1.6 (`EnemyGFX.ScaleMultiplier`), XP and gold ×5 (`EnemyDeath.RewardMultiplier`), excluded types Larva and Splitling (bosses never). `GameFactory.MakeChampion` adds `ChampionAura` with a random `ChampionAuraKind`: **Haste** (yellow, allies ×1.3 `maxSpeed`), **Armor** (blue, allies take −40% hit damage via `EnemyHealth.DamageTakenMultiplier`; status damage ignores it so `KillAll` still kills), **Fury** (red, allies' attack cooldowns tick ×1.5 via `EnemyAuraBuffs.AttackSpeed`; Kamikaze has no cooldown). Radius 5; the champion itself and bosses are not buffed. Every 0.2 s the aura refreshes `EnemyAuraBuffs` (added by the factory to every enemy) on allies in range; buffs linger 0.5 s. Speed buffs are relative multipliers, and so is the Frost perk slow now (it used to save and restore an absolute speed). Look: a ring + faint disc at the aura radius and a bright flattened ring at the feet (`Sprite-Unlit-Default` LineRenderers). Waves: `WaveControllerStaticData.guaranteedChampions` (spread over waves, middle of the wave), `championChance` per spawn, `maxChampionsAlive` (random ones only). `Wave_Elite`: 2 guaranteed; `Wave_Combat_Hard`: 5% chance, max 1. Covered by `ChampionTests`.

### HUD / Pause

- **Show what items and upgrades the player has.** Preferred: in the Pause (Esc) screen, the menu on the left and the build on the right (stat upgrades with totals, perks with pick counts, shop items). Maybe a compact perk strip in the HUD as well.

## Weapon transformations: built (2026-12-24)

Two forms per weapon are in the game: Fire Dragon and Whirlwind (sword), Ricochet and Arrow Rain (bow). Two steps each (user's decision): the form, then its **Awakening**. The old middle level is gone.

- **Data:** `WeaponMutationStaticData` in `Resources/StaticData/WeaponMutations`, all numbers per level. First-guess numbers, not balanced.
- **Run state:** `State.weaponMutations`, only through `IWeaponMutationService` (`TryGet`, `GetOffers`, `NextLevel`, `Take`).
- **Sources:** every shop sells it (two forms to choose from, then the awakening; one step per visit), and a beaten elite gives one step for free with the chance `MapStaticData.eliteMutationChance` (0.5): `GameLoopState` → `EliteRewardState` → `MutationRewardScreen`. It takes effect in the next arena.
- **Why:** measured on 5000 maps, a random route has no shop in 49% of cases and three shops on one route are possible on 8% of maps, so three levels from shops only were out of reach. The user does not want more shops on the map. Only a campfire is guaranteed before the boss, not a shop.
- **Whirlwind** (`WhirlwindMutation`): `MeleeWeapon.SetFullCircle` turns the sector into a circle centred on the hero, the pause is longer (`CooldownFactor`). Wide Swing would be useless on a full circle, so there its degrees add reach (`FullCircleRadius`, +360 = double). Awakening: a storm keeps ticking around the moving hero after a swing; ticks are normal hits, Vampirism only from the blade.
- **Arrow Rain** (`ArrowRainMutation`, an `ArrowShotHandler`: it replaces the flying arrows through `ArrowAttack.ShotHandler`): the shot falls on the densest group within `rainRange` after `rainDelay`, leading walking enemies. It cannot miss; the distance miss chance (reduced by Accuracy) becomes scatter. Each Multishot arrow is one more rain on a group not covered yet. Awakening: wider, three waves on the same spot.
- **Icons of these two are borrowed** (Wide Swing, Multishot); own icons are art work.
- **Behaviour:** `GameFactory.AttachMutation` adds a component to the weapon. Hooks: `MeleeWeapon.Swung` and `RollDamage`, `ArrowAttack.HitHandler` (`ProjectileHitHandler`) and `ShotHandler`, `DirectDamageFactor` and `CooldownFactor` on both for the trade-off.
- **Perks:** wave and bounces are normal hits, so Ignite and Frost work on them. Vampirism heals only from the blade. The burning trail is status damage and triggers nothing.
- **Look:** flat shaders in `Art/Weapons/<form>` (`Game/Weapon/FireWave`, `FireTrail`, `Whirlwind`, `RainMark`), no textures. The hero's ground mark is cream: red and blue belong to enemy warnings.
- **New one:** value at the END of `WeaponMutationId`, a component, a case in `AttachMutation`, the asset with 2 levels (`WeaponMutationTests` checks it).
- **Gotcha:** the hero's pivot is at the feet, an enemy's is in the middle of the body, and enemies gather around the hero's pivot. Measure directions pivot to pivot.
- **Testing:** `OwnedWeapons` is filled when the hero is created in an arena, so a shop opened by a script before any arena offers no transformations. Enter an arena first.
- **Open:** no own sounds.

## Shop: built (2026-12-24)

- The shelf (`ShopService.GenerateShopItemOptions`): transformations, one **deal**, then every asset from `StaticData/ShopItems` (only the heal now). Since 2027-01-01 there are no deals on the shelf, and three relics come after the heal. Plain +damage and +max HP are no longer sold: level-up cards give them.
- **Deals** (`DealStaticData` in `Resources/StaticData/Deals`): a strong effect with a drawback until the end of the run, each once. Glass King, Gambler, Greed. First-guess numbers, not balanced.
  - Run state: `State.deals`, only through `IDealService`. Read at the point of use: both weapons (`RollDamage`), the Fire Dragon's trail (`DamageFactor`), `PlayerHealth`, `EnemyDeath` (gold). Max HP changes once, when the deal is taken.
  - **New one:** value at the END of `DealId` and an asset. Code is needed only for a new kind of effect.
  - Icons are borrowed from the upgrades and the coin; own icons are art work.
- The pause screen lists transformations, deals and perks under "Build". The damage shown there is without deals.
- (done 2027-01-01) Deals left the shop: the Demon Contract event offers them.
- **Next ideas (agreed as later):** swap a perk for one of three others, paid reroll of the shelf.

## Weapon transformations, shop rework, elite chest (idea, 2026-12-14)

Discussed with the user. Transformations are built (see above), the elite chest is not. Decisions are the user's; numbers are balance work.

### Weapon transformations

A transformation reworks how a weapon attacks, e.g. the sword's **Fire Dragon** sends a fire wave. Several per weapon, designed so each is a side-grade with a trade-off, not a pure upgrade.

- **One transformation per weapon per run.** Once taken, the others for that weapon are no longer offered.
- (replaced 2026-12-24 by two steps) **Levels 1–3**: lvl 1 = the new behaviour; lvl 2 = bigger numbers (damage, radius, rate); lvl 3 = an "awakening" feature unique to that transformation (e.g. Fire Dragon leaves a burning trail, Ricochet gets +2 bounces with rising damage).
- (replaced 2026-12-24: always in the shop, plus elites) **Source: the shop.** With ~40% chance per shop visit one slot is a transformation (a separate roll, not a `weight`; keep the chance in static data). Before one is taken the slot offers a transformation for the current weapon; afterwards it offers only the next level of the owned one. Price grows with the level (exact numbers are balance). The elite chest (below) can also drop one, rarely.
- **Existing perks**: a transformation inherits the weapon's perks (`Ignite`, `Frost`, `Vampirism`, …), but no fixed global rule: balance it with conditions on the perk side, the transformation side or both (e.g. a perk works only on direct hits, or a transformation lists which perks it passes on and at what strength). Decide per case while balancing.
- **Stat upgrades** apply to transformations unchanged. All stat upgrades will probably need a general nerf once transformations exist (balance work).
- Example ideas (Fire Dragon, Whirlwind, Ricochet and Arrow Rain are built). Sword: Fire Dragon (every Nth swing a fire wave), Whirlwind (360° swing, slower), Frost Blade (slowing ice trail), Blade Throw (boomerang). Bow: Ricochet, Arrow Rain (AoE with telegraph instead of a shot), Explosive Tip, Charged Shot (hold to charge a piercing arrow).
- **Architecture sketch**: the perk rule "no per-perk classes" doesn't fit, since this is new behaviour. Weapons expose hooks (`OnSwing`, `OnHit`, `OnProjectileFired`, …); a transformation is an `IWeaponMutation` component the factory attaches to the weapon and that subscribes to the hooks; it may also override the attack entirely (Arrow Rain). Data: `WeaponMutationStaticData` (`weaponTypeId`, mutation id, per-level numbers, VFX); the run state stores the taken mutation and its level. New ids go to the END of their enum. VFX through `IVfxService`.

### Shop rework

- (done 2026-12-24) **Remove weapons from the shop** (`ShopItemCategory.Weapon`): two weapons at once is not balanced. Leave the multi-weapon code (`OwnedWeapons`, `ApplyRunBonuses` seeding both weapons) in place for now.
- Add a transformation category (see above). Perks are not sold in the shop today (they come from level-up) and stay out of it, or at most very rare.

### Elite chest

- (partly done 2026-12-24: a transformation step on a simple screen, no chest) An Elite node drops a chest with some chance (in static data). Opening it gives **one** reward, rolled from a weighted pool.
- Pool as its own ScriptableObject (`LootTableStaticData`: entries of reward type + weight), so other chests (boss, gold) can use different tables later. Candidates: gold, essence, heal, a perk, a stat upgrade, rarely a transformation or its next level.
- Presentation: the chest drops on the arena, the player opens it, a short reveal (could reuse the upgrade card animation).

## Boss: Brood Queen

### Done (2026-11-23)

- **Minimal boss** (`925ef1bc`): `Wave_Boss` has `spawnBoss`; `WaveController` spawns the queen ~9 units from the player (`bossSpawnDistance`), the run ends when she dies (`bossDefeatedDelay` 3 s), background waves stop and all spawned enemies are killed. `BossBrain` loop: Chase → Telegraph (tint pulse) → attack → Recover. HUD `BossHealthBar` replaces the wave counter.
- **Larva**: new fast, fragile melee minion (`EnemyTypeId.Larva`, prefab `Resources_moved/Enemy/Larva.prefab`). Its attack animation has no `AttackEnded` event, so `EnemyAttack._endAttackOnHitEvent` is enabled on it.
- **Step 2** (`3500baeb`): attack rotation Spit → Brood → Eggs.
  - **Egg barrage:** pooled `GroundTelegraph` circles (area + growing fill + ring, prefab `Resources_moved/Enemy/EggWarning.prefab`); the impact deals area damage and one egg hatches a larva.
  - **Phase 2 at 50% HP:** roar with `EnemyHealth.IsInvulnerable`, poison cloud VFX and shake; after it, tempo ×0.7, 5-way spit, 5 eggs, green tint.
  - **Presentation:** intro banner `BossIntroBanner`, phase marker on the HUD bar, death VFX + hit stop + shake. The world HP bar above the queen is hidden.
- All tuning lives in `Resources/StaticData/Bosses/BroodQueen.asset` (`BossStaticData`). HP, rewards and prefab come from `Resources/StaticData/Enemy/BroodQueen.asset`.

### To check / tune

- **Play the fight by hand.** It was only verified with forced damage via MCP, so the real length and difficulty are unknown.
  - Start numbers: HP 180, spit damage 2, egg damage 3, attack interval 2.5 s.
  - In the test, the player dropped to 59/100 quickly, mostly from larvae and background enemies. Levers: `summonCount`, `maxAliveMinions`, Larva damage/HP, `Wave_Boss` budget.
- **`Wave_Boss` background waves were weakened** for the boss fight: `waveValueMultiplier` 16 → 6, `maxAlive` 18 → 8.
- **Egg spread was raised after the last visual check** (`eggScatterRadius` 3.5, `eggImpactRadius` 1.6) and has not been looked at in game since.
- **Since 2026-11-24 the boss fights in the new big `Arena`** (324×180, obstacles, off-screen spawns, Y-sorting, lighting). Recheck the fight there: egg circles near rocks, larvae pathing around formations, telegraph readability under the dimmer light.

### Ideas not done yet

- ~~**Elite nodes:** champion modifier~~ done 2026-12-04 (see "Champions" under Enemies).
- **Roar animation:** BugQueen has no roar animation, so the phase shift plays her normal attack. A scale/shake pulse on the sprite child would read better.
- **Telegraph readability:** circles can hide under characters. Consider a brighter outline in phase 2 or a short "drop" sprite for the egg.
- **Boss music/sounds:** `MusicTrackId.Boss` is already played; no SFX yet for spit, egg impact, roar or death.
- **More bosses:** the same `BossBrain` + `BossStaticData` pattern. The FantasyMonsters pack also has Giants (Juggernaut, Dreadnought) and MossQueen/SlugQueen. Titan and Dragon controllers exist, but their sprites are not in the project.

## Battlefield

### Session handoff (2026-12-04)

- **Branch `feat/arena-layout`:** not merged into `main`, nothing pushed since PR #2. The user does not want the PR workflow: commit locally, push/merge only when asked.
- **Done on 2026-12-04:**
  - Shielded `shieldTurnSpeed` 70 committed after the user's test (`01a12f24`).
  - The user played Healer and Caster rounds. Healer "ok, but too easy to reach" → escape dash (`EnemyHealer`: player within `escapeTriggerDistance` 3.5 → dash `escapeDistance` 5 at `escapeSpeed` 16, every `escapeCooldown` 4 s; picks straight away or ±40°/±80° with the most room, CircleCast against walls; not during the heal windup). Caster "rarely hits" → `castRadius` 2.2 → 2.7 (`20694173`). Neither change has been played by the user yet.
  - **Champion** modifier (the "elite with an aura"; design agreed with the user): see "Champions" under Enemies. Verified in Play Mode via MCP (three forced auras on rats; a natural Elite fight made the Healer a champion with Armor in the middle of wave 1). Not played by the user yet.
  - **Horde + difficulty by map row** (`08f18ea2`, the user chose "horde", packs, light enemies in Easy): see "Too few enemies" under Enemies. Not played by the user yet.
  - **Kill-count wave objectives + endless pack spawning** (`a2abe935`, the user's design: "there may be hundreds of enemies, but you need to kill e.g. 10"; other objective kinds may come later) and **recycling of far enemies** (the user liked the Vampire Survivors idea): see the two bullets under "Too few enemies". Verified via MCP (Easy row 1: 21/31/42 kills, cleanup, back to the map; recycling after moving the hero 60 units). Not played by the user yet.
  - **Profiling** with 60 enemies: A* is cheap (~1.4 ms); animators (~3 ms) and enemy health-bar canvases (~1.7 ms) are the main costs. The user agreed earlier to "full pathfinding only near obstacles" as an idea, but the profile showed it is not needed; offered animator culling + health bars only after the first hit instead, not decided.
  - How Vampire Survivors / Brotato do waves was discussed (time-based waves with a minimum alive count, VS recycling, Brotato per-wave HP scaling and spawn markers); the user picked kill objectives + recycling from it.
- **Next session, in the agreed order:**
  1. Offer a test round: a normal run through the map (kill objectives, horde density, packs, recycling, row scaling, Easy rows 0–3 → Hard from row 4), an Elite node (champions), the Healer dash and Caster trap.
  2. Balance after that round: hero damage vs. the horde, kills per wave, XP/gold per fight (rewards were roughly halved), alive caps vs. FPS. Possibly cut `_runCompletedDelay` (15 s on the Spawner prefab; the arena is empty after the last wave now).
  3. Performance if needed: animator culling off-screen, enemy health bars only after the first hit (ask first).
  4. The player's build in the Pause screen.
  - Ideas for later wave objectives: survive N seconds, kill the champion, protect/collect something.
- **Test rounds for the user** (used for Shielded and Splitter): enter Play Mode from `Initial`, select the Melee hero + `ApplyRunBonuses`, enter `LoadLevelState("Arena")`, and from an `EditorApplication.update` callback (after `GameLoopState`) disable `WaveController`, deactivate the existing enemies, spawn the type with `IGameFactory.CreateEnemy` and register it with `IGameFactory.EnemySpawner.Track`, then top it up (e.g. 2 more when fewer than 3 alive, with a cap on the total). For an Elite fight instead: `ISelectedLevelService.Select(new MapNode(1, 0) { Type = NodeType.Elite }, Resources.Load<WaveControllerStaticData>("StaticData/Waves/Wave_Elite"))` before `LoadLevelState`. Back up `MetaProgress` / `Settings` PlayerPrefs before and restore them after the user stops Play Mode.
- **To check by hand next time:**
  - Champions: HP ×4, Armor −40% on allies (champion Tank ≈ very tanky crowd?), Fury ×1.5 attack speed, Haste ×1.3; is the champion readable in a big crowd (scale ×1.6 + foot ring)?
  - Healer dash: too slippery for a melee hero? Caster trap 2.7.
  - Horde: is the melee hero overwhelmed at row 0 (Easy cap 25)? Do packs read as packs? Kill targets too long/short? Recycling visible (enemies popping in)?
  - Row scaling at rows 6–8 (HP ×1.6–1.8, damage ×1.3–1.4).
  - Kamikaze: radius 2.5 and a 1 s fuse vs. melee reach.
  - Charger: 0.7 s windup, speed 20, lane visibility in a crowd.
  - Bat wave speed 18.
  - Splitter: 3 children at HP 2 — too swarmy? Splitling speed 6.5 vs. the hero (7).
  - Card hover/press: press is untested, it needs a real mouse.
  - Upgrade card `Horizontal Position Swap`: a pre-existing Feel feedback on `UpgradeButton.prefab` shifts a flipping card ~150 px onto its neighbour. Offered to reduce or remove it; the user has not decided.
  - Still open from 2026-11-25: swamp/hive/boss-lair density at normal zoom, edge fog in forest and hive, the boss fight in the lair (larvae near the wall).
- **Earlier handoffs:** 2026-11-30 in commit `99638870`, 2026-11-29 in `ae2527ee`.
- **Recurring noise:** Unity rewrites `ProjectSettings/Packages/com.unity.probuilder/Settings.json` almost every time it compiles or enters Play Mode, re-serializes some JMO Cartoon FX and FantasyMonsters prefabs (e.g. `EvilEye.prefab`, format-only changes) and resets the Addressables settings hash. None of it is ours. Revert with `git checkout --` and never commit it.
- **Arena ideas** (from 2026-11-25, not started):
  - own ground textures for swamp/hive;
  - a pool of arena layouts;
  - regenerate the pale mushrooms / glowing spore pods and the mangrove roots on a green background.
- **The automated map-flow smoke test** (2026-11-25) is still not done. It needs Unity in the foreground or `Interaction Mode = No Throttling`.

### Current state (2026-11-25)

Combat runs play in **`Scenes/Arena`** (`LoadProgressState.CombatScene`). The old baked `Main` map, its `LevelStaticData` and the Avesta Tilemap Generator plugin were removed on 2026-11-25.

- **Arena:** `Arena_Default` prefab (Addressables) with `ArenaLayout`: 324×180 units, hero start in the centre, invisible `ArenaBounds` walls. Camera ortho 20 (~71×40 units visible), clamped to the bounds by `CameraFollow.SetBounds`.
- **Ground:** `ArenaGround` stretches two tiled sprites at load: grass detail (`Art/Arena/Ground/ground_forest.png`, 8-unit tile) and semi-transparent dirt patches (`ground_patches.png`, 56-unit tile, different period so the repetition is hard to see).
- **Dressing** (`ArenaDressingGenerator`, config `Resources/StaticData/Arena/ArenaDressing_Default.asset`; seed = map seed + current node, so the same node always gives the same arena; random outside the map flow):
  - ~20 rock **formations / ridges** (overlapping rocks grown from a centre) with clearings between, plus loose scatter (stumps and logs are scatter only);
  - a solid **border wall** along the edge (`borderDepth` 4): rocks mixed with bramble, hedges, pines, roots, dead trees and fallen trunks;
  - walk-through **decor** (bushes, grass, mushrooms, bones, flowers) that never overlaps obstacles.
  - Spacing rule: two obstacles either overlap (same formation only) or keep `minPassage` (4) edge to edge; inner obstacles stay `edgeInset` (8 = borderDepth + minPassage) from the edge. Covered by `ArenaDressingGeneratorTests` (27 EditMode tests pass in total).
  - ~930 props per arena, 60 FPS in the Editor.
- **Spawning:** `EnemySpawner.SpawnOffscreen`: a point just outside the camera view (centred on the camera), clamped to the arena and snapped to the nearest walkable A* node. The boss still spawns `bossSpawnDistance` (9) from the hero, i.e. on screen (intended).
- **Navigation:** `ArenaLayout.Build` fits the A* grid graph to the arena (324×180 nodes) and scans after the obstacles are placed; obstacle colliders are on `Walls`.
- **Sorting:** hero, enemies and obstacle props share `SortingGroup` order 100 and are Y-sorted by the Renderer2D custom axis. Below them: ground −10/−9, decor −5, orbs/projectiles/telegraphs around 0.
- **Biomes** (2026-11-25): `ArenaBiomeLibrary` (`Resources/StaticData/Arena/ArenaBiomeLibrary.asset`) lists `Biome_Forest` → `Biome_Swamp` → `Biome_Hive`; map rows are split evenly between them (12 rows: 0–3 forest, 4–7 swamp, 8–11 hive), boss nodes always get `boss` (`Biome_BossLair`, see below), runs outside the map get the first biome. `LoadLevelState.ArenaBiome()` picks it from `ISelectedLevelService.SelectedNode`; `GameFactory.CreateArena(address, seed, biome)` → `ArenaLayout.SetBiome`. A biome (`ArenaBiomeStaticData`) = its own `ArenaDressing_*` config + tints multiplied into the `ArenaGround` layers (same ground textures) + the global Light2D colour/intensity (0 = keep the scene light). Covered by `ArenaBiomeLibraryTests`. **Temporarily (2027-01-02, the user's request)** the list holds only `Biome_Forest`, the one in the Duskward style, so every non-boss fight is in the forest. To bring the others back, add `Biome_Swamp` and `Biome_Hive` to `byMapProgress` in this order; their assets are untouched.
  - Swamp props: `Swamp_Tree`, `Swamp_Pool` (flat, impassable, capsule collider, SortingGroup −4 so characters always draw on top), `Swamp_MudRock`, `Log_Rotten`, `Reeds_Tall`, `Swamp_Roots`; decor `Reed_Tuft`, `Moss_Patch`, `Mud_Puddle`, `LilyPad`.
  - Hive props: `Hive_Mound`, `Egg_Clutch`, `Chitin_Spikes`, `Amber_Pillar`, `Acid_Pool` (flat like the swamp pool), `Bone_Pile`; decor `Spore_Patch`, `Slime_Splash`, `Eggshell`, `Resin_Puddle`. (Pale mushrooms and glowing spore pods were dropped: the background remover erased them; regenerate darker if wanted.)
- **Boss arena** (2026-11-25): boss nodes get `Biome_BossLair`, whose `layoutAddress` is `Arena_Boss` — a variant of `Arena_Default` with 120×76 bounds and `ArenaLayout.shape = Ellipse`. `ArenaShape.Ellipse` makes the dressing generator keep obstacles/decor inside the inscribed ellipse and build the border along it, then extra rings outward until the corners of the bounds are filled (pieces fully outside the bounds are skipped; ~600 props). `EnemySpawner.SpawnOffscreen(..., arena.Shape)` keeps spawns `ellipseWallInset` (6) inside the ellipse. Dressing `ArenaDressing_BossLair`: open centre (3 small formations, `heroClearRadius` 14, a few amber pillars / egg clutches / acid pools), wall of egg clutches, hive mounds and chitin spikes, spores/slime/eggshells as decor. Covered by the `Ellipse_*` tests in `ArenaDressingGeneratorTests` (flood fill from the centre never leaves the ellipse; corners ≥97% covered).
- **Look:** cool `Global Light 2D` (0.75) in the scene, warm point `HeroLight` on the player prefab (radius 11, intensity 0.55), vignette 0.38 in `Settings/ArenaVolumeProfile` via a Global Volume, camera post-processing on. Characters use unlit `Sprites-Default`, so the lights only shade the ground, props, orbs and projectiles; characters stay bright on purpose.
- **Ambience** (2026-11-25): `ArenaBiomeStaticData.ambientEffects` — particle prefabs in `Resources_moved/Arena/Ambient` (`Ambient_Fireflies`, `Ambient_Leaves`, `Ambient_SwampSpores`, `Ambient_HiveSpores`) that `GameFactory.CreateAmbientEffects` parents to the camera: a world-space emitter box covering the view, sorting order 300 (above characters). Forest: fireflies + leaves; swamp: spores + fireflies; hive / boss lair: purple spores. **Edge fog:** `edgeFog` / `edgeFogColor` / `edgeFogSpacing` on the biome; `GameFactory.PlaceEdgeFog` puts soft clouds (`EdgeFog` prefab, order 150) over the border pieces at the playable edge. **Death stains:** `VfxId.DeathStain` played by `EnemyDeath.Die` — a pooled one-particle system (12 s, fades out) at order −4. Textures (`soft_dot`, `soft_cloud`, `stain`) are generated procedurally and live in `Art/Arena/Ambient`; leaves use CFXR `cfxr leave a.png` through our own `Sprites/Default` material (CFXR single-channel textures do not work with `Sprites/Default`).
- **Art:** generated in Gemini (see "Art pipeline"), prefabs in `Resources_moved/Arena/Props` (Addressables `Arena_*`). Second batch (2026-11-25): border pieces in `Art/Arena/Border` (`Border_Bramble`, `Border_Hedge`, `Border_Pines`, `Border_Roots`, `Tree_Dead`, `Log_Fallen`) and rock/stump variants `rocks_b_*` (`Rock_Tall`, `Rock_Flat`, `Rock_Stack`, `Stump_Broken`, `Stump_Mushroom`); obstacle footprints are circles for all of them.

### Decisions

- **Hybrid arenas** (2026-11-24): layout prefabs + seeded procedural dressing; not full procedural generation, not only hand-made maps.
- **Big map like Vampire Survivors** (user, PR #2 review): first "must extend past the camera", then "3× bigger". Enemies come from off-screen; obstacles are landmarks and maneuver points, not a maze.
- **Obstacles matter for gameplay** (cover, kiting, pulling enemies through gaps), not just decor.
- **Art from Gemini (free)** rather than Layer.ai (paid units). The purchased packs were not uploaded anywhere (licence grey zone); prompts are text-only.

### Level design rules for arenas

- Map much bigger than the camera (324×180 at ortho 20), bounded by a visible rock wall.
- No dead ends or narrow pockets: every passage at least `minPassage` (4); formations are solid blobs, never rings.
- Enemies spawn just outside the camera view.
- Ground is the quietest layer, characters the brightest; orientation comes from formations and landmarks.
- Boss arena (planned): round/oval, more open, atmosphere on the edges.

### Next steps (suggested order)

1. **Play a full run by hand** and tune: obstacle density, decor counts, light intensity, vignette, `offscreenMargin`.
2. ~~More prop variety~~ (done 2026-11-25: varied border wall, second rock/stump variants). Still possible: decor variants (second bush/grass sheet).
3. ~~Biomes~~ (done 2026-11-25: forest / swamp / hive by map row). Still possible: a layout pool instead of the single `AssetsAddress.DefaultArenaPath`; own ground textures per biome (now the forest textures are only tinted); more decor variety; a playtest of the swamp and hive density at normal zoom.
4. ~~Brood Queen arena~~ (done 2026-11-25, see "Boss arena" above). Still possible: a hand-made centre piece (a big hive / egg altar), spores floating near the wall, a darker vignette for the boss fight; recheck the fight there by hand (larvae pathing, egg circles near the wall).
5. ~~Small touches~~ (done 2026-11-25): ambient particles, death stains, edge fog — see "Ambience" above. Still possible: moving fog, fireflies that light the ground (Light2D), stains tinted per enemy type.
6. ~~Remove `Main` and the Avesta tiles~~ (done 2026-11-25: scene, `LevelStaticData`, the legacy branch in `LoadLevelState` and the whole `Plugins/BerserkPixel` plugin).

### Art pipeline (how the current art was made)

- **Gemini** (gemini.google.com in the user's Google account, driven through Claude in Chrome): one sheet per request, 4–6 objects in a grid on a **plain pure white background**. Prompt rules that worked: "hand-drawn cartoon game art, thick dark outlines, flat cel shading with 2-3 tones, top-down with a slight 3/4 tilt, light from the top-left, muted slightly desaturated colours, each object separate and fully visible, no cast shadow, no ground, no text, background plain solid pure white (#FFFFFF)". Follow-up sheets in the same chat ("same style, view, outline thickness and muted palette") stay consistent.
- **From 2026-11-25 (user decision): ask Gemini for a solid bright green background (`plain solid pure green #00FF00`, no bright green inside the objects; keep plant greens muted/olive)** instead of white — it separates better. The current art was made on white. Gemini's download is a JPEG `.jfif` whatever the prompt says: copy it as `.jpg` (or convert to PNG) for localbg. The cutter's edge un-blending assumes white today; on the first green sheet switch it to the green key colour (otherwise edges keep a green fringe) and check on a dark background.
- Gemini sometimes adds text labels (the cutter drops them) and kept drawing ground patches in rows, so the dirt layer was made procedurally from noise.
- Downloads land in `C:\Users\Skypiece\Downloads` as `.jfif` (JPEG).
- **Remove the background first with [localbg.app](https://localbg.app/background-remover)** (free, runs the model in the browser; the user picked it on 2026-11-25 after white specks and halos from the old cutter). It does not accept `.jfif`: copy the sheet as `.jpg`. Download its PNG. Note: it names a download after the file currently loaded, so with several sheets in a row the names can lag by one — check the content. It erases very pale glowing objects completely (pale mushrooms, glowing spore pods were lost this way): regenerate those darker or with an outline.
- **Cut:** `Tools > Art > Cut Sprite Sheet (white background)` (`CodeBase/Editor/Art/SpriteSheetCutter`) on the localbg PNG. With an already transparent input it lays the sheet back on white and runs its own pass too: un-blends the white from soft edges (no light rim on dark ground) and clears small white gaps localbg misses (between reeds, thorns). Then it drops labels and specks and saves every object as a PNG.
  - On a plain white `.jfif` it still works on its own: light regions are background if they touch the border, or are enclosed and almost all pure white (big gaps), or small and ringed by dark outline pixels (gaps between thorns/leaves); highlights and shaded light objects (eggs, bones) stay. Worse than with localbg on soft glows. Covered by `SpriteSheetCutterTests`.
  - Re-cutting a sheet overwrites the PNGs under the same names, so the `.meta` GUIDs and prefab references survive; the object order must match (check counts). Source sheets of the current art: `Gemini_Generated_Image_*.jfif` in Downloads (2026-11-24/25).
- **Import:** Sprite, PPU = width in px / desired width in units, no mipmaps, uncompressed. Obstacle prefab = root on layer `Walls` with a Circle/Capsule collider (the footprint) + root `SortingGroup` (order 100) + child `Sprite` lifted so the footprint sits at its base; rocks are tinted grey-olive in the prefab. Decor = sprite only, order −5, no collider. Register the prefab in Addressables and in `ArenaDressing_Default`.
- Reference renders of the packs (for style comparison only, not uploaded anywhere): `C:\Users\Skypiece\Desktop\LayerAI_References`.

### Technical notes

- After changing walls or obstacles, rescan the A* graph (`AstarPath.Scan`); `ArenaLayout.Build` does it on load.
- Character `SortingGroup`s: enemies on the nested monster child (pivot at the feet), hero on `Animation/Body` (0.7 above the feet). Don't raise a character's order to keep it on top; that breaks Y-sorting.
- The player prefab had a dead missing-script `YSorting` component (old per-frame sorting, deleted in June) that made the prefab impossible to save; removed. If a prefab refuses to save, look for missing scripts.
- MCP play-testing: back up the `MetaProgress` / `Settings` PlayerPrefs, set `Application.runInBackground`, enter `LoadLevelState("Arena")` from `LoadoutSelect` through the bootstrapper's state machine, then restore the prefs and `PlayerSettings.runInBackground = false`. "PlayerLoop internal function has been called recursively" errors showed up during those MCP sessions; most likely caused by the editor-side calls, not the game (unverified).
- MCP play-testing gotchas (2026-11-25): (1) the Editor barely ticks frames while it is not the foreground window, even with `runInBackground` (5 frames in 40 s) — bring it forward (`(New-Object -ComObject WScript.Shell).AppActivate(<Unity pid>)` from PowerShell). (2) `SceneLoader` skips loading when the target scene is already active, so re-entering `LoadLevelState("Arena")` from the arena stacks a second arena on top; restart Play Mode between tests (the real flow always goes through `LevelMap`). (3) To test a biome, `ISelectedLevelService.Select(new MapNode(row, 0) { Type = NodeType.Combat }, null)` before entering `LoadLevelState`. (4) Play Mode may dirty `ProjectSettings` (`runInBackground`, `vSyncCount`, TimeManager format) — do not commit those.
- MCP enemy/UI testing recipe (2026-11-29, used for every check this session):
  1. Back up `MetaProgress` / `Settings` into `EditorPrefs` (`ClaudeBackup_*`) and restore them at the end.
  2. In `LoadoutSelect`, set `progress.worldData.selectedHero` + `IMetaProgressService.ApplyRunBonuses(hero)` before entering `LoadLevelState("Arena")`. Without that the hero has 1 HP and stamina 1, and dies into `GameOverState`, which writes `MetaProgress`.
  3. Wait for `GameLoopState` (`_activeState` via reflection) before entering another state: `LoadLevelState` finishing later overrides it.
  4. Disable `WaveController` + `EnemySpawner` and kill the existing enemies.
  5. Spawn with `IGameFactory.CreateEnemy(type, pos)`; make test enemies immortal with `EnemyHealth.IsInvulnerable` (the hero's auto-attacks kill them otherwise).
  6. Log the phase changes from an `EditorApplication.update` callback.
  7. Take screenshots with `ScreenCapture.CaptureScreenshot("Temp/Captures/x.png")` from that callback, so they land at exact moments and include overlay UI. MCP `manage_camera screenshot` renders through the camera (an overlay canvas comes out white) and only saves inside the project. Delete `Temp/Captures` afterwards.
  8. Slow motion for screenshots: `Time.timeScale` 0.15–0.2.
- EditMode tests right after Play Mode: the services of that session stay registered until the next script reload, and a test that builds real components can pick them up. Register `null` for them in the test (see `RunLogTests`).
- Bringing the Editor forward: `WScript.Shell.AppActivate` stops working once the user is active in another window; `SetForegroundWindow(hwnd)` after a synthetic Alt key press (`keybd_event(0x12, ...)`) still works. Focus is lost again when the user clicks elsewhere — check `InternalEditorUtility.isApplicationActive` / `Time.frameCount` before trusting a screenshot.

## First minute and run variety (2026-12-19, proposals)

Two MCP runs with simulated keyboard input. Abrams reached wave 2 at 3 HP and about 47/50 XP, Talon died in wave 1. Neither reached a draft. The movement patterns were scripted, so confirm with human players before tuning. Shop, boss and late biomes were not tested. See the matching UI entry for presentation and defects. All values below are experiments.

### First minute

- [ ] Compare the current curve with 15 / 30 / 50 / 75 / 110 XP required per level to reach levels 2 through 6. Aim for the first meaningful build choice at 15-25 seconds and several choices in the first minute. Measure first pick time, uncollected XP, health at wave transition, kills and deaths by class. Check later scaling before adopting.
- [ ] Try slight sword knockback on weak enemies only. Check that the next swing can still connect. Tune the existing hit effects separately (UI backlog).
- [ ] Investigate recursive PlayerLoop console errors seen with MCP. Compare a manual run from Initial without MCP calls before classifying as a gameplay bug.

### Arena decisions

- [ ] Explosive barrels to lure packs into. Telegraph radius before detonation.
- [ ] Cursed altars trade health for a chosen upgrade. Preview cost and effect.
- [ ] Guarded chests require holding ground for a few seconds. Reuse the proposed loot tables. Keep separate from elite death drops.
- [ ] Breakable cover can drop gold or healing. Check pathfinding after destruction.
- [ ] Temporary power zones reward leaving a safe orbit. Show their remaining duration.

### Weapon transformation candidates

Extend the 2026-12-14 proposal above. Keep its shop, tier and perk rules. Prototype one path per weapon first. Track the hit source to prevent unintended recursive procs. Give each form a distinct weapon silhouette and effect.

| Weapon | Form | Behaviour to test |
| --- | --- | --- |
| Sword | Blood Reaper | Every third swing releases a blood wave. |
| Sword | Judgment | A hit streak calls down a celestial sword. |
| Sword | Black Hole | A strike pulls nearby enemies together. |
| Bow | Stormcaller | Arrows chain lightning between targets. |
| Bow | Parasite | Slain enemies release extra arrows. |
| Bow | Void Hunter | Arrows pierce and return. |

### Optional cursed upgrades

- [x] (built 2026-12-24 as a shop deal, numbers are in its asset) Glass King gives +150% damage and -70% maximum HP.
- [ ] Blood Debt heals on every tenth kill and disables natural regeneration. Verify that the drawback affects the current build.
- [ ] Overpopulation doubles enemy count and grants +75% XP. Stress test pools and frame time.
- [x] (built 2026-12-24 as a shop deal, numbers are in its asset) Gambler rolls 20-250% damage per hit. Check expected damage alongside crits.
- [ ] Last Breath increases attack speed as HP falls. Cap the bonus and test healing interactions.

### World map and sound

**Built 2027-01-01:** a Slay the Spire 2 sized map, `?` and treasure nodes, relics. See [map-relics-plan.md](map-relics-plan.md).

- [x] (built 2027-01-01) Question-mark nodes can reveal a wandering trader, a demon contract, a wounded knight, a wager or an abandoned shrine. Show cost, potential outcome and whether the player can walk away.
- [ ] Adaptive score with aligned stems. Wave 1 starts atmospheric, wave 2 adds drums, wave 3 adds heavy guitars. Layer an aggressive elite motif and give the boss an independent score with phase transitions. Respect music volume, pause and scene exits. Audio was not assessed in this test.

## Forest mini-locations inside a combat arena (2026-12-22)

The player likes the idea of recognisable places within the forest. This is a design proposal for the existing 324 × 180 combat arena. These places share the same continuous playfield and wave. The branching run map stays separate.

- [ ] Build a small library of landmark prefabs. Try a red tree with three lanterns, a crescent shrine, a crooked fenced graveyard with wisps, an abandoned campsite, ruined columns, a luminous mushroom grove around a fallen log, and a ring of standing stones.
- [ ] Use the existing seed and arena dressing pass to vary the selection and placement between runs. The [overview](forest-concepts/overview.png) shows one possible arrangement with all seven. Start with the [lantern tree](forest-concepts/tree.png), [graveyard](forest-concepts/graveyard.png) and [mushroom grove](forest-concepts/mushrooms.png).
- [ ] Give each landmark a readable silhouette at gameplay zoom. Separate solid footprints from walkable decoration. Keep the spawn clear and leave alternate routes around clusters. Try 75–80% open ground as a starting point. Verify connectivity on the A* graph and test escape paths with a full horde. Fade tall foreground elements when they obscure the hero.
- [ ] Compare the sketches against real 16:9 gameplay (about 71 × 40 world units per view). Check enemy telegraphs, XP visibility near mushrooms, and whether the lantern tree helps players navigate. Art is illustrative, not a collision or placement specification.

Optional later experiments include shrines with a cost, guarded chests and environmental events. First test the landmarks as navigation and combat geometry alone.

### Forest integration check · 2026-12-23

- [x] Place seven landmarks in the main forest arena using the node seed. Use circular Walls footprints and foreground fading. A* blocked all 104 sampled obstacle centers in one run.
- [x] Arena edge: `Bounds` in `Arena_Default.prefab` moved to the `Walls` layer, because the forest border is only decoration. In Play Mode the boar used to dash out to x = 164.5 (the edge is 162), now it stops at 161.5. The healer now measures its escape against the edge too.
- [x] Forest props are prefabs (2027-01-02): `Resources_moved/Arena/Props/Forest_*.prefab` (`ForestProp`), referenced from `DuskwardStyle`. Edit sprites, glows and colliders (any type, `Walls` layer) there; `ForestScenery` only places them and spaces them by collider size. `Forest_Thicket` is authored for radius 1.7 and scaled up per instance.
- [x] Horde check (2026-12-23): Elite wave 3 at the 50 alive cap on seeds 13, 421 and 7777, immortal hero circling a landmark. No stuck enemies, no walkable area cut off from the hero, 55-62 fps in the Editor. Fixed on the way: HP bars follow the puppet height (`HealthBarAnchor`), tall scenery fades to 50% while an enemy stands behind it.
- [ ] Still open: hero dash exits near landmarks, XP under foliage. Landmark interiors are still closed. See [game context](game-context.md) for test coverage.
- [ ] Balance, to look at with the first-minute work: in the horde check an unupgraded hero got 0-6 kills in 28 s of game time (scripted movement, waves 1-2 skipped).
