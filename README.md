# Namma Yatra

A 3D Indian auto-rickshaw driving simulator inspired by the real journey **Someshwara → Agumbe → Sringeri Sharadamba Temple**, Karnataka.

## Engine and target
- Unity 6.7 LTS baseline (6000.6.12f1)
- C# gameplay systems
- Primary release: CrazyGames (Unity WebGL)
- Landscape browser game; keyboard and touch controls

## Current development slice
The repository now includes a runtime-generated driving prototype and the first real-route import:
- Three-wheel, rear-wheel-drive auto-rickshaw physics.
- Forward/reverse, steering, service brake and rear handbrake.
- Keyboard and simultaneous multi-button touch input.
- Horn tone, headlights, speed HUD, reset and pause/resume.
- Chase and cockpit camera modes.
- OSM-derived Someshwara → Agumbe → Sringeri route centreline with SRTM90m interpolated elevation and runtime road mesh/collider (provisional width).
- Deterministic procedural asphalt albedo, normal, roughness-derived smoothness and material AO textures.
- Procedural sky fallback, configured soft directional shadows and low-count atmospheric mist particles.
- Temporary curved test road remains as a fallback when route data is unavailable.
- Startup wiring diagnostics.
- CrazyGames SDK v3 bridge, gameplay lifecycle, audio mute setting and ad callback integration.

**The current test road is only a physics blockout. It is not the actual Someshwara–Agumbe–Sringeri route.** Geographic accuracy remains a core requirement. Real road geometry and elevation must be sourced and validated before the route environment is built.

## Open the prototype
1. Open this repository folder in Unity Hub using Unity 6000.6.12f1 (Unity 6.7 LTS).
2. Install WebGL Build Support if you intend to build for CrazyGames.
3. Open Assets/Scenes/NammaYatraPrototype.unity.
4. Press Play. The scene creates the vehicle, test road, camera and HUD at runtime.
5. Check the Console for [Namma Yatra QA] startup wiring checks.

If Unity reports that UnityEngine.Input is disabled, set **Active Input Handling** to **Both** or **Input Manager (Old)** in Player Settings, then restart the Editor.

## Controls
See Docs/DRIVING_CONTROLS_QA.md for the full keyboard/touch map and test checklist.

## CrazyGames
- SDK bridge: Assets/Plugins/WebGL/CrazyGamesBridge.jslib
- Platform adapter: Assets/Scripts/Platform/CrazyGamesPlatform.cs
- Upload and release checklist: Docs/CRAZYGAMES_RELEASE.md

## Visual rendering and atmosphere
The detailing phase includes 12 planned rendering effects: procedural noise, normal maps, roughness maps, ambient occlusion, HDRI sky, soft shadows, planar reflections, subsurface-scattering approximation, particles, volumetric-light approximation, motion blur and color grading. See `Docs/VISUAL_RENDERING_ROADMAP.md` for implementation requirements, WebGL quality tiers and verification gates. These effects are specified but are not yet implemented; URP setup must be validated in Unity before enabling pipeline-specific features.

## Route accuracy
See Docs/REAL_WORLD_ROUTE.md. Do not invent road bends, junctions, buildings or landmarks and describe them as exact. OpenStreetMap-derived data must include attribution and comply with ODbL.

## Verification boundary
Repository source and scene wiring have been committed and statically inspected. Unity Editor compilation, Play Mode vehicle physics, browser input, WebGL build and CrazyGames Preview have **not** been executed in this environment. The project is a prototype foundation, not an upload-ready release.
