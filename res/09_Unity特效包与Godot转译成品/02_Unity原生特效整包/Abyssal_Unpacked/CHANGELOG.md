# Changelog

## 1.0.0 — 2026-11-24
First release.
- Shaders: Seabed Caustics, Kelp, Bioluminescent, Light Shaft, Marine Snow, Abyss Skybox, Underwater Fog (fullscreen).
- Shared include libraries: `AbyssalCommon.hlsl` (noise, caustics, god rays, bioluminescence) and `AbyssalLighting.hlsl` (main light, shadows, Forward/Forward+ additional lights, shadow caster helper).
- Unity 6 Render Graph renderer feature + `Abyssal/Underwater` Volume override.
- Procedural mesh generators: jellyfish, kelp, light-shaft cone. `AbyssalDrift` helper.
- Editor menu **Tools > Abyssal**: Build Demo Scene, Create Volume Presets, Add Underwater Feature To Active Renderer.
- Four presets: Twilight Zone, Caustic Reef, Midnight Abyss, Kelp Shallows.
