# Art list

The game's look is thick-ink cartoon art. Sprites live in `assets/cartoon/` and are exported from the drawings in
`tools/concept_art/` by `export_sprites.py`, which also sets every size. Design sheets: `docs/concepts/`.

- 8 texture pixels per game unit (sharp up to 4K). The screen is 640 x 360 units; the camera is zoomed 1.3x.
- Transparent background, ink outline `#241133`.
- Weapons and shots point **right**; characters that lean face **right**. The game rotates and flips them.
- Green and purple belong to the germ, pale blue to the immune system. Red eyes are for bosses only.
- The floor only gets soft tinted lines and drifting cells get dark red outlines; full ink is for characters and walls.
- Surface texture (`surface.py`, applied on export): fine grit on the germ, pearl sheen plus grit on immune cells. Map, weapons and items stay clean, and so do ink lines, eyes and teeth.
- Characters have a living outline (`boil.gdshader`, set up by `Boil.cs`): the ink shifts slightly 7 times a second while faces hold still. Strength is `amount` in `Boil.Apply`.
- A new enemy needs a shadow size in `Shadows` (`Arena.cs`).
- Hitboxes come from `radius` in `data/`, not from the sprites.

| Files | What | Drawn in |
|---|---|---|
| `germ_body`, `germ_body_bald`, `germ_leg_outer`, `germ_leg_inner` | The germ in parts, animated by `GermRig.cs`. Bald is used under antennae. `germ_arm` is a slice stretched along each arm, `germ_hand` sits on each weapon. | `germ8.py` |
| `item_<mutation id>_back` / `_front` | Worn shop items, behind or in front of the body. Same canvas for all, so they line up. | `items.py` |
| `icon_<mutation id>` | Shop card icon for each mutation. | `items.py` |
| `antibody`, `neutrophil`, `macrophage`, `giant_leukocyte` | Enemies and the boss. | `enemies.py` |
| `weapon_*` | The 8 weapons, also used as shop icons. Hand positions are in `Art.cs`. | `weapons.py` |
| `proj_*`, `mine_toxin` | Shots and mines. `proj_antibody` is the boss's shot: keep its red centre so it reads as dangerous. | `export_sprites.py` |
| `map_floor`, `map_wall`, `map_corner` | Arena pieces at 6 texture pixels per unit. The wall and corner are turned round all four sides by `Arena.cs`, which shares their sizes. | `export_map.py` |
| `map_cell`, `map_cell_side`, `map_platelet`, `shadow` | Drifting blood cells, and the shadow under every character (tinted in code). | `export_map.py` |
| `title_logo`, `title_germ`, `title_boss` | Title screen art, shown large at its own size (5 texture pixels per unit). | `export_title.py` |
| `biomass`, `spawn_marker` | Currency drop and the blinking spawn warning. | `export_sprites.py` |

**Adding a shop mutation:** add it to `data/mutations.json`, draw it in `items.py` (`WEARABLES` and `ICONS`), add its id to
`WearOrder` in `GermRig.cs`, then re-export.

Drawn in code, no sprite needed: spore clouds, the enzyme beam, the whip trail, damage numbers, rings.