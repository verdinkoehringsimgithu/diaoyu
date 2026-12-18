If this free sample helps your game, a quick rating on itch.io helps this tiny shop a lot:
https://vrutabhuta.itch.io/deep-lure-3d-free-sample
(open the page and leave a star rating - it takes 10 seconds)
Want everything? The full pack: https://vrutabhuta.itch.io/deep-lure-3d

------------------------------------------------------------

# DEEP LURE 3D - Fishing, Boats & Lakeside Kit v1.0

52 game-ready 3D models, each with LOD0 + LOD1, PBR textures, and glTF / FBX / Blender files.

## Contents
- **30 fish** (Fish\ + Mythic\), real-world lengths, 0.22 m to 4.5 m
  - Freshwater (6): Bass, Bluegill, Perch, Pike, Trout, Gold Koi
  - Saltwater (13): Albacore, Amberjack, Barracuda, Bonito, Grouper, Mackerel, Mahi-mahi, Mullet, Sablefish, Sea Bass, Snapper, Tuna, Wahoo
  - Big game (4): Marlin, Sailfish, Swordfish, Shark
  - Deep sea (3): Angler, Viperfish, Squid
  - **Mythic (4)** (Mythic\): Glowfin, Crystal Carp, Mistcat, Leviathan
- **6 boats** (Boat\) with waterline origins and drafts: Rowboat 3.6 m, Skiff 4.3 m, Center Console 7.0 m, Cabin Console 7.5 m, Sportfisher 14 m, Luxury Yacht 16 m
- **3 fishermen** (Char\): **1 rigged** (15-bone R15-style skeleton, A-pose, **no animations included**) + 2 static variants (bibs, sweater)
- **1 fishing rod** (Prop\)
- **12 lakeside props** (Env\): Boulder, Rock Stack, Cabin, Campfire (with log benches), Dock (section + lamp), Lily Pads, Pine, Spruce, Twisted Pine, Reeds, Stone Lantern, Market Stall

Layout: `DeepLure3D\<Category>\<Name>\DL3D_<Category>_<Name>.glb / .fbx / .blend` + `textures\`.

## Formats
- **.glb** - LOD0 + LOD1 in one file. Textures embedded.
- **.fbx** - same content, exported with Blender defaults; textures are NOT embedded, they sit in `textures\` next to the file (keep the folder structure).
- **.blend** - Blender scene with both LODs, materials (textures linked relatively to `//textures/`) and, for the rigged Fisherman, the armature.
- **textures\** - PNG. `BaseColor` + `ORM` (R = occlusion, G = roughness, B = metallic). The rigged Fisherman has a BaseColor map only.

## Conventions
- Real-world scale in **metres**.
- Blender: **Z up, +Y forward** (fish head / boat bow / fisherman face point +Y). glTF files are exported Y-up as per the glTF spec (Blender +Y becomes glTF -Z; importers handle this).
- **Fish: origin = centre of the bounding box** (they swim; they are not at a floor). **Boats: origin = waterline** (Z = 0 is the water surface; the hull sits its draft below 0). **Everything else: origin at the footprint centre on the ground** (Z = 0).
- Transforms applied. One mesh per LOD, named `DL3D_<Cat>_<Name>_LOD0` / `_LOD1`. Rigged fisherman: armature `DL3D_Fisherman_Rig`.
- LOD1 = ~25 % of LOD0 triangles.

## Poly budgets (LOD0 / LOD1)
| Group | LOD0 | LOD1 | Textures |
|---|---|---|---|
| Fish, small and medium (24, incl. 3 Mythic) | ~6,000 | ~1,500 | 1024 |
| Marlin, Sailfish, Swordfish, Shark, Squid, Leviathan | ~9,000 | ~2,250 | 2048 |
| Rowboat, Skiff | ~10,000 | ~2,400 | 2048 |
| Center / Cabin Console | ~15,000 | ~3,650 | 2048 |
| Sportfisher, Luxury Yacht | ~19,500 - 19,800 | ~4,750 | 2048 |
| Fisherman (rigged) | ~14,950 | ~3,700 | 2048 |
| Fisherman bibs / sweater (static) | ~11,950 | ~2,600 - 3,000 | 2048 |
| Fishing rod | ~5,900 | ~1,300 | 1024 |
| Boulder, Rock Stack, Lily Pads, Campfire | 3,000 - 6,000 | 730 - 1,500 | 1024 |
| Reeds, Stone Lantern, Dock, Market Stall, Cabin | 8,000 - 15,000 | 2,000 - 3,750 | 2048 |
| Pine, Spruce, Twisted Pine | ~24,000 | ~5,950 | 2048 |

