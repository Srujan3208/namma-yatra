# Namma Yatra — visual rendering and atmosphere specification

The route scene uses Unity's Built-in Render Pipeline as its compatibility baseline. No URP package or pipeline asset is declared, so no unverified pipeline migration has been made.

## Required effects

| # | Effect | Implementation status |
|---:|---|---|
| 1 | Procedural noise | Implemented for runtime asphalt texture variation. |
| 2 | Normal maps | Generated tangent-space asphalt normal map implemented. |
| 3 | Roughness map | Roughness-derived smoothness alpha implemented for Standard metallic workflow. |
| 4 | Ambient occlusion | Generated material AO map implemented; not screen-space AO. |
| 5 | HDRI sky | Poly Haven Rainforest Trail 1K CC0 HDRI bundled by the asset workflow and loaded at runtime; procedural sky fallback retained. |
| 6 | Soft shadows | Directional soft shadows configured; Play Mode/WebGL tuning remains open. |
| 7 | Planar reflection | Planar water shader/reflection camera attached to OSM-mapped water polygons; low-resolution, throttled updates. |
| 8 | Subsurface scattering | Foliage transmission shader assigned to procedural tree clusters inside mapped OSM woodland; low-cost approximation, not physical SSS. |
| 9 | Particles | Low-count atmospheric mist particle system implemented. |
| 10 | Volumetric light | Transparent light-shaft volumes spawned within mapped woodland; approximation, not full volumetric fog. |
| 11 | Motion blur | Subtle previous-frame blend implemented in Built-in camera effect; disable/reduce on Low tier and verify cockpit clarity. |
| 12 | Color grade | Built-in camera grade implemented (exposure, contrast, saturation, warm shift and highlight shoulder). |

## Quality tiers

A hardware-aware runtime configurator applies Low/Medium/High settings from reported system RAM, graphics memory and processor count. It sets target frame rate, shadows, shadow distance, antialiasing, motion blur, reflection resolution/update interval and shaft visibility. These thresholds are initial heuristics and need device profiling.

### High
- 1K HDRI, environment cubemap, soft shadows, selected planar reflections, foliage transmission, light shafts, subtle motion blur and color grading.
- PBR normal/roughness/AO materials and procedural asphalt variation.

### Medium
- Lower-resolution reflections, reduced shadow distance, reduced particle counts, throttled planar reflections and light shafts.
- Motion blur reduced or disabled if frame time/clarity requires.

### Low / CrazyGames fallback
- Procedural sky fallback, material AO, basic shadows, no planar reflection, no shafts, no motion blur, reduced particles and restrained color grade.
- Normal/roughness maps remain where affordable.

## Performance and verification gates
1. Compile every shader in Unity 6000.6.12f1.
2. Verify all effects in Play Mode at daylight, shade, rain/wet-road and dusk/headlamp conditions.
3. Profile CPU/GPU frame time, memory and WebGL download size at desktop and mobile resolutions.
4. Confirm reflections do not recursively render and do not include UI.
5. Confirm no pink/magenta materials in WebGL and quality fallbacks work.
6. Keep motion blur and shafts optional; driving clarity and stable frame rate take priority.
7. Do not mark the pipeline WebGL-validated until a successful browser build and runtime test.

## Verification boundary
All twelve effects now have a source implementation; HDRI, camera grade/blur, mapped water reflections, mapped woodland transmission/shafts and mist/shadows are wired into the runtime scene. The project has not yet been imported/compiled or visually verified by Unity Editor. WebGL support, performance and final appearance remain unvalidated.
