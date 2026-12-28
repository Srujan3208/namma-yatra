# Namma Yatra

A 3D Indian auto-rickshaw driving simulator inspired by the real journey **Someshwara → Agumbe → Sringeri Sharadamba Temple**, Karnataka.

## Engine and target
- Unity 6.7 LTS baseline (6000.6.12f1)
- C# gameplay systems
- Primary release: CrazyGames (Unity WebGL)
- Landscape browser game; keyboard and touch controls
- Current rendering baseline: Built-in Render Pipeline; no unverified URP migration

## Current development slice
- Three-wheel, rear-wheel-drive auto-rickshaw physics.
- Forward/reverse, steering, service brake and rear handbrake.
- Keyboard and simultaneous multi-button touch input.
- Horn tone, headlights, speed HUD, reset and pause/resume.
- Chase and cockpit camera modes.
- OSM-derived Someshwara → Agumbe → Sringeri centreline with SRTM90m interpolated route elevation and runtime road mesh/collider.
- Road width profile uses numeric OSM width tags where available; unknown sections retain the explicitly provisional 4.2 m fallback.
- Numeric OSM shoulder-width tags can create shoulder strips; unmeasured shoulder widths are not inferred from lane count or shoulder presence tags.
- Copernicus GLO-30 terrain acquisition pipeline (1025×1025 heightmap) and Unity runtime terrain loader. Generated binary assets are produced by GitHub Actions, not checked in until that workflow succeeds.
- Overpass extraction pipeline for source-tagged road, bridge, guardrail, retaining-wall, drainage, sign and named-landmark geometry.
- Runtime OSM blockout builders for tagged roadside features; dimensions without OSM measurements remain visual approximations.
- Deterministic procedural asphalt albedo, normal, roughness-derived smoothness and material AO textures.
- Procedural skybox, generated environment cubemap, soft directional shadows and low-count atmospheric mist.
- Built-in camera color grading and subtle optional history-based motion blur.
- Planar reflection, foliage transmission and light-shaft shaders/components are available for authored surfaces/foliage; they are not activated on invented scene objects.
- Temporary curved test road remains as a fallback when route data is unavailable.
- Startup wiring diagnostics.
- CrazyGames SDK v3 bridge, gameplay lifecycle, audio mute setting and ad callback integration.

The route and roadside geometry remain map-data reconstructions, not a survey-grade engineering model. The Copernicus GLO-30 input is a DSM (vegetation/buildings can influence height), and its 30 m source spacing cannot reproduce road-scale crossfall, drainage or wall profiles.

## Geospatial asset generation
1. Open GitHub Actions in this repository.
2. Run **Build Namma Yatra route terrain and roadside data** on branch phase-3/terrain-roadside-webgl.
3. The workflow crops/reprojects Copernicus GLO-30, extracts OSM roadside geometry and commits generated Resources assets to that branch.
4. If either upstream source is unavailable or validation fails, the workflow fails rather than generating fake terrain/features.

## Open the prototype
1. Open this repository folder in Unity Hub using Unity 6000.6.12f1.
2. Install WebGL Build Support if you intend to build for CrazyGames.
3. Open Assets/Scenes/NammaYatraPrototype.unity.
4. Press Play. Runtime systems load the route, generated terrain and OSM roadside assets when present.
5. Check the Console for [Namma Yatra QA] startup wiring checks.

If Unity reports that UnityEngine.Input is disabled, set **Active Input Handling** to **Both** or **Input Manager (Old)** in Player Settings, then restart the Editor.

## Controls
See Docs/DRIVING_CONTROLS_QA.md for the full keyboard/touch map and test checklist.

## CrazyGames
- SDK bridge: Assets/Plugins/WebGL/CrazyGamesBridge.jslib
- Platform adapter: Assets/Scripts/Platform/CrazyGamesPlatform.cs
- Upload and release checklist: Docs/CRAZYGAMES_RELEASE.md

## Rendering effects
See Docs/VISUAL_RENDERING_ROADMAP.md and Docs/WEBGL_RENDERING_EFFECTS.md for implementation state, Built-in pipeline decisions and quality tiers. The code has not yet passed Unity shader compilation, Play Mode inspection or a WebGL build.

## Route accuracy and data attribution
See Docs/REAL_WORLD_ROUTE.md, Docs/PHASE_3_TERRAIN_AND_VALIDATION.md and Docs/ASSET_ATTRIBUTION.md. The in-game HUD displays OpenStreetMap attribution; OSM-derived data is licensed under ODbL 1.0. Preserve attribution and comply with ODbL when redistributing the game. Copernicus DEM terms are linked in the terrain metadata/docs.

## Verification boundary
Source changes are committed on the phase-3/terrain-roadside-webgl branch and statically inspected. The geospatial workflow has not yet produced its generated assets. Unity Editor compilation, terrain/road contact inspection, complete Play Mode vehicle physics, browser input, WebGL build and CrazyGames Preview have **not** been executed in this environment. The project is not yet a verified release build.