## Engine import notes
**Unity** - drop the folder in Assets. Use the .fbx or .glb (glTF needs a package such as glTFast). Check the imported size (a Bass should be ~0.5 m long), then assign textures: BaseColor to Albedo. ORM is a packed map (R/G/B = AO/Roughness/Metallic); Unity's HDRP Mask map needs a channel repack, Standard/URP need the channels split. Use a LOD Group with LOD0 and LOD1 objects. Rigged Fisherman: Rig > Animation Type Humanoid or Generic (bone names are R15-style: LowerTorso, UpperTorso, Head, Left/RightUpperArm ...). No animation clips are included - use your own or retarget.
**Unreal** - Import .fbx (or .glb with the Interchange glTF importer). Models are authored in metres (1 UU = 1 cm); if the size looks wrong, set the import Scale to 1 and verify against a known piece. Connect BaseColor and ORM (R = AO, G = Roughness, B = Metallic - matches UE's ORM convention). The Fisherman imports as a Skeletal Mesh with a 15-bone skeleton and no animation sequences.
**Godot 4** - Use the .glb: drag into res://, it imports as a scene (LOD0 and LOD1 are separate MeshInstances - hide LOD1 or wire up visibility ranges / Godot's automatic LOD). Textures are embedded. The Fisherman imports with a Skeleton3D and no animations.
**Roblox** - Import the .fbx (or .glb) through Studio's 3D Importer / Asset Manager. The rigged Fisherman's 15 bones use R15-style names (LowerTorso, UpperTorso, Head, LeftUpperArm, LeftLowerArm, LeftHand, RightUpperArm, ..., LeftUpperLeg, LeftLowerLeg, LeftFoot, ...), but it is a **custom skinned mesh, not a stock R15 rig**: no animations are included and you will need to bind it to your own animation setup (or use it as a static/anchored model). Meshes are 3,000 - 24,000 triangles; Roblox's per-MeshPart limit is currently 20,000 triangles, so these LOD0 meshes exceed it: **Pine (23980), Spruce (23987), TwistedPine (23990)**. Use their LOD1 mesh (~5,900 tris) or decimate. Everything else is under 20k at LOD0 (check Roblox's current limits and your experience's performance budget; a Luxury Yacht and Sportfisher are ~19.8k and ~19.5k). Roblox also downsizes textures above its image limit (currently 1024 px for most uploads) - the 2048 maps will be resampled.
**Blender** - open the .blend, or import the .glb/.fbx.

## Known limitations (honest notes)
- All models come from **image-to-3D generation** (TRELLIS.2 from AI reference pictures). Detail is mostly baked into the texture; close-ups can look soft or lumpy.
- **Thin lure stalks** (Angler's lure, Viperfish's dorsal filament) are thin and spiky; they can look rough in close-up.
- The **fishing rod's reel looks faceted** in close-up (it was repaired onto the reel seat; fine at game distance).
- Only the Fisherman is rigged (15 bones, A-pose, soft-weighted). **No animations are included**, no facial rig, no fingers. Fish are static poses.
- Fish have no floor contact by design (origin = centre). Boats sit at their waterline origin; no water, wake or interior is included. Boats are exteriors only.
- Foliage (Pine, Spruce, Twisted Pine, Reeds) is decimated image-to-3D geometry; needles can look shard-like at extreme close range.
- Not low-poly: these are mid-poly game-ready assets (see budgets).

## Licence
See LICENSE.txt (draft). Use in commercial and personal projects incl. games you sell; modify freely; do not resell or redistribute the asset files themselves. Made with AI assistance (image-to-3D generated models, cleaned, decimated and rigged by hand/script).
