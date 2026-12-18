Game Fish: free sample (Rainbow Trout)
======================================

A free sample of Game Fish: Rainbow Trout, one of its 8 fish, with every file and animation the pack has. The full pack has all 8 (Largemouth Bass, Northern Pike, Atlantic Salmon, Walleye, Channel Catfish, Common Carp, Bluegill and Rainbow Trout): get Game Fish: 8 Rigged Species for Fishing Games (https://easyforge.itch.io/game-fish-8-rigged-species-for-fishing-games).

Christmas sale until 26 December 2026: the full Game Fish pack is 30% off, or get the Wildlife bundle (Game Fish, Garden Songbirds and Backyard Birds) for $34.99: https://itch.io/s/229682/christmas-sale-wildlife

Thank you for trying it: 25% off the full Game Fish pack for sample owners, with this link: https://easyforge.itch.io/fishsample from 27 December 2026 to 31 January 2027.

Eight game fish of real species at their real sizes, rigged on one 11-bone skeleton with a jaw that opens, with 12 clips made for a fishing game (Strike, Hooked, Eat, Startle, Die and more), catch data per species as JSON and a wall-mount trophy of each. For developers making a fishing game or adding fishing to a survival or RPG game.

Follow us on itch.io (https://easyforge.itch.io) to hear about new packs and free samples.

By Easy Forge. Made 2026-12-06.

WHAT'S INSIDE (1)
  - Rainbow Trout: A rainbow trout, 40 cm: its pink band and black spots running onto the fins

THE FILES
  One folder per fish. In each:
  - <name>.glb             the fish at full detail, its 12 clips and textures inside (Godot, Unreal, Blender)
  - <name>_LOD1, _LOD2     lighter versions for distance and schools (.glb)
  - <name>.fbx             for Unity and other engines: skinned meshes <name>_LOD0/1/2, 11 bones, every clip
  - <name>_Body.png        the body's colour; _Fins.png the same sheet with alpha for the see-through fins;
                           _Normal.png the normal map (OpenGL, +Y up); _MetallicSmoothness.png Unity smoothness
                           in A, roughness in G
  - <name>.species.json    catch data: names, lengths from a small keeper to a trophy, weight by length, the
                           record, habitat, depth, temperature, baits and how it fights
  - <name>_Mount.glb / .fbx the wall-mount trophy: a posed, static fish on the same maps
  - <name>_Mount.json      its size, and where a plaque meets its back
  - <name>.easymotion.json its motion recipe: EasyAnimate opens the FBX and can make new clips for it
  - <name>.easyfish.json   materials, LOD distances and clips, for engines that set it up from code
  - preview.png            a picture of it

UNITS AND AXES
  Metres, Y up, the fish faces +Z, level, at its real length. Its left is +X.

CLIPS (every fish, 30 fps, in place: your game moves the fish)
  Loops: Swim, FastSwim, TurnLeft, TurnRight, Idle, Flop (out of the water), Hooked (head shakes and thrashes on
  the line, the jaw pried open) and Dead (belly-up and limp).
  Once: Strike (coils, lunges, the jaw thrown open, snaps and chews), Eat (dips, sucks, two chews), Startle (a
  C-start and a burst) and Die (the beats fade, it rolls belly-up, ending on Dead's first frame).
  The Jaw bone opens the mouth by rotating about +X, if you want to drive it yourself.

USING THEM
  Unity: drag the FBX in, make a Body and a see-through Fins material from the PNGs and use the LOD Group Unity
    makes from _LOD0-2.
  Godot 4 / Unreal / Blender: import the GLB. Its rig, clips, materials and textures come with it.
  Catch data: read <name>.species.json; weight follows the standard-weight equation given there.

MADE WITH AI
  A person directed this pack, deciding how each one should look and refining the details, and checked
  every one before release. AI tools helped plan it and build it in our own procedural 3D software.
  No AI image or 3D-model generator made any of it.
  No third-party assets.

LICENCE (the short version; LICENSE.txt is the full one)
  Yes: use these in any number of your own games and projects, commercial too, and change them.
  No: resell or share the files themselves, or use them to train AI.

Questions or problems: contact us through the store page.
