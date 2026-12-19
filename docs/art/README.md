# Duskward visual handoff

The approved pause concept sets the visual direction. The illustration is a reference, not a flattened interface to ship. Keep text, fills, icons and hit targets independent. Work in docs/art for studies. Integration into Unity is a separate review.

## The journey

The distant castle ties the screens together. Show it across the valley at dusk on the title screen, through the mist at each rest stop and in morning light on victory. An extinguished lantern marks defeat. Preserve the world map's inked contours and the heroes' simple silhouettes. The brightest shape in combat should identify the player or an immediate threat.

## Pause study at 1920 x 1080

| Region | Layout | Behaviour to illustrate |
| --- | --- | --- |
| Landscape | Full bleed with the castle in the left half, cool mist behind the controls | Keep the horizon readable behind the menu. Allow cropping at the outer edges. |
| Menu | Left 46%, 80 px inset, crest and title above four aligned buttons | Continue gets initial focus. Settings, Restart and Give Up stay secondary. Use a visible focus ornament. |
| Build | Right 50%, 48 px outer margin, deep plum with fine engraved corners | Keep name, class, balance, HP and stamina fixed. Let the lower content scroll. |
| Details | One label and right-aligned value per row | Show class-relevant damage, cooldown in seconds and speed first. Preserve access to all modifiers. |
| Inventory | Perks with stack counts, items and a future weapon form | Check empty, full and overflow layouts. Empty slots are illustrative and do not define capacity. |

Use Cinzel for headings and Alata for body and numbers. Start with 56 / 36 / 26 px for title, section and body. Keep numeric alignment stable when values change. Use 8 px spacing increments. See [palette and screen checklist](../ui-design-backlog.md#visual-direction-and-playtest-follow-up-2026-12-19-design-only).

## Production order

1. Draw separate panel corners, stretchable frames, primary and secondary controls, bars, perk slots, tooltip and focus states. Export transparent artwork without text. Document slice margins.
2. Pair the pause composition with a minimal combat HUD. Review a crowded fight, low health, exhausted stamina and a long build at small resolution.
3. Apply the approved pieces to loadout, map, level-up, shop, campfire, meta progression, settings, loading and results.
4. Review class silhouettes, weapon forms and effect studies separately from balance changes.

Preview with sample data. Keep existing scenes, prefabs, settings, saves and game code untouched. Coordinate bindings and merge with the gameplay maintainer.

## Unity preview (2026-12-19)

Open Assets/ArtPrototype/DuskwardPreview.unity by itself and press Play. Continue and Pause swap the two layouts. Click perk and item icons for example descriptions. Back closes each dialog. Settings, Restart and Give Up only open example panels. No save or game services are called.

The Canvas uses a 1920 x 1080 stage, Unity UI, Alata and Cinzel TMP assets. Toggle the Pause and Combat HUD children of Stage to edit either layout. The combat background is a cropped still. The fixed 16:9 stage can letterbox. All values are samples. The scene is excluded from Build Settings and uses persistent button events only. The keyboard shortcuts and build presets in the browser study are not wired in Unity.

For integration, bind the real pause handler, balance and stat services, reflow slots with inventory size, and replace the still with the active arena. Review these changes separately before connecting destructive actions.

### Web parity pass

The Unity scene now uses Gilt.png for panel edges, clipped buttons, stat symbols and meters. Use the chevrons below Items to switch First steps, Moonrise and Last stand. Health, stamina, gold, combat counters and inventory are sample values for each preset. Continue and Pause are clickable. Keyboard shortcuts, timed ability cooldowns and hover tooltips remain specific to the browser study. In Unity, click the icons to inspect their descriptions.
