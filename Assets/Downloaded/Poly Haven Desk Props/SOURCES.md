# Poly Haven desk props (story 005, workstations)

All models and textures are released under CC0 1.0 (see LICENSE.txt) by Poly Haven (https://polyhaven.com/license).
Downloaded with curl from the public Poly Haven API / CDN (https://api.polyhaven.com/files/<id>) at 1k texture
resolution on 2026-12-03. No API requests at runtime. No ZIP archives were used.

| Folder | Source | Authors | Use |
|---|---|---|---|
| desk_lamp_arm_01 | https://polyhaven.com/a/desk_lamp_arm_01 | Yann Kervran, Kuutti Siitonen | not placed (replaced by a procedural lamp after the first test run) |
| binoculars | https://polyhaven.com/a/binoculars | Derek Wight | binoculars on the desk, both towers |
| clipboard | https://polyhaven.com/a/clipboard | ProgrammerOnCoffee | clipboard with paper (tower A), perimeter checklist (tower B) |
| plastic_thermos | https://polyhaven.com/a/plastic_thermos | PierreB3D | not placed (replaced by a procedural thermos) |
| stationery_supplies | https://polyhaven.com/a/stationery_supplies | Mateusz Sadek | not placed (replaced by a procedural pen holder) |

Files kept: `<id>.fbx` (decimated mesh), `<id>_diff_1k.jpg` (base colour), `<id>_nor_gl_1k.jpg` (OpenGL normal),
`binoculars_alpha_1k.png` (unused, kept as delivered).

Modification: the original FBX files were decimated in Blender (Decimate collapse, all parts joined into one mesh,
materials stripped) and saved as `<id>.fbx`; the originals were deleted after conversion. Triangle counts:
desk_lamp_arm_01 26,286 -> 6,000; binoculars 19,248 -> 4,000; clipboard 6,176 -> 2,000; plastic_thermos 5,514 -> 2,500;
stationery_supplies 4,412 -> 2,999. Roughness/metal EXR maps were not downloaded; smoothness and metallic are set as
constants in `Assets/TheLastWatcher/Editor/WorkstationDressing.cs`.
