Stylized VFX Pack: 17 Effects (Fire, Sword, Wind)
(c) 2026 Runan Studio

Free to use. If this pack helps your game, a $3-5 donation helps me make the next pack: https://paypal.me/runan9zzzz (or use the donate button on itch.io). Thank you!

17 effects. Each effect has its own folder:

  fire-bolt-fan-2d            Fire Bolt Fan (2D)             27 frames  512 x 193 px  1343 ms
  fireball-2d                 Fireball (2D)                  25 frames  512 x 361 px  1233 ms
  fireball-3d                 Fireball (3D)                  34 frames  512 x 384 px  1663 ms
  ground-fire-eruption-2d     Ground Fire Eruption (2D)      47 frames  512 x 421 px  2350 ms
  orbiting-fire-orbs-2d       Orbiting Fire Orbs (2D)        41 frames  512 x 196 px  2023 ms
  purple-fire-rain-2d         Purple Fire Rain (2D)          50 frames  378 x 512 px  2473 ms
  rocket-barrage-2d           Rocket Barrage (2D)            54 frames  512 x 299 px  2658 ms
  rocket-barrage-3d           Rocket Barrage (3D)            56 frames  512 x 433 px  2758 ms
  sword-rain-2d               Sword Rain (2D)                41 frames  477 x 512 px  2023 ms
  sword-ring-volley-2d        Sword Ring Volley (2D)         25 frames  512 x 297 px  1207 ms
  sword-slash-hit-2d          Sword Slash Hit (2D)            9 frames  512 x 465 px  420 ms
  sword-wave-slash-2d         Sword Wave Slash (2D)          14 frames  512 x 250 px  670 ms
  sword-wave-slash-3d         Sword Wave Slash (3D)          13 frames  512 x 251 px  610 ms
  tornado-burst-2d            Tornado Burst (2D)             42 frames  512 x 331 px  2080 ms
  tornado-burst-3d            Tornado Burst (3D)             44 frames  512 x 314 px  2200 ms
  tornado-burst-purple-2d     Tornado Burst, Purple (2D)     42 frames  512 x 327 px  2080 ms
  tornado-burst-purple-3d     Tornado Burst, Purple (3D)     44 frames  512 x 318 px  2200 ms

Inside every effect folder:
  flipbook/   the whole effect baked into one sprite sheet
              <name>_alpha.png   straight alpha, use normal (alpha) blending
              <name>_black.png   on black, no alpha, use additive blending
              <name>.json        grid size, frame count, frame size, ms per frame
  preview/    GIF on black and on white
  layers/     the separate layer sheets (straight alpha PNG) and recipe.json: per layer size, blend mode,
              frame timing, start time and path (times in ms). Use these to rebuild or retime the effect.
  engines/    threejs  FlipbookVfx.js (tested with three.js r160) + example.html
              babylon, unity, godot, unreal: helper script or steps, written from each engine's documentation,
              NOT tested in those engines.
  README.txt, LICENSE.txt

The flipbooks are plain grids, so any engine that can play a sprite sheet can use them.
"2D" effects are staged for a side-on 2D game; "3D" effects are staged for a 3D camera.
See LICENSE.txt for what you may do with the files.
