LOW POLY FISHING KIT  -  FREE EDITION
Version 1.0
====================================================================

Thank you for downloading!  /  Danke fuer den Download!

CONTENTS
--------
5 low poly models for fishing games, cozy games, lake and harbor scenes.
Full list with sizes and triangle counts: model_list.csv

  Models/GLB/     glTF binary (Godot, Unity with glTFast, Blender, web)
  Models/FBX/     FBX, texture embedded (Unity, Unreal)
  Models/OBJ/     OBJ + MTL + palette_fishing.png (almost any program)
  Blender/        .blend file with all models, texture packed inside
  Textures/       palette_fishing.png (256 x 256)

TECHNICAL DETAILS
-----------------
- Real-world scale in meters (Y-up in GLB/FBX as usual for engines).
- Pivot at the bottom center. Fish face -Y and stand upright (rotate 90 degrees around Y to lay one down).
  Pier pieces are 2 m long with the deck top at 1.0 m (posts reach down to 0 = water level).
  Shore tiles are 4 x 4 m, top at 0.6 m above the pivot (place the pivot 0.3 m below water level).
- All models share ONE palette texture and ONE material.
  The legendary golden fish, lamps, the buoy light and the campfire use a second, emissive material with the same texture.
  Tip: keep texture filtering on "Point / Nearest" for crisp colors,
  or "Bilinear" if you prefer - both work because colors are flat areas.
- Flat shaded, closed meshes, no loose or floating parts (checked automatically).
- Tools stand upright with the handle end at the pivot. If you hold them
  in a character's hand, add an empty / socket at the grip.
- Import tested in Godot 4.7. FBX and OBJ are standard exports from Blender 5.2
  and were not tested in Unity or Unreal by us.

QUICK START
-----------
Godot:   drag the .glb files into your project.
Unity:   drag the .fbx files into Assets (or use .glb with glTFast).
Unreal:  Import the .fbx files; enable "Combine Meshes" if asked.
Blender: open Blender/*.blend or File > Import > glTF.

LICENSE
-------
See LICENSE.txt. Short version: use it in as many personal and commercial
games/projects as you like; do not resell or share the files themselves.

--------------------------------------------------------------------
KURZ AUF DEUTSCH
- 5 Low-Poly-Modelle in den Formaten GLB, FBX, OBJ und .blend.
- Massstab in Metern, Ursprung unten mittig, Fische schauen nach -Y, eine gemeinsame Farbtextur.
- Steg-Teile 2 m lang (Oberkante 1,0 m), Ufer-Kacheln 4 x 4 m.
- Getestet in Godot 4.7. Unity/Unreal nicht von uns getestet (Standard-Formate).
- Lizenz: siehe LICENSE.txt. In beliebig vielen eigenen (auch kommerziellen)
  Projekten nutzbar, aber die Dateien selbst nicht weiterverkaufen oder weitergeben.
