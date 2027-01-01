# UI design backlog

Findings from a full UI review on 2026-11-16 (every screen walked in Play Mode and screenshotted).
Tick items off or delete them as they are done.

Done on 2026-11-17: canvas scaling (Menu, LoadoutSelect, Win, GameOver → Scale With Screen Size 1920×1080, match 0.5), essence reward text on Win / Game Over, "YOU ARE WIN" → "VICTORY".

## Where the UI lives

| Screen | Asset | Script | Canvas scaler |
|---|---|---|---|
| Main menu | `Assets/Scenes/Menu.unity` | `MenuUI` | 1920×1080, match 0.5 |
| Heroes (hub before every run) | `Assets/Scenes/LoadoutSelect.unity` | `LoadoutSelectUI`, `CharacterPanel`, `RoleButton` | 1920×1080, match 0.5 |
| Meta upgrade tree | `LoadoutSelect.unity` → `LoadoutSelectUI/MetaUpgradeScreen`, node prefab `Assets/Resources/UI/MetaUpgradeNode.prefab` | `MetaUpgradeScreen`, `MetaUpgradeNodeView` | (same canvas) |
| Map | `Assets/Scenes/LevelMap.unity`, `Resources_moved/Map/MapNode.prefab` | `MapView`, `MapNodeView` | 1920×1080, match 0 |
| HUD | `Resources_moved/Hud/Hud.prefab` | `HudUI`, `HPBar`, `StaminaBar` | 1920×1080, match 0 |
| Pause + Settings | `Resources_moved/UI/PauseScreen.prefab` | `PauseUI`, `SettingsScreen` | 1920×1080, match 0 |
| Choose Upgrade | `Resources_moved/UI/UpgradeScreenCanvas.prefab`, card `Assets/Resources/UI/UpgradeButton.prefab` | `UpgradeScreen`, `UpgradeButton` | 1920×1080, match 0.5 |
| Shop | `Resources_moved/UI/ShopScreenCanvas.prefab`, card `Assets/Resources/UI/ShopItem.prefab` | `ShopScreen`, `ShopItem` | 1920×1080, match 0.5 |
| Campfire | `Resources_moved/UI/CampfireScreen.prefab` | `CampfireScreen` | 1920×1080, match 0.5 |
| Win / Game Over | `Resources_moved/UI/WinScreen.prefab`, `GameOverScreen.prefab` | `WinUI`, `GameOverUI` | 1920×1080, match 0.5 |

All screen canvases are Scale With Screen Size now (match 0 vs 0.5 only differs on non-16:9 aspect ratios). Enemy health-bar canvases are world-space; `Curtain` is a full-screen fade and stays Constant Pixel Size.

UI kit: `Assets/Layer Lab/GUI Pro-FantasyRPG/ResourcesData/` (sprites under `Sprites/Component/`, font `Fonts/Alata-Regular SDF.asset`). Third-party — use its assets, do not edit them.

## Priorities (suggested order)

1. ~~Canvas scaling~~ — done.
2. ~~Show the essence reward~~ — done; replaced on 2026-11-23 by a run summary (see Win / Game Over).
3. ~~In-combat HUD readability~~ — done 2026-11-17 (see "Style reference" below; `HudUI` now sizes bar fills via anchors instead of `fillAmount`, which also fixed the HP bar never shrinking).
4. **One visual style.** Four styles are mixed: flat cartoon purple (Menu, Heroes, Pause, Game Over), teal/gold "book" (Choose Upgrade), realistic painted art (Shop, Campfire), dark ink map — all over a lime pixel battlefield. **Chosen base (2026-11-17): dark purple + gold accent** (Heroes/Pause look). Converted on 2026-11-17: every screen (HUD, Menu, Heroes, Meta tree, Map, Choose Upgrade, Shop, Campfire, Pause, Settings, Win/Game Over); painted backgrounds kept under a purple dim. Only small follow-ups remain in "Per screen".

