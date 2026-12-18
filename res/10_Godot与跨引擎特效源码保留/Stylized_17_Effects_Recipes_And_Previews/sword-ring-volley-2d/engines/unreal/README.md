# Unreal Engine 5 (NOT TESTED by the author in Unreal)

The flipbook is a plain grid sheet (frames left to right, top to bottom). Numbers are in `flipbook/<name>.json`.

## Niagara
1. Import `<name>_alpha.png` (Translucent) or `<name>_black.png` (Additive). Texture Group: Effects.
2. Material: Blend Mode Translucent or Additive, Shading Model Unlit; `Particle SubUV` node into Emissive Color
   (and Opacity for the alpha sheet).
3. Niagara emitter: Sprite Renderer, Sub Image Size = cols x rows; add `Sub UV Animation`, Start Frame 0,
   End Frame = frames - 1; spawn 1 particle, Lifetime = duration_ms / 1000.

## Paper2D
Right-click the texture > Sprite Actions > Extract Sprites > Grid (cell = frame_width x frame_height),
select the sprites > Create Flipbook; Frames Per Second = 1000 / frame_ms.
