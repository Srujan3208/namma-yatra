# Namma Yatra — visual rendering and atmosphere specification

The route scene uses Unity's Built-in Render Pipeline as its WebGL compatibility baseline. No unverified URP migration is included.

## All twelve requested effects

| # | Effect | Implementation |
|---:|---|---|
| 1 | Procedural noise | Deterministic multi-scale Perlin asphalt albedo. |
| 2 | Normal maps | Generated tangent-space asphalt normal texture. |
| 3 | Roughness map | Roughness-derived smoothness packed into metallic-map alpha. |
| 4 | Ambient occlusion | Material AO texture plus depth-tap screen-space AO in the camera post shader. |
| 5 | HDRI sky | Poly Haven Rainforest Trail 1K CC0 panorama with procedural fallback. |
| 6 | Soft shadows | Soft directional shadows; adaptive shadow distance/resolution. |
| 7 | Planar reflection | Low-resolution, throttled planar reflection camera on mapped water polygons; receiver water excluded from reflection culling. |
| 8 | Subsurface scattering | Foliage back-light transmission approximation; not physically based SSS. |
| 9 | Particles | Low-count atmospheric mist system following the rickshaw. |
| 10 | Volumetric light | Transparent forest light-shaft geometry; not full volumetric fog. |
| 11 | Motion blur | Five-tap directional screen-space blur from camera pose delta; no temporal ghosting buffer. |
| 12 | Color grade | Exposure, contrast, saturation, warm shift and soft highlight shoulder. |

## Adaptive quality tiers

A hardware-aware runtime controller chooses Low/Medium/High from reported RAM, graphics memory and CPU cores. It configures frame-rate target, shadow mode/distance/resolution, antialiasing, AO strength, motion blur, planar reflection resolution/update rate and shaft visibility. These thresholds are heuristics and require device profiling.

- High: HDRI, soft shadows, stronger AO, subtle motion blur, throttled planar reflections, foliage transmission, shafts and mist.
- Medium: reduced shadows, AO, blur and reflection resolution/update frequency.
- Low: no planar reflections, no shafts or motion blur, reduced shadows/particles, basic AO and restrained grade.

## WebGL compatibility choices

- Built-in Render Pipeline remains selected; no URP package or pipeline asset is declared.
- The WebGL runtime uses the HDRI/procedural skybox for environment reflections and skips runtime cubemap capture.
- Planar reflections use a dedicated Water layer excluded from reflection-camera rendering.
- Custom shaders are loaded from Resources to avoid shader stripping.
- Camera post-processing is a single Built-in OnRenderImage pass combining SSAO, camera-motion blur and color grade.
- The WebGL static CI validates source/assets; GameCI Play Mode and WebGL build workflows are configured. They require Unity activation secrets (UNITY_LICENSE, or UNITY_EMAIL/UNITY_PASSWORD for Personal, plus UNITY_SERIAL for Pro). The static validator passed; GameCI Play Mode/WebGL jobs are blocked until Unity activation secrets are added (see Docs/UNITY_CI_SETUP.md). A successful browser run and target-device profile are still required before release certification.

## Verification boundary

All twelve effects now have runtime source implementations and are wired into the bootstrap/OSM environment. Approximation boundaries are documented above. Do not claim physical SSS, full volumetric fog, surveyed road dimensions or WebGL performance certification without corresponding evidence.