### Style reference (dark purple + gold)

Frames come from Astra's sheet `Assets/DuskwardArt/UI/Frames.png` (since 2026-12-24, drawn at 2x, 200 pixels per unit). Every frame is one piece with its own fill: white Image colour, no separate `Bg` / `Border` pair (the old kit children are disabled). Kit sprites remain only in the settings background, the map highlight and top fade, and the hero stat bars.

| Role | Value |
|---|---|
| Card (Upgrade / Shop / Campfire) | `CardStat` or `CardPerk` with a `Moon` child (64 px, centre 14 px above the top edge) → `IconSlot` (144-150) with a 104-110 icon → `ButtonGold` 228x62, text 26, brown `(0.592, 0.208, 0.016)`. Disabled gold buttons: `disabledColor` `(0.74, 0.70, 0.74, 1)`. Back of the card: `CardBack` |
| Plate / panel | `Plate` up to 100 px high, `Panel` above that. Dark secondary button: `ButtonDark`; round buttons, slider and switch handles: `ButtonRound` |
| Bar | `BarFrame` (includes the dark inside, so it goes UNDER the fill) → `BarFill` (white, tinted; Sliced, inset 4px) |
| Map node / divider | `NodeRing` tinted by state over `NodeFill` tinted by type (`NodeFill` was made white on import, Astra drew it plum); `Divider` under section titles |
| Icons | `Assets/DuskwardArt/UI/Icons*.png` (208 px cells, mipmaps on). Coloured: keep the Image white and `preserveAspect` on; only `IconsMap` is white and tinted by state. On a gold button an amber icon gets lost: tint it brown. Hero stat rows use the icon colours (health red, stamina green, speed gold) |
| Accent / headings | gold `(0.965, 0.882, 0.612)`, orange-gold fill `(0.98, 0.69, 0.216)`, panel `(0.224, 0.204, 0.255)` |
| Gotchas (editor scripting) | Setting `TMP_Text.font` on an object in an open **scene** from editor code may not persist — set `m_fontAsset` / `m_sharedMaterial` through `SerializedObject` and re-check after reopening the scene. Prefab contents (`LoadPrefabContents`) were not affected |
| Gotchas | Kit frame/border sprites (`Switch_Bg_White_Border`, `Listframe_01~02_Border`, `SlotFrame_Circle_White_Border`) are **solid shapes**, not rings: put the border underneath and the dark fill on top, inset 2px. The project renders UI in linear colour space, so a "nearly opaque" dim (alpha 0.95) still visibly leaks bright text — use alpha 1 when the screen behind must disappear |
| Fonts on the battlefield | `Alata-Regular-Outline 28 SDF` (small), `Alata-Regular-Outline 50 SDF` (headings) |
5. ~~Fonts~~ — done 2026-11-17. Two families now: **Alata** (body, buttons, numbers; `Alata-Regular-Outline *` variants on the battlefield, incl. damage numbers) and **Cinzel** (display: screen and section titles only). Lora, MedievalSharp and LiberationSans are no longer used by any scene/prefab. Note: TMP's default font in `TMP Settings` is still LiberationSans (third-party folder, left alone) — new TMP objects must get Alata assigned by hand.

## Per screen

**Menu** — done 2026-11-17: working title **Duskward** (Cinzel text, kit logo images disabled), "PLAY", labelled round Settings / Quit buttons. Settings is now its own prefab `Resources_moved/UI/SettingsScreen.prefab`, nested in `PauseScreen` and instanced in the Menu scene (`MenuUI.settingsScreen`).

**Heroes (LoadoutSelect)** — done 2026-11-17: slots without a hero (`HeroTypeId.Unknown`) are hidden by `LoadoutSelectUI` (a slot shows up once its `heroTypeId` is set), the first hero is pre-selected, stat bars show the real value (`StatBar.valueText`) with reference maxima tuned in the scene, hero descriptions rewritten.

