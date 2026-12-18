Orbiting Fire Orbs (2D) (orbiting-fire-orbs-2d)

flipbook/   the whole effect baked into one sprite sheet
            orbiting-fire-orbs-2d_alpha.png   straight alpha, use normal (alpha) blending
            orbiting-fire-orbs-2d_black.png   on black, no alpha, use additive blending
            orbiting-fire-orbs-2d.json        7 x 6 grid, 41 frames of 512 x 196 px, 49.34 ms per frame (2023 ms)
preview/    GIF on black and on white
layers/     the separate layer sheets (straight alpha PNG) and recipe.json: per layer size, blend mode, frame timing,
            start time and path. Times are in ms. Use these if you want to rebuild or retime the effect yourself.
engines/    threejs  FlipbookVfx.js (tested with three.js r160) + example.html
            babylon, unity, godot, unreal: helper script or steps, written from each engine's documentation, NOT tested in those engines.

The flipbook is a plain grid, so any engine that can play a sprite sheet can use it.
The baked flipbook includes the travel of the effect across the frame as it was staged by the author; for a different
distance or direction, use the layers.
See LICENSE.txt for what you may do with the files.
