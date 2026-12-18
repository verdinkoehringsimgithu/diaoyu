OP STUDIOS - Fishing Dock Kit (free, low poly)
==================================================
Dock section, fishing hut, rowboat, fishing spot, fish crates, bait cooler, rod rack, net drying rack, marker buoy, fish market stall, small lighthouse, mooring bollard and anchor display for fishing, harbour and lake maps.

WHAT IS INSIDE
- FBX/   one .fbx per prop, with simple collision (UCX_ meshes: boxes, plus convex hulls on sloped or round parts) for Unreal Engine and UEFN
- GLB/   one .glb per prop (Godot, web, Blender; texture embedded; no collision meshes)
- OBJ/   one .obj + .mtl per prop
- Textures/   One shared 512 x 512 colour palette texture (Textures/OP_Palette.png) for every prop: one material, everything batches together.
- Previews/   a picture of every prop

DETAILS
- 13 props, 180 to 1268 triangles each (8478 in total; collision meshes not counted)
- Real-world size: 1 Blender metre = 100 cm in Unreal / UEFN, so the props import at the right size
- Pivot at the bottom centre of every prop, clean names (SM_OP_<Name>)
- Flat shaded low poly

IMPORT INTO UEFN / UNREAL
1. Content Browser > Import > pick the files in FBX/.
2. In the FBX import options keep "Generate Missing Collision" OFF: the UCX_ shapes in each file become the collision.
3. Import Textures/OP_Palette.png, set its Filter to Nearest, and plug it into the material's Base Color.
4. LODs: the props are light, so no LOD meshes are included. If UEFN adds automatic LODs on import, open the mesh in the
   Static Mesh Editor, set the number of LODs to 1 and LOD For Collision to 0, so players on low graphics settings still
   see the full shape.
- Unity: drag the FBX folder in and set the material's Albedo to the texture.
- Godot / web: use the GLB files, the texture is already inside.

PROPS
- Dock_Section              932 triangles  3.18 x 4.0 x 1.39 m
- Fishing_Hut               488 triangles  3.54 x 3.67 x 3.53 m
- Rowboat                   596 triangles  1.3 x 3.4 x 0.85 m
- Fishing_Spot              512 triangles  1.6 x 2.38 x 1.32 m
- Fish_Crate_Stack          492 triangles  1.46 x 0.59 x 0.86 m
- Bait_Cooler               180 triangles  0.83 x 0.48 x 0.5 m
- Rod_Rack                  400 triangles  1.3 x 0.45 x 2.35 m
- Net_Drying_Rack           616 triangles  3.0 x 1.2 x 2.08 m
- Marker_Buoy               500 triangles  1.34 x 1.36 x 2.88 m
- Fish_Market_Stall        1268 triangles  2.83 x 1.44 x 2.6 m
- Small_Lighthouse          790 triangles  3.14 x 3.3 x 7.95 m
- Mooring_Bollard           616 triangles  1.43 x 1.17 x 0.73 m
- Anchor_Display           1088 triangles  1.4 x 1.24 x 2.4 m

LICENCE (short version, full text in LICENSE.txt)
Free for personal and commercial use in your own islands and games. No resale or redistribution as an asset pack.
Credit optional.

Need it built into your map? OP Studios does custom UEFN work, and the island health check is free:
https://opstudios.net/hq?utm_source=readme-FishingDockKit

MORE FROM OP STUDIOS
- Discord (free files, updates, help): https://discord.com/invite/fZyuVxASsU
- YouTube: https://www.youtube.com/@opstudiosofficial
