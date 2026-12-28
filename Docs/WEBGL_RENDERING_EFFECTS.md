# Built-in WebGL rendering effects

The project remains on Unity Built-in Render Pipeline. It deliberately avoids an unverified URP migration.

## Runtime integration

- HDRI sky: Poly Haven Rainforest Trail 1K CC0 panorama loaded from Resources, with procedural skybox fallback.
- Environment reflections: WebGL uses Unity's skybox reflection mode; desktop builds can capture a compact 128px cubemap.
- Color grade: exposure, contrast, saturation, warm shift and highlight shoulder.
- Motion blur: five-tap directional blur from camera pose delta. It avoids history-buffer ghosting and is disabled on Low tier.
- Screen-space AO: eight depth taps around each pixel, combined with the procedural asphalt material AO texture.
- Planar reflection: OSM water polygons use a reflection camera with mirrored orientation, oblique clip plane, recursion guard, water-layer exclusion and throttled updates.
- Foliage transmission / SSS approximation: deterministic tree clusters inside the mapped woodland polygon use a back-light transmission shader; not physical SSS.
- Volumetric light approximation: low-count transparent light-shaft volumes within mapped woodland; not raymarched fog.
- Atmosphere: low-count mist particles and soft directional shadows.
- Adaptive quality: runtime Low/Medium/High tier sets shadows, antialiasing, AO, motion blur, planar-reflection resolution/update interval and shaft visibility.

## Player build configuration\n\nAssets/Editor/NammaYatraWebGLBuildProcessor.cs automatically applies settings before every WebGL build and is also available from the Namma Yatra menu: IL2CPP, .NET Standard API compatibility, Linear color space, Brotli compression with decompression fallback, data caching, hashed filenames, threads disabled (no COOP/COEP dependency), explicit-exception-only support and a 1024 MB maximum heap. The preflight menu applies and checks these settings.\n\n## WebGL quality policy

- High: 1K HDRI, soft shadows, stronger AO, subtle motion blur, low-resolution planar reflections, mapped woodland transmission, shafts and mist.
- Medium: lower shadow distance/resolution, AO and blur; reduced reflection resolution/update frequency.
- Low: no planar reflection, shafts or motion blur; reduced shadows/particles and low AO.

## Source-data constraints

The OSM extract contains 3 mapped water polygons and 1 mapped woodland polygon. Water/woodland effects are built only within those polygons. Tree species and exact individual tree locations are not represented by OSM; the 120 tree placements are procedural visual fill within the mapped woodland polygon.

## Validation

The static validation workflow checks asset presence, route/OSM geometry, heightmap byte length, shader inclusion and C# syntax. The Play Mode integration test and WebGL build workflows use GameCI and require Unity activation secrets: UNITY_LICENSE (.ulf) + UNITY_EMAIL + UNITY_PASSWORD for Personal, or UNITY_EMAIL + UNITY_PASSWORD + UNITY_SERIAL for Pro. The static validator passed, but GameCI Play Mode/WebGL jobs are blocked until Unity activation secrets are added (see Docs/UNITY_CI_SETUP.md). Browser runtime compatibility, frame time, memory, mobile performance and CrazyGames Preview remain separate release gates.
