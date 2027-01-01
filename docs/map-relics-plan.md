# Plan: Slay the Spire 2 sized map and relics

Written 2027-01-01. Status: **the map, `?`, events, relic sources and 25 of 32 relics are built.** The user's request: a map as big as in Slay the Spire 2 (StS2) with the same node odds, and relics that come from the same sources as in StS2.

## State of the project on 2027-01-01

What changed after the session handoff of 2026-12-24 (`gameplay-backlog.md`):

- **Run log** (2026-12-27, `db4a0f9d`..`398e1b26`): every run is written to a JSON file, a "Run logs" button in the menu, comparison in `Tools > Duskward > Compare run logs`. Described in `game-context.md`.
- **Checked in the Editor on 2027-01-01:** all tests, a whole run in Play Mode (fights, elite, shops, campfire, boss, win), Give up, the menu button. Still to check: a build, closing the window in the middle of a run there, `Compare run logs` on real files.
- **Fixed:** an enemy that left without dying (an exploded Kamikadze) had its next death counted twice, on the result screen and in the wave objective (`EnemySpawner`). Waves with Kamikadze now last a little longer, so the balance label is `v0.1`; older run logs are not comparable.
- **Branches:** work goes on in `feat/easy-scenario`: it has the run log and, since 2027-01-01, everything from `main` (`bb0174ec`). `main` and `feat/run-log` do not have the plan; `main` does not have the run log either. There is no easy-scenario work yet.
- The open items of the 2026-12-24 handoff stay open (full run by hand, elite reward after a real win, own icons, sounds, other biomes).

## What StS2 does

Community data, not the game's code; game version about 0.111. Numbers can change with patches.

### Map (one act)

| | Act 1 | Act 2 | Act 3 | Our map now |
|---|---|---|---|---|
| Rooms on a route, without the boss | 15 | 14 | 13 | 9 |
| Floors with the Ancient and the boss | 17 | 16 | 15 | 10 |
| Elites on the map | 5 | 5 | 5 | about 3.7 |
| Shops on the map | 3 | 3 | 3 | about 3.0 |
| Rest sites on the map | 6-7 | 6-7 | 5-6 | about 7.1 |
| Unknown `?` on the map | 10-14, average 12 | 9-13, average 11 | 9-13, average 11 | none |
| Treasure | one full row | one full row | one full row | none |
| Fights | the rest | the rest | the rest | about 28 |

- 7 columns. About 7 paths (one source only).
- **The types are quotas for the whole map, not a chance per node.** Our generator rolls every node, so it has to change; new percentages are not enough.
- Row 1: fights only. Rows 1-5: no elites and no rest sites. The 7th row from the end: treasure. The last row before the boss: rest sites.
- Higher difficulty (Ascension 1+): 8 elites instead of 5.
- **Not confirmed for StS2:** whether the quota of rest sites includes the last row, and the neighbour rules. Use the StS1 rule: no two elites, shops or rest sites in a row on one path.

### What a `?` turns into

| Result | First `?` of an act | Each time it does not come up |
|---|---|---|
| Fight | 10% | +10% |
| Shop | 3% | +3% |
| Treasure | 2% | +2% |
| Event | the rest, 85% | |

A result that comes up returns to its first chance. Everything resets with a new act. Never an elite.

### Relics

| Source | What it gives |
|---|---|
| Start of the run | the hero's own starter relic |
| Ancient, start of every act | a choice of 1 of 3 strong relics, many with a drawback; they replaced the boss relics of StS1 |
| Elite | 1 random relic, always |
| Treasure | 1 random relic and gold (42-52); the relic can be skipped |
| Shop | 3 relics: 2 random and 1 sold only in shops |
| Events | relics that only events give, sometimes a random one |
| Rest site | the Dig option gives a random relic, only with the Shovel relic |
| Boss | **no relic** |

- Rarity roll: **Common 50%, Uncommon 33%, Rare 17%**. An empty rarity falls through to the next one up.
- A relic comes up once per run; one skipped in a treasure room stays in the pool.
- Relics that only pay off over time are not given in the last act's treasure (not needed with one act).
- Exact shop prices in StS2 were not found. StS1, for orientation: 143-158 / 238-263 / 285-315 gold.
- StS2 has about 300 relics. We take the structure, not the content: own names, texts, effects and art.

