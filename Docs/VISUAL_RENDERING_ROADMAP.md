# Namma Yatra — visual rendering and atmosphere specification

This is the approved visual-effects scope for the environment/detailing phase. These effects must enhance the real Someshwara → Agumbe → Sringeri route without compromising the driving camera, readability, mobile/browser performance, or CrazyGames WebGL compatibility.

## Rendering architecture

- Evaluate Unity Universal Render Pipeline (URP) as the primary renderer before implementing post-processing. The current repository does not declare URP and currently creates materials with built-in/URP shader fallbacks; do not assume URP renderer features or Volume overrides are active.
- Keep a scalable quality profile: High, Medium and Low/WebGL. Every expensive effect must be configurable and have a graceful fallback.
- Avoid switching the project render pipeline until the Unity 6000.6.12f1 Editor can import, compile and build-test the pipeline assets.
- Use physically based materials with consistent roughness/smoothness interpretation. Unity's common Lit workflows expose smoothness rather than a direct roughness input; convert correctly rather than wiring a roughness map as smoothness unchanged.
- Keep material texture sizes, reflection render textures, particle counts and post-processing resolution within WebGL budgets.

## Required effects

| # | Effect | Intended use and implementation requirement |
|---:|---|---|
| 1 | Procedural noise | Multi-scale noise for road/asphalt variation, soil, foliage breakup, weathering and terrain detail. Use deterministic seeds and distance/LOD-aware detail. |
| 2 | Normal maps | Tangent-space normal maps for asphalt aggregate, tyre rubber, painted metal, fabric, mud and rock. Import as Normal Map and validate tangent/UV quality. |
| 3 | Roughness map | Per-pixel surface response for wet/dry road, paint, rubber, glass and soil. Convert roughness to the renderer's smoothness convention where required. |
| 4 | Ambient occlusion | Baked AO for static environment assets and screen-space AO only on supported quality tiers. Avoid excessive dark halos. |
| 5 | HDRI sky | Realistic sky environment with a licensed HDRI/cubemap, exposure and horizon matching the Western Ghats. Provide a lightweight sky fallback for WebGL. |
| 6 | Soft shadows | Directional sunlight with filtered soft shadows, tuned cascades and distance. Disable/reduce on low tier if frame time requires. |
| 7 | Planar reflection | Real-time planar reflection for selected wet road/water surfaces only, using a low-resolution reflection camera, clip plane, recursion guard and update throttling. Do not enable globally. |
| 8 | Subsurface scattering | Use a restrained foliage/leaf translucency approximation or supported custom shader. Full physically based SSS is not assumed to be available in the selected WebGL renderer; provide a cheaper backlight/transmission fallback. |
| 9 | Particles | Dust, tyre grit, light rain, road spray, insects and subtle environment particles. Pool systems, cap emission and use collision sparingly. |
| 10 | Volumetric light | Sun shafts through forest canopy and headlamp beams using low-cost froxel/shaft approximation or authored geometry. Full volumetric fog is optional and must be disabled on low tier. |
| 11 | Motion blur | Camera/vehicle motion blur only when supported by the chosen renderer and device tier. Keep subtle and disable by default for low-end/mobile WebGL and cockpit clarity. |
| 12 | Color grade | Filmic tone mapping, exposure, contrast, white balance and restrained saturation to create a humid Western Ghats look. Keep HUD colors readable and avoid crushing shadows. |

## Quality tiers and acceptance criteria

### High
- HDRI environment, soft shadows, selected planar reflections, SSAO, particles, volumetric light approximation, subtle motion blur and color grading.
- PBR normal/roughness/AO materials and procedural surface variation.

### Medium
- Lower-resolution textures, reduced shadow distance, reduced particle counts, throttled planar reflections, lighter AO and volumetric shafts.
- Motion blur disabled unless measured performance allows.

### Low / CrazyGames fallback
- Simple sky, baked or material AO, basic shadows, no planar reflection, no expensive volumetrics, no motion blur, reduced particles and restrained color grade.
- Normal/roughness maps remain where affordable; procedural detail uses inexpensive shader noise or baked textures.

## Performance and verification gates

1. Select and pin a compatible render-pipeline package version for Unity 6000.6.12f1.
2. Import and compile in Unity Editor with zero errors and no missing shader variants.
3. Verify each effect in a representative route scene in daylight, shade, rain/wet road and dusk/headlamp conditions.
4. Profile GPU and CPU frame time, memory and WebGL download size at desktop and mobile resolutions.
5. Confirm reflections do not render the reflection camera recursively and do not reflect the HUD.
6. Confirm materials do not become pink/magenta in WebGL and that fallback quality tiers work.
7. Keep motion blur and volumetric effects optional; gameplay clarity and stable frame rate take priority.
8. Do not mark any effect complete until it is implemented, visually inspected in Play Mode and included in a successful WebGL build.

## Current implementation status — Phase 2

| Effect | Current project status |
|---|---|
| Procedural noise | Implemented in runtime asphalt texture generation using deterministic multi-scale Perlin noise. |
| Normal maps | Implemented as generated tangent-space asphalt normal texture. |
| Roughness map | Implemented as a roughness-derived smoothness alpha map for the Standard metallic workflow. |
| Ambient occlusion | Implemented as a subtle generated material occlusion map; not screen-space AO. |
| HDRI sky | Not yet implemented. A procedural skybox fallback is active; licensed HDRI still required. |
| Soft shadows | Configured on the directional sun with high shadow resolution and bounded shadow distance. |
| Planar reflection | Not implemented; needs a dedicated reflection camera/custom shader and a quality-tier fallback. |
| Subsurface scattering | Not implemented; planned as a foliage transmission approximation. |
| Particles | Implemented as a low-count, subtle Western Ghats mist particle system following the vehicle. |
| Volumetric light | Not implemented; requires a lightweight shaft/beam approximation for WebGL. |
| Motion blur | Not implemented; optional and disabled until performance and clarity are verified. |
| Color grade | Not implemented as a post-process; current sky/fog/ambient palette is only a lighting baseline. |

The repository still does not declare URP or contain URP pipeline assets. Do not add pipeline-specific Volume effects until the Unity 6000.6.12f1 Editor can import, compile and build-test the selected package. The current effects are source implementations only and have not been visually verified in Play Mode or WebGL.
