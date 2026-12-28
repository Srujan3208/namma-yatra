# Namma Yatra — visual rendering and atmosphere specification

This is the approved visual-effects scope for the real Someshwara → Agumbe → Sringeri route. The project currently uses Unity's Built-in Render Pipeline as its compatibility baseline; it has not been migrated to URP.

## Rendering architecture
- Built-in pipeline retained because the checked-in project has no URP package/assets and a pipeline switch has not been compiled or WebGL-tested in Unity 6000.6.12f1.
- Scalable High, Medium and Low/WebGL quality tiers; expensive effects need graceful fallbacks.
- Physically based materials keep roughness/smoothness conversion explicit.
- Texture sizes, reflection render textures, particle counts and post-processing resolution must stay within browser/mobile budgets.

## Required effects

| # | Effect | Implementation status |
|---:|---|---|
| 1 | Procedural noise | Implemented for runtime asphalt texture variation. |
| 2 | Normal maps | Generated tangent-space asphalt normal map implemented. |
| 3 | Roughness map | Roughness-derived smoothness alpha implemented for Standard metallic workflow. |
| 4 | Ambient occlusion | Generated material AO map implemented; not screen-space AO. |
| 5 | HDRI sky | No photographic HDRI asset yet. Procedural skybox plus generated 128px environment cubemap capture implemented as a lightweight fallback. |
| 6 | Soft shadows | Directional soft shadows configured; needs Play Mode/WebGL tuning. |
| 7 | Planar reflection | Reflection-camera component and planar water shader authored. Not enabled because no verified puddle/water surface is in the route scene. |
| 8 | Subsurface scattering | Foliage backlight/transmission shader authored as a low-cost SSS approximation. Not yet assigned to modeled foliage. |
| 9 | Particles | Low-count atmospheric mist particle system implemented. |
| 10 | Volumetric light | Transparent light-shaft volume shader authored. Not yet placed on verified canopy gaps; not full volumetric fog. |
| 11 | Motion blur | Subtle previous-frame blend implemented in Built-in camera effect; must be disabled/reduced on Low tier and checked for cockpit clarity. |
| 12 | Color grade | Built-in camera grade implemented (exposure, contrast, saturation, warm shift and highlight shoulder). HUD is rendered by camera/UI ordering and needs visual validation. |

## Quality tiers

### High
- Procedural environment cubemap, soft shadows, selected planar reflections, foliage transmission, authored shafts, subtle motion blur and color grading.
- PBR normal/roughness/AO materials and procedural surface variation.

### Medium
- Lower-resolution textures, reduced shadow distance, reduced particle counts, throttled planar reflections and light shafts.
- Motion blur reduced or disabled if frame time/clarity requires.

### Low / CrazyGames fallback
- Simple procedural sky, material AO, basic shadows, no planar reflection, no shafts, no motion blur, reduced particles and restrained color grade.
- Normal/roughness maps remain where affordable.

## Performance and verification gates
1. Compile every shader in Unity 6000.6.12f1.
2. Verify each effect in Play Mode in daylight, shade, wet-road test material and dusk/headlamp conditions.
3. Profile CPU/GPU frame time, memory and WebGL download size at desktop and mobile resolutions.
4. Confirm reflections do not recursively render and do not include HUD layers.
5. Confirm no pink/magenta materials in WebGL and quality fallbacks work.
6. Keep motion blur and shafts optional; driving clarity and stable frame rate take priority.
7. Do not mark any effect complete until visually inspected in Play Mode and included in a successful WebGL build.

## Verification boundary
The source components are implemented but have not been imported/compiled or visually verified by the Unity Editor in this environment. The procedural cubemap is not a photographic HDRI; planar reflection, foliage transmission and shafts are authored building blocks awaiting appropriate scene surfaces/foliage. WebGL support and performance remain unvalidated.