## What it means for us

Simulation, 5000 maps, random route, our path algorithm (StS2 quotas on 7 paths; the last rest row is counted on top of the quota):

| On a random route | Now | StS2 act 1 |
|---|---|---|
| Nodes on the map, without the boss | 42 | 65 |
| Arena fights, with the boss | 7.8 | 9.6 |
| Elites | 0.8 | 1.2 |
| Shops, with those from `?` | 0.6 | 0.9 |
| Routes without a shop | 48% | 36% |
| Rest sites | 1.5 | 2.5 |
| Events | 0 | 2.0 |

- **One act** makes a run about a quarter longer. **Three acts** give about 26 arena fights, more than three times the current run.
- The number of shops on the map does not grow, which fits the earlier decision "no more shops on the map".
- Relics per random route in one act: starter + Ancient + 1.2 from elites + 1.1 from treasure = about 4, plus shops and events.
- `MapDifficulty` grows by row: the last rows would reach +130% enemy HP instead of +70%. Hero levels stop at 10 (`State.maxLevel`). Essence is 5 per completed node, so a longer map pays more. **Numbers are the user's balance work;** the plan only marks them.

## Decisions (user, 2027-01-01)

1. **One act** of StS2 act 1 size: 15 rooms and the boss.
2. **An elite gives a choice of 1 of 3 relics**, every time. This differs from StS2 on purpose (there it is one random relic). It replaces the old "elite chest" idea.
3. **Hero growth stays** (Accuracy, Armor), and each hero also gets a starter relic with a different kind of effect.
4. **Deals leave the shop and move to the `?` node** (Glass King, Gambler, Greed): an event offers a deal, the player takes it or walks away. Ancients get their own relics, not the deals.
5. **An elite keeps its 50% chance of a transformation step** (`MapStaticData.eliteMutationChance`), on top of the relic. Otherwise shops would be the only source of transformations, and 36% of random routes have no shop.

## Steps

Each step leaves the game playable. Map first: treasure and `?` are relic sources.

### 1. Map size and quotas (built 2027-01-01)
- 15 rooms and the boss. `MapGenerator` sets the fixed rows, then places a set number of elites, campfires, shops and `?` on random free nodes; the rest are fights. All numbers are in `MapStaticData`; the campfire count does not include the row before the boss.
- Measured on 2000 maps: 5.0 elites, 3.0 shops, 12.0 `?`, 10.9 campfires with the last row, 66 nodes. A random route has 6.9 fights, 1.1 elites, 2.9 `?`, 2.5 campfires, 1 treasure; 40% of routes have no shop node.
- `IconMapTreasure.png` and `IconMapUnknown.png` in `DuskwardArt/UI` were drawn by code to match the set; Astra can redraw them.
- Played in Play Mode by a script from the first row to the win (the hero could not die, so difficulty was not tested).
- [ ] **Balance (user):** `MapDifficulty` still grows by row, so the last fights have +130% HP, +65% damage and +65% kills (it was +70% / +35% / +35%). The hard waves start at row 4 as before. Essence is still 5 per node, so a full run pays 130 instead of 100.
- [ ] Optional: a legend of node types on the map (names are shown only on nodes that can be picked).

### 2. Treasure and `?` (built 2027-01-01)
- `UnknownRoomService`: rolls a `?` when it is opened, by the table above (first chances in `MapStaticData`, each miss adds the same amount). `MapProgress` keeps the misses and every opened room. `MapNode.Type` stays `Unknown`, `MapNode.RoomType` is the real room; a visited `?` shows its real icon.
- `EventState` + `EventScreen`: story, answers with their price and gains, a result page, always a way to walk away. `EventService` writes the numbers from the effects, blocks answers the hero cannot pay for (an event never kills) and does not repeat events until all were seen.
- Six events in `Resources/StaticData/Events`: Wandering Trader, Demon Contract, Wounded Knight, The Wager, Abandoned Shrine, Moonlit Spring. A new event made of existing effects needs only an `EventId` value and an asset; a new effect goes to `EventEffectKind` and `EventService`.
- Deals left the shop: the Demon Contract offers one and does not come up when none are left. The run log has a new choice kind `event`.
- `TreasureState` shows its gold on the same screen; the relic comes in step 3.
- Checked in Play Mode by a script: all six events, treasure, shop and a fight behind `?`.
- [ ] **Balance (user):** all event numbers are first guesses. With deals gone, the shop sells only transformations and one healing potion until relics arrive.
- [ ] Art (Astra): a coloured chest and pictures for the events; they use upgrade icons for now.

