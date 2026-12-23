# Immune Response

You are a germ invading a body. Survive waves of antibodies and immune cells, collect biomass, evolve, and mutate between waves.

Godot 4.8 (.NET), C#, targeting .NET 10.

## Run
Open the folder in Godot 4.8 .NET and press Play (F5), or run from a terminal:

```
Godot_v4.8-stable_mono_win64.exe --path .
```

**Controls:** WASD, arrow keys, or a gamepad's left stick or d-pad to move. Weapons fire on their own. Menus work with mouse, keyboard or gamepad.

**Esc**, **P** or the gamepad's Start button pauses, and so does switching to another window mid-wave. **F11** toggles fullscreen. Options are saved to `user://settings.cfg`.

## Art
The game uses the cartoon sprites in `assets/cartoon/`, drawn by the Blender Grease Pencil scripts in `tools/concept_art/`. To change one, edit its drawing and re-export everything:

```
blender -b --factory-startup --python tools/concept_art/export_sprites.py
```

The title screen art (logo, large germ and boss) is exported by `tools/concept_art/export_title.py`, run the same way.

For a brand-new sprite, turn on **Mipmaps > Generate** in its Godot import settings. Sizes and naming are in `docs/art-list.md`, and the design sheets are in `docs/concepts/`.

Game logic runs in 640 x 360 units, but everything is drawn at the window's full resolution. The old pixel placeholders still work with `-- --pixel`.

## Layout
| Path | What |
|---|---|
| `data/*.json` | All content: weapons, enemies, bosses, waves, evolutions (level-up picks), mutations (shop items). Balance the game here. A wave with `"boss": "<id>"` is a boss wave: no timer, it ends when the boss dies. |
| `assets/cartoon/*.png` | Cartoon sprites, exported from `tools/concept_art`. |
| `assets/sprites/*.png` | Old pixel placeholders, only used with `--pixel`. |
| `assets/tiles/*.svg` | Vector map art: floor, vessel walls, drifting decor. |
| `tools/make_placeholders.ps1` | Regenerates the placeholder sprites and holds the shared palette. |
| `scripts/Main.cs` | Runs a game: ticks every system and switches phases (wave, evolve, shop, end). |
| `scripts/Entities/` | Player, enemies (pooled, one loop, spatial grid), weapons, projectiles, pickups. |
| `scripts/World/` | Arena (map), wave director (spawning), Fx (damage numbers, pop rings). |
| `scenes/Title.tscn` | First scene: the title screen, which loads `scenes/Main.tscn` on Play. |
| `scripts/UI/` | Title screen, pause menu, settings, HUD, evolution picker, shop, end screen. |

## Palette
| Use | Colours |
|---|---|
| Outline (sprites and map) | `#241133` |
| Germ (player) | `#6fd64a` `#c6ff8a` `#3f9a3a` `#8a3cc8` `#c07af0` |
| Immune cells (enemies) | `#f2f4ff` `#9cc4ff` `#6a86d8` `#bfe6ff` |
| Biomass | `#b6f03c` `#eaff9a` |
| Danger | `#ff4a5a` |
| Bloodstream map | `#5e1626` `#661a2c` `#8a2236` `#a83a52` |

## Autopilot test
This plays the whole run by itself and saves screenshots:

```
Godot_v4.8-stable_mono_win64_console.exe --path . -- --autotest --god --timescale=3 --shots=C:/some/folder
```

Leave out `--god` to test dying. Other options:

| Option | Does |
|---|---|
| `--wave=5` | Start at that wave (5 = boss). |
| `--weapons=spore_cloud,enzyme_beam:2` | Replace the starting weapon; `:N` sets the tier. |
| `--stand` | Germ stands still so enemies walk into weapon range. |
| `--worn=capsule,endospore` | Start with those mutations worn (looks only). |
| `--pixel` | Use the old pixel placeholders (also works without `--autotest`). |
| `--windowed` | Start in a window without changing the saved option (works without `--autotest`). |
| `--burst=0.2` | Take 12 screenshots that far apart (game seconds), then quit. |

## Exporting
The `data/*.json` files are not Godot resources. When creating an export preset, add `data/*.json, assets/tiles/*.svg` to **Resources → Filters to export non-resource files**.
