# Art list

Every sprite in the game is a placeholder PNG in `assets/sprites/`. To replace one, draw it in Aseprite or PixelLab
and save it over the file with the **same name and size**. Godot picks it up the next time the project is opened.

- Game resolution is 640 × 360, scaled up by whole numbers (2× window, 3× at 1080p), so draw at the sizes below.
- Transparent background. Leave about 1 px of empty space around the edge.
- Outline colour `#241133` (dark plum) ties everything to the vector map. Palette: see `tools/make_placeholders.ps1`.
- Weapon sprites point **right** (the game rotates them toward the target).
- If you change a size noticeably, say so: hitboxes may need adjusting.

## Player
| File | Size | Notes |
|---|---|---|
| `germ_bacterium.png` | 16 × 16 | The player germ. Faces right (flipped automatically). |

## Enemies and boss
| File | Size | Notes |
|---|---|---|
| `antibody.png` | 12 × 12 | Y-shaped antibody, swarm enemy. |
| `neutrophil.png` | 14 × 14 | Charger (turns red and shakes before charging). |
| `macrophage.png` | 24 × 24 | Slow tank. |
| `giant_leukocyte.png` | 48 × 48 | Boss. Lumpy edges, lobed nucleus. |
| `proj_antibody.png` | 7 × 7 | Boss ring shot. Keep the red centre so it reads as dangerous. |

## Weapons (orbit the germ)
| File | Size | Weapon |
|---|---|---|
| `weapon_toxin_spitter.png` | 9 × 9 | Toxin Spitter |
| `weapon_spike_protein.png` | 12 × 5 | Spike Protein (melee thrust) |
| `weapon_spore_cloud.png` | 10 × 10 | Spore Cloud |
| `weapon_enzyme_beam.png` | 12 × 5 | Enzyme Beam |
| `weapon_toxin_mine.png` | 9 × 9 | Toxin Mine |
| `weapon_flagellum_whip.png` | 12 × 5 | Flagellum Whip |
| `weapon_virion_swarm.png` | 9 × 9 | Virion Swarm |
| `weapon_cell_burst.png` | 10 × 10 | Cell Burst |

## Player projectiles and hazards
| File | Size | Used by |
|---|---|---|
| `proj_toxin.png` | 6 × 6 | Toxin Spitter glob |
| `proj_spore.png` | 6 × 6 | Spore Cloud (flies in an arc, then bursts) |
| `proj_virion.png` | 5 × 5 | Virion Swarm (spins toward enemies) |
| `proj_burst.png` | 5 × 5 | Cell Burst glob |
| `mine_toxin.png` | 8 × 8 | Toxin Mine on the ground (blinks when armed) |

Drawn in code, no sprite needed: spore clouds, the enzyme beam, the whip swing trail, damage numbers, rings.

## Pickups and UI
| File | Size | Notes |
|---|---|---|
| `biomass.png` | 7 × 7 | Currency/XP drop. Also the biomass icon in the HUD and shop. |
| `spawn_marker.png` | 7 × 7 | Blinking red X where enemies are about to appear. |
