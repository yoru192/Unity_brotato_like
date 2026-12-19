# Duskward · interactive UI study

Open [index.html](index.html) in a recent desktop browser with the full repository checked out. No server, package installation or Unity import is required. Use a landscape window.

- Esc or Continue switches between pause and a static combat view.
- The arrows under the inventory or the keyboard arrows cycle through three example builds.
- Hover or focus an illustrated slot for a description. In combat, Q previews the cooldown.
- Settings controls the example data. Restart and Give Up simulate their flows locally. Reload to reset.

The knight, values and inventory here are illustrative. The camera crop uses the existing combat-horde.jpg as a backdrop. Cinzel comes from the project, with a system sans fallback for the body until Unity's Alata SDF is bound.

## Artwork

- valley.jpg is a 1122 × 1402 portrait plate with room for the menu. Keep the knight and crescent visible when cropping.
- relics.jpg is a 1536 × 1024 atlas. Slice as 512 × 512 from the upper left. The first row contains Wide Swing, Vampirism and Multi Shot. The second holds the boots, pendant and tonic. These cells have dark backgrounds.
- kit.css contains panel, button, meter and inventory styling. preview.js contains only dummy state. Keep gameplay integration separate.
