# Poly Haven forest understory

All models and textures are released under CC0 1.0 (see LICENSE.txt) by Poly Haven (https://polyhaven.com/license).
Downloaded with curl from the public Poly Haven API / CDN at 1k resolution on 2026-12-02. No API requests at runtime.

| Folder | Source | Notes |
|---|---|---|
| shrub_02 | https://polyhaven.com/a/shrub_02 | bush; diffuse + alpha |
| shrub_03 | https://polyhaven.com/a/shrub_03 | low shrub; diffuse + alpha |
| fern_02 | https://polyhaven.com/a/fern_02 | fern; diffuse + alpha |
| dry_branches_medium_01 | https://polyhaven.com/a/dry_branches_medium_01 | fallen branches |
| tree_stump_02 | https://polyhaven.com/a/tree_stump_02 | stump |
| dead_tree_trunk | https://polyhaven.com/a/dead_tree_trunk | fallen log |
| forest_leaves_04 | https://polyhaven.com/a/forest_leaves_04 | fallen-leaf terrain layer (Diffuse, ARM, normal GL) |

Modification: the original FBX files (up to 100k triangles) were decimated in Blender 
(Decimate collapse) into `<name>_LOD0.fbx` (2.4k-4k triangles) and `<name>_LOD1.fbx` (30% of LOD0) so they can be
GPU-instanced in a 60 fps forest. The original FBX files were deleted after conversion; re-download them from the
links above if needed. Source triangle counts: shrub_02 27k, shrub_03 8k, fern_02 6k, dry_branches 17k, stump 62k, trunk 102k.
