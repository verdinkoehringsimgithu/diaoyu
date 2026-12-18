# Light Sampler for Unreal Engine 5.4 and newer (Niagara)

Odd Jelly Games - oddjellygames.com - assets@oddjellygames.com  
Version 1.0.0, 2026-11-29. Free.

> **START HERE**
> 1. Open `LightSampler/Maps/LightSampler` (the project opens it) and press **Play** (Alt+P): the fourteen loop, one
>    column per pack, projectiles in front, bursts behind.
> 2. **Bloom**: the effects are made to glow. Drop **BP_HolyLook** (`HolyLight/Blueprints`) into your level for the same glow.
> 3. Add an effect: drag an `NS_*` system from `<Pack>Light/Effects` into the level, or `Spawn System at Location`, or
>    the pack's **BP_<Pack>Effect** (`<Pack>Light/Blueprints`) for Stop, Recolour, Aim and the rest.

Fourteen spell effects, a projectile and a burst from each of our seven Light packs: holy, unholy, arcane, nature,
frost, storm and fire. They are the same Niagara systems, the same files, as in the packs (1.1). Content only: no C++,
no plugin; it works in a Blueprint-only project.

## What is in here

| Pack | Systems (Effects/) | The full pack |
|---|---|---|
| Holy Light | NS_HolyBolt (an orb thrown in an arc, landing as a Smite), NS_HolyNova (a wall of light running outward) | 18 spells: https://oddjellygames.itch.io/holy-light |
| Unholy Light | NS_UnholyBolt (Hex Bolt), NS_UnholyBurst (Profane Burst) | 18 spells: https://oddjellygames.itch.io/unholy-light |
| Arcane Light | NS_ArcaneMissiles, NS_ArcaneSurge | 24 spells: https://oddjellygames.itch.io/arcane-light |
| Nature's Light | NS_NatureSeedBarrage, NS_NatureThornburst | 18 spells: https://oddjellygames.itch.io/natures-light |
| Winter Light | NS_WinterIceLance, NS_WinterFrostNova | 20 spells: https://oddjellygames.itch.io/winter-light |
| Storm Light | NS_StormLightningBolt, NS_StormThunderclap | 19 spells: https://oddjellygames.itch.io/storm-light |
| Ember Light | NS_EmberFireball, NS_EmberFireNova | 20 spells: https://oddjellygames.itch.io/ember-light |

Each system also has a looping twin in `Effects/Looping` (`NS_*_Loop`), which the map plays.

Folders: `Content/<Pack>Light` holds that pack's two effects with what they are built from (materials, meshes, one small
noise texture, its ground circles in `Ground/`) and its **BP_<Pack>Effect**; `Content/LightSampler/Maps` holds the map.
Copy the folders into your project's `Content` folder (all eight, or the pack folders you want and `LightSampler` for
the map). The download is also a project of its own: open `LightSampler.uproject` to look at it first.

## Using them

From any Blueprint: `Spawn System at Location` (or `Spawn System Attached`) with one of the systems, then
`Set Niagara Variable` for any of its User parameters. Or place the system in a level.

Every system has the same User parameters first: **Tint**, **Core**, **Accent** (its three colours: any three that go
together), **Brightness** (1 as made) and **Size** (1 for a figure 1.8 m tall; everything scales with it). The
projectiles fly from **Source** (centimetres, relative to the effect) to where the effect stands. **End** (set it to 1)
fades what shows and starts nothing new, over **EndSecs**.

**BP_<Pack>Effect**: any of that pack's effects as an actor. Set its System and colours; **Play**, **Stop (Secs)**,
**Recolour**, **Aim (From, To)** for the projectiles, **On Strike (Location)** to bind damage, **On Finished**.

Ground circles (what the effects draw on the floor) have three settings, Rim, Edge Fade and Opacity: for the whole game
in each pack's `Ground/MPC_*_GroundCircles`, for one effect in its User parameters CircleRim, CircleEdgeFade and
CircleOpacity. The default is a soft circle that fades out with no rim line.

Every pack's full docs (all settings, calls and ground circles): https://assets.oddjellygames.com/packs/holy-light/docs/
(and unholy-light, arcane-light, nature-light, winter-light, storm-light, ember-light at the same address).

## Getting a full pack later

The sampler's folders have the same names, paths and files as in the full packs. Copy a full pack's folder over the
sampler's: what you placed keeps working, and the rest of the pack joins it. All seven packs, 137 spells, come
together as the **Light Spell VFX Mega Pack**: https://oddjellygames.itch.io/light-spell-vfx-mega-pack

## Licence

LICENSE.txt: use the effects in your own games and projects, free or paid. Don't resell or share the files themselves.

**Follow Odd Jelly Games** on itch.io to hear first about new packs, free samples and sales: https://oddjellygames.itch.io