**Map** — restyled 2026-11-17 (round kit nodes 96 px: ring `SlotFrame_Circle_White_Border` tinted by state + inner `SlotFrame_Circle_White_Bg`, gold `FocusGlow` and a type caption only on available nodes; "LVL n" / "LOCKED" labels removed; palette edge colours; light purple tint; HUD-style balance plate). `MapNodeView` no longer builds visuals in code — the hierarchy lives in `MapNode.prefab`.
- The map is a vertical `ScrollRect` (10 rows) with a `TopFade` hint. Since 2026-11-23 `MapView` glides (unscaled time) after every render so the lowest available row sits at `focusViewportFraction` (0.35) of the viewport.

**Pause** — done 2026-11-17: purple dim (alpha 0.9) over the frozen game instead of the opaque panel, Cinzel title, Continue is a big gold button, Settings / Restart / Give Up are a row of smaller round buttons. The HUD is hidden while paused (`HudUI.SetVisible` toggles only its Canvas — `PauseInputHandler` lives on the HUD object and must keep running).

**Settings** — done 2026-11-17 (in `SettingsScreen.prefab`, so Pause and Menu both get it): resolution dropdown restyled as a framed dark plate with a gold arrow and a dark list with gold hover/scrollbar; right column tightened so Stats clears the bottom edge; SFX uses the sword icon (`function_icon_sword_2`); Cinzel title.

**Choose Upgrade** — done 2026-11-17 (purple dim over the paused game, kit `CardFrame_01` cards: grey frame for stats, purple frame + corner decor + "PERK" tag for perks via `UpgradeButton.perkFrame/statFrame`, whole card is the click target, gold Reroll with coin). All 11 perks use label-free icons from `Assets/500FreeSkillIcons/Icons`; stat upgrades keep the labelled icons since their labels match. Description box is 80 px with auto-size down to 13. Stamina upgrades renamed on 2026-11-23 (`+100 max stamina`, `+20 stamina regen`).

**Shop** — restyled 2026-11-17 (painted background kept under a purple dim, opaque kit cards with an icon slot, coin + gold price that turns red only when unaffordable and hides the coin when SOLD, gold Buy / Leave buttons, balance plate like the HUD; `[Upgrade]` prefix removed from the three `itemName`s). Remaining:
- (Descriptions for all stat upgrades and shop items were filled on 2026-11-17 from what the code actually does; shop cards grew to 460 px to fit them.)

**Campfire** — done 2026-11-17 (background stretched 16% past the right/bottom edge so the Gemini watermark is off-screen, light purple dim, kit cards like the Shop, gold buttons, reward button "Get" → "Continue"; the rest label shows the real heal % incl. the `CampfireWarmth` meta upgrade). Since 2026-11-23 the reward card switches to the purple perk frame + "PERK" tag for perks (`CampfireScreen.upgradePerkFrame/upgradeStatFrame`).

**Win / Game Over** — done 2026-11-17: HUD hidden (via `IGameFactory.Hud`), purple dim 0.9, Cinzel title (Victory: white `LineTextFrame_06_White_Glow` + `_White_Line` tinted gold; Game Over: red `LineTextFrame_06_Demo`), "Play Again" is the primary gold button, Menu a smaller dark one below. Since 2026-11-23 a `RunSummary` plate (`RunSummaryView`) shows nodes cleared (+ "NEW BEST!" badge), essence earned and total with gem icons; `IMetaProgressService.CompleteRun` returns the `RunSummary`.

**Meta upgrade tree** — restyled 2026-11-17 (gold buy button with essence gem, `statusText` shows MAX / branch requirement instead of a dead button, Cinzel title and branch headers, framed dark branch panels and nodes, essence plate like the HUD balance).

## Playtest feedback (2026-11-29)

Full list with context: "Playtest feedback (2026-11-29)" in `docs/gameplay-backlog.md`. UI parts:

