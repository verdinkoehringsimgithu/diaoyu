# ABYSSAL — Deep-Sea Atmosphere Shaders for Unity 6 URP

Seven shaders written in plain HLSL (no Shader Graph), a Render Graph fullscreen pass and one-click
demo tools for underwater and deep-sea scenes: chromatic caustics, per-channel
absorption fog with god rays, bioluminescent creatures, light shafts, marine snow,
swaying kelp and an underwater skybox.

Everything is procedural. The pack has **no textures** and no third-party code.

---

## Requirements

| | |
|---|---|
| Unity | **6000.0 LTS or newer** (Unity 6.x) |
| Render pipeline | **URP 17+** (Forward or Forward+). Not for Built-in or HDRP |
| Render Graph | On (the Unity 6 default). Compatibility Mode is not supported by the fullscreen pass |
| Depth Texture | On (the demo menu turns it on for you) |
| Shader model | 3.5+ (desktop, consoles, modern mobile, WebGPU/WebGL2) |

## Install

1. Double-click `Abyssal-Full-v1.0.unitypackage` with your project open, or copy the
   `Abyssal` folder into `Assets/`. The folder must end up at `Assets/Abyssal`, because the demo tools write there.
2. Run **Tools > Abyssal > Build Demo Scene**. This:
   - creates the four Volume presets in `Assets/Abyssal/Demo/Presets`,
   - adds the **Abyssal Underwater** Renderer Feature to your active URP renderer and turns on the Depth Texture,
   - builds and saves `Assets/Abyssal/Demo/Abyssal Demo.unity` (seabed, rocks, kelp, jellyfish with glow lights, light shafts, marine snow, skybox and a global Volume).
3. Press Play. To change the mood, swap the Volume profile (Twilight Zone / Caustic Reef / Midnight Abyss / Kelp Shallows).

If the renderer feature can't be added automatically, select your *Universal Renderer Data*
asset, click **Add Renderer Feature** and choose **Abyssal Underwater Feature**.

---

## What's inside

| Shader | Use it on | Key features |
|---|---|---|
| `Abyssal/Seabed Caustics` | sand, rocks, ruins, any opaque mesh | chromatic caustics projected along the sun, masked by shadows, fading with depth; procedural sand ripples; additional lights; SRP Batcher |
| `Abyssal/Kelp` | strip/quad meshes (`AbyssalKelpMesh`) | vertex sway with per-plant phase, procedural blade outline (no texture), back-light translucency, caustics, shadow casting |
| `Abyssal/Bioluminescent` | jellyfish, plankton, alien flora | fresnel rim gradient, travelling light bands, heartbeat pulse with random phase per object, bell breathing + tentacle sway |
| `Abyssal/Light Shaft` | cone/cylinder volume (`AbyssalShaftMesh`) | soft view-angle edges, animated streaks, soft depth intersection, camera-near fade |
| `Abyssal/Marine Snow` | Particle System | soft additive specks, twinkle phase from particle alpha, soft particles, near/far fade |
| `Abyssal/Abyss Skybox` | skybox material | depth gradient, sun glow, rippling Snell's-window caustics overhead |
| `Hidden/Abyssal/Underwater Fog` | fullscreen (Renderer Feature) | per-channel Beer–Lambert absorption, depth-based scattering colour, sun glow, radial god rays, refraction wobble, vignette. Driven by a Volume |

| Script | Purpose |
|---|---|
| `AbyssalUnderwaterFeature` | Unity 6 Render Graph renderer feature (`RecordRenderGraph`) |
| `AbyssalUnderwater` | Volume override: **Add Override > Abyssal > Underwater** |
| `AbyssalJellyfishMesh` | procedural jellyfish (bell + tentacles) |
| `AbyssalKelpMesh` | procedural kelp cluster |
| `AbyssalShaftMesh` | procedural open cone for light shafts |
| `AbyssalDrift` | bob/drift/spin helper |
| `Editor/AbyssalDemoBuilder` | the **Tools > Abyssal** menu |

---

## Parameters

### Underwater Volume (`Abyssal / Underwater`)

| Parameter | Default | What it does |
|---|---|---|
| Intensity | 0 (presets: 1) | Master blend. Animate it for diving and surfacing |
| Only Below Surface | on | Skips the pass while the camera is above *Surface Height* |
| Surface Height | 0 | World Y of the water surface |
| Density | 0.12 | Water thickness. Higher means murkier |
| Absorption | (0.65, 0.20, 0.12) | Per-channel absorption. Keep R highest for realistic water |
| Max Distance | 70 | Distance used for sky pixels; also clamps the fog distance |
| Shallow / Deep Color | blue-teal / near-black | Scattered light near the surface and in the depths |
| Depth Range | 30 | Metres below the surface where Deep Color fully takes over |
| Use Main Light / Sun Direction | on | Direction of the sun glow and god rays |
| Sun Color / Glow / Glow Power | | Halo around the sun direction |
| Shaft Color / Intensity / Scale | | Radial god rays. Higher Scale gives more, thinner rays |
| Distortion | 0.002 | Screen-space refraction wobble |
| Vignette | 0.45 | Darkens the corners |

### Seabed Caustics

