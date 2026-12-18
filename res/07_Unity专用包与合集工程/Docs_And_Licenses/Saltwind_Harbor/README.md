# SALTWIND HARBOR — Cozy Low-Poly Fishing Harbor Kit (v1.0)

76 low-poly models for building cozy fishing villages, harbours and coastlines.
One material, one 512×512 palette texture, real-world scale, LODs and simple colliders. Made for Unity; FBX + GLB.

## Quick start (Unity 2021.3 LTS or newer, URP or Built-in)
1. Copy the `SaltwindHarbor` folder (inside `Unity_Assets_Folder` in the zip) into your project's `Assets` folder
   (or import `SaltwindHarbor-v1.0.unitypackage` — same files, same GUIDs).
2. The palette material `Saltwind_Palette.mat` is created automatically right after import for your pipeline
   (URP Lit, HDRP Lit or Built-in Standard). If you switch pipelines or see pink, run **Tools ▸ Saltwind Harbor ▸ 1. Fix Material For Current Pipeline**.
3. **Tools ▸ Saltwind Harbor ▸ 2. Build Prefabs** — one prefab per model in `Prefabs/`: shared material,
   convex colliders from the `_COL` meshes, exact colliders on terrain tiles, static flags (boats, gulls and fish stay dynamic).
4. **Tools ▸ Saltwind Harbor ▸ 3. Create Demo Scene** — builds the harbour from the screenshots (286 placements),
   with a placeholder water plane, warm evening light and fog, saved to `Scenes/Saltwind_Demo.unity`.

## Conventions
- **1 unit = 1 metre.** Docks and floor modules snap on a **2 m** grid, quay walls and terrain tiles on **4 m**.
- **Heights:** land, quay and dock deck tops are at **y = 0**. **Water level is y = −0.6** (boats, buoys and the islet
  have their pivot at the waterline: place them at y = −0.6).
- **Pivots:** buildings/props = base centre; docks = deck level (pilings reach down to −2.2);
  quay walls and tiles = top surface; boats/buoys/islet = waterline; hanging floats = hook point.
- **Facing:** building fronts, quay faces and dock ladders face **+Z** in Unity (the water side).
- **Naming:** `SW_<Category>_<Name>`. FBX children: `_LOD0`, `_LOD1` (Unity auto-creates the LOD Group) and `_COL` (collision only).
- **Recolour everything** by editing `Textures/Saltwind_Palette.png` (16×16 swatches of 32 px; each face samples one swatch).
  Glowing windows/lamps use `Saltwind_Emission.png` (same layout). Keep texture import at Point/Bilinear, no compression artefacts.

## Rendering notes
- URP and Built-in: works with the standard Lit/Standard shader. HDRP: the script picks HDRP/Lit; check emission intensity.
- The water in the screenshots is a Blender shader. The kit includes a simple `SW_Tile_Water_4m` mesh and the demo scene
  uses a flat placeholder plane — swap in your favourite water shader for the full look.
- Triangle budget: 184,068 tris for all 76 models at LOD0; the biggest is the two-storey inn (20,002).
  42 models ship with a LOD1.

## Honest status
- All models were made procedurally in Blender 4.2 (Python) and verified by an FBX re-import test (names, triangle counts, sizes,
  single material, UVs, LOD/collider children — 76/76 OK).
- **The pack has not been opened in Unity yet** (no Unity on the build machine). The editor script was type-checked against
  stand-in Unity APIs. If anything imports wrong, please tell us in the itch.io comments and we'll fix it quickly.
- Screenshots are Blender (Cycles) renders.

## Files
- `Assets/SaltwindHarbor/Models` — 76 FBX · `Textures` — palette + emission · `Editor` — tools + demo layout · `Docs` — this file, piece list, license.
- A GLB version and the Blender source file are separate downloads on the itch.io page.

## License
CC0 1.0 Universal (public domain). Use it in anything, commercial or not; no credit required (credit is appreciated!).
