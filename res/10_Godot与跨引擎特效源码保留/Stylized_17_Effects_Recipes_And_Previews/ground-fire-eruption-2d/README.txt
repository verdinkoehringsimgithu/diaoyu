Ground Fire Eruption (2D) (ground-fire-eruption-2d)

flipbook/   the whole effect baked into one sprite sheet
            ground-fire-eruption-2d_alpha.png   straight alpha, use normal (alpha) blending
            ground-fire-eruption-2d_black.png   on black, no alpha, use additive blending
            ground-fire-eruption-2d.json        7 x 7 grid, 47 frames of 512 x 421 px, 50 ms per frame (2350 ms)
preview/    GIF on black and on white
layers/     the separate layer sheets (straight alpha PNG) and recipe.json: per layer size, blend mode, frame timing,
            start time and path. Times are in ms. Use these if you want to rebuild or retime the effect yourself.
engines/    threejs  FlipbookVfx.js (tested with three.js r160) + example.html
            babylon, unity, godot, unreal: helper script or steps, written from each engine's documentation, NOT tested in those engines.

The flipbook is a plain grid, so any engine that can play a sprite sheet can use it.
The baked flipbook includes the travel of the effect across the frame as it was staged by the author; for a different
distance or direction, use the layers.
See LICENSE.txt for what you may do with the files.