### 3. Relic core (built 2027-01-01)
- `RelicStaticData` in `Resources/StaticData/Relics`: name, description (`{value}` and `{second}` are replaced with the numbers), icon, rarity, hero limit, value, price.
- `IRelicService`: `Has`, `GetValue`, `Take`, `GetOffers(count)` (each rolls Common / Uncommon / Rare), `GetOffers(count, rarity)` for a source with its own rarity, `GetCounter` / `SetCounter` for relics that count something. Relics are in `State.relics`; nothing repeats within a run.
- Rarity weights 50 / 33 / 17 in `MapStaticData`. An empty rarity gives the next one up, and the best one left when there is nothing above.
- `RelicRow` (prefab) with tooltips and counters: on the map, in the HUD and on the pause screen. It is not in the Build list (`BuildEntry`): that panel is already tall.
- `RewardScreen` replaced `MutationRewardScreen`: one to three cards, each with its Take button, and an optional Skip. The elite transformation uses it now.
- Checked in Play Mode with 16 temporary relics that existed only in memory.

### 4. Relic sources, as in StS2 (built 2027-01-01)
- Starter relic: `Starter` rarity + `hero` in the relic asset, given by `IRelicService.TakeStarter` when the hero is confirmed.
- Ancient: one node under the first row, always the first stop and not skippable, 1 of 3 (`AncientState`). It is not a completed node: no essence for it.
- Elite: 1 of 3, no Skip; the two not taken stay in the pool. Then the transformation, if its 50% roll came up, as a second page (`EliteRewardState`).
- Treasure: gold first, then one relic with Skip. Shop: two random relics and one of `Shop` rarity.
- Events: Demon Contract can also give the Demon's Eye (20 HP on top of the deal); Abandoned Shrine sells a random relic for 70 gold.
- Boss: none. Campfire Dig comes with the Gravedigger's Spade.
- `RelicOffer` is the shared choice screen; it also writes the `relic` choice to the run log.

### 5. First set of relics
- The list of 32 was approved on 2027-01-01: [relics-draft.md](relics-draft.md). The 25 that need no new mechanics are built.
- Formulas are in `RelicRules`; what happens on the hero in a fight (waves, dash, kills, hits, levels) is in `HeroRelics`.
- Checked in Play Mode by scripts with both heroes: every source, and the fight effects against their expected numbers. Not played by hand.
- [ ] The 7 relics with new mechanics (⚙ in the draft): Storm Bell, Twin Moon, Blood Chalice, Shadow Cloak, Grave Lantern, Gravedigger's Spade, Knight's Signet.
- [ ] **Balance (user):** all relic numbers and prices (60 / 90 / 130, shop relics 80) are first guesses.
- [ ] Art (Astra): relic icons in the Duskward style; they use icons of the UI kit for now.

### Every step
- [ ] Run log: new node types, relics and events as choices (`RunOptions`), field names only added, never renamed.
- [ ] Change `BalanceVersion.Label` whenever numbers or balance logic change.
- [ ] Update `CLAUDE.md` and `game-context.md` with what was built.

## Sources

- Map: https://spire-codex.com/mechanics/map-generation, https://thereplaylab.com/slay-the-spire-2/guides/map-and-pathing, https://spiregenius.com/map/ (7 paths)
- `?` rooms: https://spire-codex.com/mechanics/unknown-rooms
- Relics: https://spire-codex.com/mechanics/relic-distribution, https://slaythespire.wiki.gg/wiki/Slay_the_Spire_2:Relics, https://senseos.gg/guides/slay-the-spire-2/relics-and-potions/
- Ancients: https://mobalytics.gg/slay-the-spire-2/guides/ancients
- StS1 rules and prices: https://steamcommunity.com/sharedfiles/filedetails/?id=2830078257, https://slaythespire.wiki.gg/wiki/The_Merchant
