# Built-in WebGL rendering effects

The project remains on Unity's Built-in Render Pipeline. The checked-in project has no URP package or pipeline asset, so this work avoids an unverified pipeline migration.

## Implemented and scene-integrated effects

- **HDRI sky:** Poly Haven Rainforest Trail 1K CC0 panorama is downloaded into Resources and loaded by the runtime skybox bootstrap when present. A procedural skybox remains the fallback. This HDRI provides generic forest ambience; it is not a photograph of the Karnataka route.
- **Environment reflections:** the configured skybox is captured into a compact 128px cubemap and assigned as the custom reflection environment.
- **Color grade:** Built-in camera shader adjusts exposure, contrast, saturation, warm shift and highlight shoulder.
- **Motion blur:** subtle previous-frame blend is enabled on the main camera. It is deliberately weak and should be disabled on Low tier or if cockpit clarity suffers.
- **Planar reflection:** OSM-mapped water polygons receive the planar water material and throttled reflection camera. Updates are rate-limited and the UI layer is excluded.
- **Foliage transmission / SSS approximation:** OSM woodland polygons receive deterministic low-poly tree clusters with a backlight transmission shader. This is a lightweight approximation, not physically based SSS.
- **Volumetric light approximation:** mapped woodland clusters receive a small number of transparent light-shaft volumes. This is not full volumetric fog or raymarched lighting.
- **Atmosphere:** low-count mist particles and soft directional shadows are configured by the runtime prototype bootstrap.
- **Adaptive quality:** a runtime hardware-aware tier controller sets shadow distance/resolution, antialiasing, target frame rate, motion blur, planar-reflection resolution/update interval and light-shaft visibility.

## WebGL quality policy

- High: 1K HDRI, environment cubemap, color grade, subtle motion blur, throttled planar reflections, mapped woodland transmission, light shafts, mist and soft shadows.
- Medium: lower shadow distance, reduced particle counts, lower reflection resolution/update rate, reduced motion blur.
- Low: procedural sky fallback or HDRI with minimal exposure, color grade only, no motion blur/reflections/shafts, reduced particles and shadows.

## Source-data constraints

The current OSM extract contains 3 mapped water polygons and 1 mapped woodland polygon in the route corridor. Water and woodland effects are only built within those mapped features. No arbitrary puddles or forest patches are added. Tree species and exact individual tree locations are not represented by OSM; the tree cluster is procedural visual fill within the mapped woodland polygon.

## Validation status

The project has not yet been imported/compiled or visually inspected in Unity 6000.6.12f1. WebGL shader compatibility, reflection cost, camera-history blur, browser memory and actual frame rate remain unverified. The project preflight is available from **Namma Yatra → Run Project & WebGL Preflight** in the Unity Editor, but it has not been run here.