| Parameter | Default | Notes |
|---|---|---|
| Albedo / Tint | white | Optional texture, multiplied with the procedural sand |
| Sand Color A/B, Sand Noise Scale | | Two-tone procedural variation |
| Ripple Normal Strength / Scale | 0.35 / 3.1 | Fake sand-ripple normals. Set to 0 for rocks |
| Light Wrap | 0.2 | Softens the terminator |
| Caustics Tint (HDR) / Strength | | Brightness of the caustic network |
| Caustics Scale / Speed | 0.55 / 1.1 | Pattern size (per metre) and animation speed |
| Chromatic Dispersion | 0.06 | RGB split. 0 gives white caustics |
| Water Surface Height | 0 | Should match the Volume's Surface Height |
| Caustics Depth Falloff | 0.07 | Fade per metre below the surface |
| Mask on Down-Facing Surfaces | 1 | Keeps caustics off overhangs |

### Kelp

Root/Tip Color, Translucency and Light Wrap control the look. Procedural Blade
Outline (toggle) switches between the built-in blade shape and your own alpha
texture. Blade Width, Edge Waviness, Edge Frequency and Alpha Cutoff shape the
blade. Sway Amplitude (metres at the tip), Speed, Frequency and Current Direction
control the motion. The Caustics block is the same as on Seabed.

The mesh needs **UV.y = 0 at the root and 1 at the tip**. `AbyssalKelpMesh` does this for you.

### Bioluminescent

| Parameter | Notes |
|---|---|
| Core / Rim Color (HDR) | Gradient from the facing direction to the silhouette |
| Rim Power / Rim Intensity | Width and brightness of the glowing edge |
| Body Intensity / Body Opacity | Faint inner glow and how much the body darkens what's behind it |
| Band Intensity / Frequency / Speed | Light waves travelling down the body |
| Pulse Speed / Global Intensity | Heartbeat speed and overall brightness |
| Bell + Tentacle Motion | Vertex animation toggle |
| Bell Breathing / Tentacle Sway / Tentacle Start | Object-space Y where tentacles begin (mesh default: −0.25) |

Every object gets its own random phase from its world position, so one material
can drive a whole swarm without them pulsing in sync. Add a Point Light child,
as the demo does, if you want the glow to light the seabed.

### Light Shaft

Color/Intensity, Edge Softness, Top/Bottom Fade (object Y −1 to +1), Streak
Scale/Speed/Contrast, Soft Intersection Distance, Camera Fade Start/End.
Rotate the shaft so its Y axis points toward the sun.

### Marine Snow

Color/Intensity, Disc Softness, Twinkle Speed/Amount, Soft Particle Distance and
Near/Far Fade. Set the Particle System's **Start Color** to *Random Between Two
Colors* with different alphas, so every speck twinkles with its own phase.

### Abyss Skybox

Surface/Deep Color, Sun Color/Glow/Tightness, Snell's Window Ripples
(strength/scale/speed), and Use Main Light or a manual Sun Direction.

---

## Presets

| Preset | Mood | Absorption | Density | Shallow | Deep |
|---|---|---|---|---|---|
| Twilight Zone | moody blue, jellies and god rays | 0.65 / 0.20 / 0.12 | 0.13 | 0.02 / 0.14 / 0.25 | 0.002 / 0.012 / 0.035 |
| Caustic Reef | bright shallow lagoon | 0.45 / 0.12 / 0.09 | 0.07 | 0.03 / 0.22 / 0.30 | 0.004 / 0.04 / 0.08 |
| Midnight Abyss | near-black, bioluminescence only | 0.70 / 0.25 / 0.14 | 0.13 | 0.002 / 0.016 / 0.04 | 0 / 0.002 / 0.008 |
| Kelp Shallows | green, sun-dappled forest | 0.50 / 0.13 / 0.16 | 0.085 | 0.10 / 0.38 / 0.30 | 0.01 / 0.06 / 0.06 |

Material tips per preset: for **Caustic Reef**, raise the seabed **Caustics Strength** to about 2.0.
For **Midnight Abyss**, lower it to about 0.25 and raise the jellyfish **Global Intensity** to about 1.8.

---

## Performance notes

- **Seabed / Kelp caustics:** 3 × (2 animated Voronoi layers + warp) per pixel with dispersion on, or 1 × with **Chromatic Dispersion = 0** (a uniform branch skips the other two samples). Fine on desktop and console. On mobile, set dispersion to 0 and use the caustics on the floor only.
- **Underwater Fog:** one fullscreen pass with one colour and one depth fetch and no loops. Cheaper than URP Bloom.
- **Light Shaft / Marine Snow:** additive and depth-faded with no loops. Keep shafts large and few, because overdraw is the cost.
- All material shaders are **SRP Batcher compatible** (every property is in `UnityPerMaterial`) and support GPU instancing.
- No keywords beyond the URP light and shadow set, plus two `shader_feature_local` toggles, so variant count stays small.

## Known limitations

- URP only. The fullscreen pass needs Render Graph (the Unity 6 default).
- Additional-light shadows and Light Layers are not sampled by the custom lit shaders (main-light shadows are).
- The DepthNormals pass writes plain view-space normals, which is fine for SSAO in Forward. If you use Deferred with "Accurate G-buffer normals", the shaders still render (in the forward pass) but SSAO normals are approximate.
- The water surface itself, seen from below, is not part of this pack. The skybox gives the Snell's-window look.

## Support

Questions and bug reports: use the comments on the itch.io page.
Please include your Unity version, URP version, platform and a screenshot of the Console.

© 2026 Kerem Albayrak. See `LICENSE.txt`.
