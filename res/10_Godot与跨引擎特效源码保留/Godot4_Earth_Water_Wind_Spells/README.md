# Godot 4 Earth, Water & Wind Spells VFX + SFX: Free Sampler

6 stylized 3D spell effects for Godot 4, two per element. Each one has its sound already wired in; the looping ones come with seamless loop sounds.

## What's inside
- `fx/boulder`: a rough boulder tumbling end over end, shedding gravel and dust (loops: a projectile)
- `fx/stone_spikes`: the ground splits and thick stone columns grind up, then crumble
- `fx/water_impact`: an uneven splash that flings drops and foam
- `fx/tidal_nova`: water slams down and a wave rolls out over the ground
- `fx/tornado`: a tornado touches down, spins up, then blows apart
- `fx/wind_aura`: streaks of air and leaves circle round a character's feet (loops)
- `fx/shared`: the shaders and the player script all effects use

One-shot effects have 5 sound variants (`fx/<name>/sfx/*.wav`) that play at random with a slight pitch change each time. Looping effects have a seamless loop plus 2 start and 2 stop sounds. The WAVs also work on their own.

Works in all 3 Godot renderers (Forward+, Mobile, Compatibility) and in web exports. Works on Godot 4.4 and newer (tested on 4.4.1, 4.5.2, 4.6.3 and 4.7.2). The effects use CPU particles, which keep them light, even in a browser. They're drawn by shaders with no textures, so they stay sharp at any resolution.

**Web tip:** in a browser, Godot compiles an effect's shaders the first time it appears, which can pause the game briefly (most noticeably in Chrome on Windows). Spawn each effect you use once during your loading screen and the pause won't happen in play.

## How to use
1. Copy the `fx` folder into the root of your project (keep the path `res://fx/`).
2. Spawn an effect:

```gdscript
var fx := preload("res://fx/water_impact/water_impact.tscn").instantiate()
fx.position = hit_position  # in the parent's space
add_child(fx)
```

One-shots play once (visuals and sound) and then free themselves. `boulder` and `wind_aura` loop until you call `stop()`; then they fade out and free themselves. Move the boulder yourself: it flies along its local −Z axis and its trail stays behind.

`stone_spikes`, `tidal_nova`, `tornado` and `wind_aura` sit on the ground. `boulder` and `water_impact` look best around chest height.

## The full pack
This sampler is part of **Godot 4 Earth, Water & Wind Spells VFX + SFX**: 24 effects (earth, water and wind in 8 matching roles: cast, projectile, impact, area burst, ground hazard, beam, aura and status) and 120 sounds for $4.99, out now: https://squigglyfish.itch.io/godot-earth-water-wind-spells-vfx-sfx

It follows the same rules as the fire, ice and lightning pack (Godot 4 Elemental Spells VFX + SFX) and the poison, holy and shadow pack (Godot 4 Poison, Holy & Shadow Spells VFX + SFX), so all nine elements swap into the same slots.

Free cheat sheet: "Game sounds that don't get annoying" (5 rules + the Godot setup). Get it here: https://squigglyfish.kit.com/0b2e996bb4

## How it was made
All visuals and sounds are generated procedurally by code (shaders, particles, synthesized audio). No image, video or audio AI models were used. The generator code was written with AI assistance (Claude), then reviewed, tuned and tested in all three Godot renderers.

Not for game jams that ban AI-written code. Steam's AI disclosure covers AI content shipped in a game but exempts coding tools; whether your game needs to disclose is your call (this isn't legal advice).

## License
CC0 1.0 (see `LICENSE.txt`). Use it anywhere, commercial or not, with no credit needed.

Something not working? Tell me in the comments on the itch page and I'll fix it.

Enjoying the pack? A rating on itch helps a small solo dev a lot. Thank you!
