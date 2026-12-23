# Art list

The game's look is thick-ink cartoon art. Sprites live in `assets/cartoon/` and are exported from the drawings in
`tools/concept_art/` by `export_sprites.py`, which also sets every size. Design sheets: `docs/concepts/`.

- 8 texture pixels per game unit (sharp up to 4K). The screen is 640 x 360 units; the camera is zoomed 1.3x.
- Transparent background, ink outline `#241133`.
- Weapons and shots point **right**; characters that lean face **right**. The game rotates and flips them.
- Green and purple belong to the germ, pale blue to the immune system. Red eyes are for bosses only.
- Hitboxes come from `radius` in `data/`, not from the sprites.

| Files | What | Drawn in |
|---|---|---|
| `germ_body`, `germ_body_bald`, `germ_leg_outer`, `germ_leg_inner` | The germ in parts, animated by `GermRig.cs`. Bald is used under antennae. Arms are drawn in code. | `germ8.py` |
| `item_<mutation id>_back` / `_front` | Worn shop items, behind or in front of the body. Same canvas for all, so they line up. | `items.py` |
| `icon_<mutation id>` | Shop card icon for each mutation. | `items.py` |
| `antibody`, `neutrophil`, `macrophage`, `giant_leukocyte` | Enemies and the boss. | `enemies.py` |
| `weapon_*` | The 8 weapons, also used as shop icons. Hand positions are in `Art.cs`. | `weapons.py` |
| `proj_*`, `mine_toxin` | Shots and mines. `proj_antibody` is the boss's shot: keep its red centre so it reads as dangerous. | `export_sprites.py` |
| `title_logo`, `title_germ`, `title_boss` | Title screen art, shown large at its own size (5 texture pixels per unit). | `export_title.py` |
| `biomass`, `spawn_marker` | Currency drop and the blinking spawn warning. | `export_sprites.py` |

**Adding a shop mutation:** add it to `data/mutations.json`, draw it in `items.py` (`WEARABLES` and `ICONS`), add its id to
`WearOrder` in `GermRig.cs`, then re-export.

Drawn in code, no sprite needed: arms, spore clouds, the enzyme beam, the whip trail, damage numbers, rings.