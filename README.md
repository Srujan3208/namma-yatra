# Namma Yatra

A 3D Indian auto-rickshaw driving simulator inspired by the real journey **Someshwara → Agumbe → Sringeri Sharadamba Temple**, Karnataka.

## Engine and target
- Unity 6.7 LTS baseline (6000.6.12f1)
- C# gameplay systems
- Primary release: CrazyGames (Unity WebGL)
- Landscape browser game; keyboard and touch controls
- Built-in Render Pipeline retained as the current WebGL compatibility baseline

## Current development slice
- Three-wheel, rear-wheel-drive auto-rickshaw physics, steering, forward/reverse, brakes and handbrake.
- Keyboard and simultaneous multi-button touch input, horn, headlights, speed HUD, reset, pause/resume, chase/cockpit cameras.
- OSM-derived Someshwara → Agumbe → Sringeri centreline, SRTM90m route elevation, road mesh and collider.
- Copernicus GLO-30 DSM terrain: generated 1025×1025 heightmap and metadata committed in Assets/Resources/RouteData, with runtime slope-aware grass/soil/rock texture layers and a narrow route-profile terrain cut to keep the road surface clear. Terrain is broad regional relief, not a bare-earth road engineering survey.
- OSM roadside extract: 86 road ways, 2 tagged bridges, 3 water polygons, 1 woodland polygon and 21 named landmarks.
- Runtime builds bridge blockouts, mapped water/reflection surfaces, mapped woodland tree clusters, landmark labels and any tagged barrier/drain/sign features present in the source extract.
- Road width profile supports numeric OSM width and shoulder-width tags, but this route extract has none; the 4.2 m road width remains provisional throughout. One shoulder presence tag has no numeric width.
- No OSM guardrail, retaining-wall or traffic-sign features were found in the current corridor extract. Do not mistake absent data for a confirmed absence on the real road.
- Procedural asphalt albedo, normal, roughness-derived smoothness and material AO textures.
- Poly Haven Rainforest Trail 1K CC0 HDRI, procedural fallback, environment cubemap, soft shadows, mist particles, camera color grade and subtle motion blur.
- OSM water uses throttled planar reflections; OSM woodland uses foliage transmission/SSS approximation and light shafts. Hardware-aware Low/Medium/High quality tiers adjust shadows, reflections, blur and frame-rate targets.
- CrazyGames SDK v3 bridge and platform lifecycle integration.

The current OSM dataset is not a road-edge survey. The Copernicus source is a DSM and cannot establish road-scale crossfall, width, shoulders, drains or retaining-wall heights. See Docs/PHASE_3_TERRAIN_AND_VALIDATION.md for measured coverage and limitations.

## Geospatial assets
The generated Copernicus terrain, OSM feature extract and Poly Haven HDRI are committed to branch phase-3/terrain-roadside-webgl. Re-run the **Build Namma Yatra route terrain and roadside data** workflow on that branch to refresh them from public sources.

## Open the prototype
1. Open this repository in Unity Hub using Unity 6000.6.12f1.
2. Install WebGL Build Support.
3. Open Assets/Scenes/NammaYatraPrototype.unity and press Play.
4. In Unity, run **Namma Yatra → Run Project & WebGL Preflight**.
5. Check the Console for [Namma Yatra QA] startup wiring checks.

If Unity reports that UnityEngine.Input is disabled, set Active Input Handling to Both or Input Manager (Old) in Player Settings, then restart the Editor.

## Controls and release
See Docs/DRIVING_CONTROLS_QA.md and Docs/CRAZYGAMES_RELEASE.md.

## Attribution
OSM-derived data is © OpenStreetMap contributors and licensed under ODbL 1.0. The HDRI is CC0 from Poly Haven. Copernicus DEM attribution and licence references are recorded in Docs/ASSET_ATTRIBUTION.md.

## Verification boundary
The geospatial generation workflow has succeeded and generated assets are committed. Unity Editor compilation, Play Mode driving, visual inspection, WebGL build/browser testing and CrazyGames Preview have **not** been executed in this environment. This branch is not yet a verified release build.
