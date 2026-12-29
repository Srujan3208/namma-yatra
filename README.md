# Namma Yatra

A 3D Indian auto-rickshaw driving simulator inspired by the real journey **Someshwara → Agumbe → Sringeri Sharadamba Temple**, Karnataka.

## Engine and target
- Unity 6.7 LTS baseline (6000.6.12f1)
- C# gameplay systems
- Primary release: CrazyGames (Unity WebGL)
- Landscape browser game; keyboard and simultaneous touch controls
- Built-in Render Pipeline retained as the WebGL compatibility baseline

## Current development slice
- Three-wheel, rear-wheel-drive auto-rickshaw physics, steering, forward/reverse, brakes and handbrake.
- Keyboard and multi-button touch input, horn, headlights, speed HUD, reset, pause/resume, chase/cockpit cameras.
- OSM-derived Someshwara → Agumbe → Sringeri centreline, route elevation, densified 8 m road mesh and collider.
- Copernicus GLO-30 DSM terrain: generated 1025×1025 heightmap over 24 km square, slope-aware grass/soil/rock layers and a narrow route-profile cut. The effective DEM source resolution remains nominally 30 m.
- OSM roadside extract: 86 road ways, 2 bridges, 3 water polygons, 1 woodland polygon and 21 named landmarks.
- Photo-evidence models: Someshwara Wildlife Sanctuary welcome sign, one Agumbe Ghat steel guardrail vignette and one concrete retaining-wall vignette and one DEM-inferred uphill U-channel drain. The photo camera-point anchors and 8 m extents are approximations; the drain is conceptual, not survey-verified.
- Road widths vary by numeric OSM tags where available, otherwise by explicit OSM highway-class/lane estimates. Current extract has no numeric width tags; 934/935 route control points match a road way. One shoulder=both section generates a 0.45 m per-side shoulder estimate. Five unmatched/unclassified points retain the 4.2 m fallback. These are estimates, not measured carriageway widths.
- Drainage geometry supports mapped OSM ditch/drain tags; none were found in this corridor, so one short DEM-inferred uphill U-channel is used as a clearly labelled visual approximation rather than claiming a surveyed drain.
- Procedural asphalt noise, normal, roughness-derived smoothness and material AO, plus screen-space AO.
- All twelve requested visual effects have runtime implementations: HDRI sky, soft shadows, planar water reflections, foliage transmission/SSS approximation, mist particles, light-shaft approximation, directional camera-motion blur and color grading.
- Hardware-aware Low/Medium/High settings adjust shadows, AO, reflections, blur and frame-rate target.
- Editor build processor automatically configures WebGL IL2CPP, .NET Standard, Linear color, Brotli + decompression fallback, data caching, hashed files, threads-off and a 1 GB maximum memory ceiling.
- CrazyGames SDK v3 bridge and platform lifecycle integration.

The Copernicus DEM is a DSM, not a bare-earth survey. It cannot establish road-scale crossfall, road-edge widths, drains or retaining-wall heights. See Docs/PHASE_3_TERRAIN_AND_VALIDATION.md for exact source coverage and confidence boundaries.

## Phase 2 completion
See Docs/PHASE_2_COMPLETION_REPORT.md for delivered scope, static validation results and verification boundaries.

## Validation workflows
- Tools/validate_phase2_assets.py validates geospatial data, binary heightmap, HDRI/shader assets and C# syntax.
- Assets/Editor/NammaYatraWebGLBuildProcessor.cs applies and verifies the WebGL player configuration before every WebGL build.
- .github/workflows/phase2-static-validation.yml runs on pushes and pull requests.
- Assets/Tests/PlayMode/RouteRuntimePlayModeTests.cs is the Play Mode runtime smoke test.
- .github/workflows/unity-playmode-validation.yml runs Unity 6000.6.12f1 via GameCI.
- .github/workflows/webgl-build-validation.yml builds the WebGL player.
- Latest CI run on 2026-12-29: static validation passed; Unity Play Mode integration test passed (1/1); Unity 6000.6.12f1 WebGL IL2CPP build completed successfully and uploaded as the NammaYatra-WebGL workflow artifact.
- Latest preview deployment is READY at https://namma-yatra-html5-preview-6p97oebi4-projects-6d8c.vercel.app for commit fcaa194731ac54feecee3d5fa06246d5f5b600aa on branch unity6/crazygames-complete. The stable preview alias is https://namma-yatra-html5-preview.vercel.app.

## Open the prototype
1. Open in Unity Hub using Unity 6000.6.12f1 with WebGL Build Support installed.
2. Open Assets/Scenes/NammaYatraPrototype.unity and press Play.
3. Run **Namma Yatra → Run Project & WebGL Preflight**.
4. Check the Console for [Namma Yatra QA] and [Namma Yatra PlayMode] messages.

If Unity reports that UnityEngine.Input is disabled, set Active Input Handling to Both or Input Manager (Old) in Player Settings, then restart the Editor.

## Attribution
OSM-derived data is © OpenStreetMap contributors and licensed under ODbL 1.0. HDRI is CC0 from Poly Haven. Copernicus DEM and Wikimedia photo-evidence references are documented in Docs/ASSET_ATTRIBUTION.md.

## Verification boundary
The latest CI confirms static validation, one Play Mode integration smoke test, and a successful WebGL build. The preview page responds and serves the Namma Yatra loader, but a live browser confirmation that the 3D scene fully renders and can be driven has not yet been completed. Full 36.28 km manual route driving, cross-device/browser profiling, performance benchmarking and CrazyGames Preview review remain release QA tasks. Do not describe the game as CrazyGames-approved or published until the platform review is completed.