- ~~**Choose Upgrade:** card flip~~: fixed 2026-11-29 (`CardTwoSidedUI` replaces Feel's `MMTwoSidedUI`, whose initial side is inverted).
- **Choose Upgrade animations** (done 2026-11-29):
  - The cards land face down and flip one by one, left to right. Inspector fields on `UpgradeScreen`: `flipInterval` 0.65, `firstFlipDelay` 0.3, `dealStagger` 0.05.
  - Each card sits in a runtime `CardRig` with `UpgradeCardAnimator`, so its motion never fights the card's own Feel flip, which animates the card root. The rig adds: a deal-in (fade, scale 0.6→1 with overshoot, tilt); a wobble 0.3 s before the flip (timed from `UpgradeButton.FlipStartDelay`); on reveal a scale punch plus a glow burst behind the card (gold for stats, larger and purple for perks); a hover lift with the other cards dimmed; a press squash.
  - `CardBack` is pre-mirrored (scale x −1), because the back shows while the card's scale is negative.
  - Open:
    - press is untested (it needs a real mouse);
    - the glow slightly overlaps the neighbour card;
    - the Feel `Horizontal Position Swap` shifts a flipping card ~150 px onto its neighbour (pre-existing; offered to reduce or remove it).
- **Pause:** split the screen: menu on the left, the player's build on the right (done 2026-12-24: perks with pick counts and transformations; still open: totals of stat upgrades and shop items).
- **HUD:** ~~stamina "exhausted" state~~ (done 2026-11-29: the fill turns `_staminaExhaustedColor`); maybe a compact perk strip.
- ~~**Damage numbers:** rotating colours on plain hits~~ (done 2026-11-30, user request): plain hits are white, crits stay red and big, Miss/Block grey; colour only for elements (fire orange, frost light blue, poison purple) and heals (green "+N"). Colours are inspector fields on the `DamageNumber` prefab; the kind comes from `DamageNumberKind`.
- **Slowed hero:** shown only by the `Chilled` particles around the hero (Caster trap, 2026-11-30). No HUD icon: the user decided the particles are enough (2026-12-24).

- [ ] **Own icons** (2026-12-24), same style and cell size as `IconsUpgrades.png` / `IconsWeapons.png`. Borrowed for now:
  - transformations: Whirlwind (uses Wide Swing), Arrow Rain (uses Multishot);
  - deals: Glass King, Gambler, Greed (use upgrade icons and the coin);
  - all 25 relics (2027-01-01): icons of the Layer Lab kit, set in `Resources/StaticData/Relics`. Seven more relics are planned, see `relics-draft.md`: one sheet for all 32;
  - events: the six events use upgrade icons, and the treasure screen needs a coloured chest;
  - map nodes: `IconMapTreasure`, `IconMapUnknown` and `IconMapAncient` were drawn by code to match the set, a redraw is optional.
- [ ] **Shop with six cards** (2027-01-01): the row is scaled to 0.84 in `ShopScreenCanvas.prefab` to fit 1920 px, so long transformation texts are small. Check how they read, and 4:3 screens.
- [ ] **Demon Contract, second answer** (2027-01-01): its price and gains take two lines and the relic's name breaks away from its text. Could be one line per effect.
- [ ] Optional: a legend of node types on the map (names are shown only on nodes that can be picked).

## Other notes

- Feel gotcha (cause of the old "cards don't flip" bug): an `MMF_Player` with `AutoChangeDirectionOnEnd` keeps its current `Direction` in the prefab. If it gets saved as `BottomToTop`, the autoplay runs the sequence backwards. Keep `Direction = TopToBottom` in prefabs.

## How to review screens through Unity MCP

- Open `Assets/Scenes/Initial.unity`, enter Play Mode, then set `Application.runInBackground = true` via `execute_code` — otherwise frames barely advance while the Editor is unfocused.
- Jump between screens with `AllServices.Container.Single<IGameStateMachine>().Enter<TState>()` (`PauseState`, `UpgradeState`, `ShopState`, `CampfireState`, `GameOverState`, `MenuState`); click buttons with `button.onClick.Invoke()`.
- Screens load asynchronously: take the screenshot one call after entering the state. Use `manage_camera` `screenshot` without a camera (overlay canvases are only captured in Play Mode).
- `GameOverState` / `WinState` call `CompleteRun` and write the `MetaProgress` PlayerPrefs key — back it up before and restore after.

## Visual direction and playtest follow-up (2026-12-19, design only)

Companion to the first-minute entry in gameplay-backlog.md. Extend the existing Pause / HUD proposals. All future screens are illustrative. No runtime changes, prefab replacement or new game logic in the design pass.

### Observed in two runs

- [x] Starting gold showed as 0 in the arena HUD until the first pickup. Fixed 2026-12-23: `HudUI.Construct` never refreshed the balance.
- [x] Talon looked like the knight with a sword. Not a Play Again bug: every hero shared the look of the player prefab. Fixed 2026-12-23 with `HeroStaticData.look` + `HeroAppearance` (HeroEditor parts). Still open: a Duskward-style Talon and a bow shot animation (the animator stays in the Melee1H stance, because sword damage comes from the Slash clip). Update 2026-12-23: concept drawn, see "Session handoff (2026-12-23)" in `gameplay-backlog.md`.
- [x] Solid blue between screens. Fixed 2026-12-23: it was the default camera colour of the empty `Initial` scene, seen for ~0.6 s on restart. All cameras now clear to deep plum #241C30 (covered by `SceneAndPauseTests`).
- [x] The right stats list overlapped enemies. Moved to the pause screen 2026-12-23 (`PauseStatsPanel`, menu left, stats right). The Stats switch in Settings and `SettingsData.stats` are gone (old saves still load). Perks and transformations added 2026-12-24.
- [ ] Medium. Reconcile map, hero select and result screens with the same type scale, button states, frames and icon language.

### Duskward art direction

- Use the world map as the anchor. Ink silhouettes, layered violet fog, warm lanterns and a crescent or compass rose. Preserve the cartoon hero silhouettes. Keep decorative lines at panel edges and out of combat.
- Keep Cinzel headings and Alata text. Start with deep plum #241C30, ivory #F5EBD2, gold #F6E19C and amber #FAB037 for the primary action. Reserve red for danger/health, mint for stamina and cyan for essence. Pair colour with symbols and labels.
- [ ] Start with a standalone 1920x1080 pause concept. Left side holds Continue, Settings, Restart and Give Up. Right side holds hero, gold, HP, stamina, relevant damage/cooldown, movement, stat upgrades, perk pick counts and items. Mock empty, stacked and overflow states. Sample values only.
- [ ] Pair with an unobstructed combat mockup. Keep HP/stamina top left, wave/kills/XP top centre, gold top right, ability cooldowns bottom right. Move detailed stats into Esc in the mockup. Include a thin hero outline, subtle light at the feet and dash direction cue. Test against a dense pack and hazard circles.
- [ ] Show sword trails, clearer arrow impacts, distinct critical hits and a multi-kill accent as separate effect studies. Keep hit flashes short and preserve enemy tells. Draw a recognisable silhouette and projectile or trail for each of the six proposed weapon forms.
- [ ] (Kills, fight time, wave and killer are in the game since 2026-12-24; damage dealt is not.) Mock results with kills, damage dealt, survival time and cause of death alongside nodes and essence. Include a zero-reward first death. Mark unavailable metrics as future data.
- [ ] Apply the same style to hero selection, map events, upgrades and curses, shop, campfire, meta tree, settings, loading and victory/defeat. Include locked, hovered, focused, disabled and unaffordable states.
- [ ] Assemble standalone previews with dummy data outside Assets. Review at 16:9, 16:10, 4:3 and ultrawide, including small text and long labels. Hand off icons, sliced frames, spacing and interaction notes separately. Integration requires a separate task.
