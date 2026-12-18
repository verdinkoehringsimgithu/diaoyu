# REEBOO Stylized VFX Pack 2 for Godot 4 - Free Sample

This free sample holds 5 of the 61 effects: `critical_hit`, `frost_nova`, `lightning_orb`,
`coin_burst` and `torch_flame`. The full pack is here: https://reeboolabs.itch.io/stylized-vfx-pack-2-godot

Stylized effects made from shaders and GPU particles. There are no sprite sheets: the
shapes are drawn by the shaders, helped by two small tileable noise textures. Colors, sizes and timings are
settings you can change in the Inspector.

**Requirements:** Godot 4.4 or newer (tested on 4.4.1), Forward+ or Mobile renderer.

## Quick start

1. Copy the `addons/reeboo_vfx` folder into your project.
2. Drag any of the sample scenes from `addons/reeboo_vfx/effects/` into your level, or spawn one from code:

```gdscript
const CRITICAL_HIT := preload("res://addons/reeboo_vfx/effects/critical_hit.tscn")

func _on_critical_hit(hit_position: Vector3) -> void:
	VFXEffect.spawn(CRITICAL_HIT, get_tree().current_scene, hit_position)
```

One-shot effects delete themselves when they finish. Looping effects keep running until you
call `stop()` or free them.

3. Turn on glow. Add a `WorldEnvironment` with **Glow** enabled. The demo uses intensity 0.7,
   HDR threshold 1.0, blend mode Screen and glow levels 2 to 5. The effects work without glow,
   but glow is what makes them shine.

To browse the sample effects, open this project in Godot and press F5. Use Left/Right to switch
effects, Space to replay and A to toggle auto-advance.

## The effects in this sample

| Scene | Type | Notes |
|---|---|---|
| `critical_hit` | one-shot | Bright burst flash with streaks for big hits |
| `frost_nova` | one-shot | Ice ring spreading out with spikes and mist |
| `lightning_orb` | looping | Crackling ball of electricity |
| `coin_burst` | one-shot | Coins spray out and fall, with sparkles |
| `torch_flame` | looping | Small flame with embers for torches and candles |

The full pack lists all of its effects on its page: https://reeboolabs.itch.io/stylized-vfx-pack-2-godot

Every effect in this sample is light: each uses fewer than 150 particles, except Frost Nova (about 230).

## VFXEffect (the root of every effect)

| Member | What it does |
|---|---|
| `play()` | Plays or replays every layer from the start |
| `stop()` | Stops emitting; live particles finish and lights fade out |
| `impact(world_position, duration)` | Plays a ripple on shield-type meshes |
| `get_duration()` | Seconds until a one-shot effect is done |
| `is_looping()` | True for effects that run until stopped |
| `finished` (signal) | Emitted when a one-shot effect is done |
| `autoplay`, `auto_free`, `time_scale` | Inspector settings; `time_scale` speeds the whole effect up or down |
| **Replay** button | Previews the effect in the editor viewport |

Per-layer timing lives in node metadata, which you can edit in the Inspector:
`vfx_delay` (seconds before a layer or light starts), `vfx_flash` (seconds for a light to fade
out) and `vfx_flicker` (0 to 1, flicker for lights that stay on).

## Making it yours

- **Color:** select a layer, then *Process Material > Color > Color Ramp*. Layers without a ramp, such as the torch
  flames, keep their colors in *Material Override > Shader Parameters*.
- **Brightness:** *Material Override > Shader Parameters > Emission Energy*.
- **Size and count:** *Amount* on the layer; *Scale Min/Max* on its process material.
- **Shape:** the particle shader's *Shape* setting (Soft Dot, Flare, Streak, Ring, Puff or Twinkle).
- **Dissolve:** *Erosion* eats a puff away over its life, which is how the smoke breaks up. The torch flames use *Tear* instead.
- **New effects:** duplicate a scene and change its ramps and shader settings. Most layers share `vfx_add` and
  `vfx_mix`; the flame, bolt, ice, coin and magic layers have their own shaders.

## Files

- `effects/`: the 5 sample effect scenes (61 in the full pack)
- `shaders/`: `vfx_add` (glow) and `vfx_mix` (smoke) particle shaders, plus `vfx_flame` (torch) and the bolt, ice,
  coin and magic helper shaders these 5 effects use (the full pack adds slash, beam, shield, portal and rune shaders)
- `textures/`: two tileable noise textures
- `vfx_effect.gd`: the `VFXEffect` script

Made by REEBOO Labs. Questions and requests are welcome in the comments on the itch.io page: https://reeboolabs.itch.io/stylized-vfx-pack-2-godot
