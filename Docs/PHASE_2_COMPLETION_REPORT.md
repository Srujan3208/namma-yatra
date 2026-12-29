# Phase 2 completion report — Namma Yatra

**Branch:** phase-3/terrain-roadside-webgl  
**Latest commit:** 740c107ef100b97966dcb258080ead1476c221f4  
**Status:** source implementation complete; Unity runtime certification is externally blocked by missing Unity activation secrets.

## Delivered

### Terrain and route
- Copernicus DEM GLO-30 DSM processed into a 1025×1025 heightmap over a 24 km square.
- Unity Terrain is generated at runtime with slope-aware grass, soil and rock layers.
- A narrow terrain cut follows the imported route profile to keep the road above the regional DSM.
- Road mesh is densified to a maximum 8 m spacing, has a subtle centre crown, variable OSM-class/lane-based width estimates and separate shoulder strips.
- Road and shoulder meshes both have collision meshes.

### Roadside environment
- 2 OSM-tagged bridge deck blockouts.
- 3 mapped water polygons with throttled planar reflections.
- 1 mapped woodland polygon with 120 deterministic tree placements, foliage transmission and light-shaft effects.
- 21 named OSM landmarks.
- 1 photo-evidence Someshwara Wildlife Sanctuary welcome sign.
- 1 photo-evidence Agumbe Ghat guardrail vignette.
- 1 photo-evidence Agumbe Ghat concrete retaining-wall vignette.
- 1 short DEM-inferred uphill U-channel drainage vignette.

### All twelve requested rendering effects
1. Procedural asphalt noise.
2. Tangent-space normal map.
3. Roughness-derived smoothness map.
4. Material AO plus depth-based screen-space AO.
5. Poly Haven CC0 HDRI sky with procedural fallback.
6. Soft directional shadows.
7. Planar water reflections with recursion/layer protection and throttling.
8. Foliage transmission as an SSS approximation.
9. Atmospheric mist particles.
10. Forest light-shaft approximation.
11. Five-tap directional camera-motion blur.
12. Exposure/contrast/saturation/warmth color grade.

The Built-in Render Pipeline is retained. A WebGL build processor configures IL2CPP, .NET Standard, Linear color, Brotli compression with fallback, data caching, hashed files, threads disabled, explicit-exception-only support and a 1024 MB maximum heap. Adaptive Low/Medium/High runtime quality settings adjust shadows, AO, blur, reflections and shafts.

### Automated checks
- Geospatial generation workflow succeeded.
- Static validation passed on the latest branch commit.
- 935 route control points are finite and the two legs join exactly.
- 934/935 route control points match an OSM road way within 8 m.
- 446 route control points receive the tagged shoulder estimate.
- C# syntax parser passed all 20 C# source files.
- A Unity Play Mode integration test now checks route collider coverage at regular intervals across the full route, terrain clearance, width variation, shoulder collider, three-wheel contact, bridges, landmarks, photo-evidence barriers, drain, reflections, particles, light shafts and camera effects.

## Evidence and accuracy boundaries

- Copernicus GLO-30 is a 30 m DSM, not a bare-earth road survey.
- The route extract has no numeric road-width or shoulder-width tags. Highway-class/lane-based widths are explicit estimates; the 4.2 m value remains only as an unmatched fallback.
- One shoulder=both tag yields a 0.45 m per-side estimate. This is not a measured shoulder.
- The photo GPS coordinates are camera viewpoints. The sign/barrier offsets and 8 m spans are visual approximations.
- The drainage vignette is a conceptual DEM-inferred channel, not a verified drain.
- No continuous guardrail or drainage network is fabricated from absent data.

## External blocker — Unity activation

GameCI Play Mode and WebGL build jobs were attempted. They stop before Unity compilation because the GitHub repository has no Unity activation secrets configured. The job log explicitly reports that UNITY_LICENSE is empty and no UNITY_SERIAL is present.

To unlock both workflows, follow Docs/UNITY_CI_SETUP.md:
- Personal: UNITY_LICENSE + UNITY_EMAIL + UNITY_PASSWORD.
- Pro/Plus: UNITY_SERIAL + UNITY_EMAIL + UNITY_PASSWORD.

After adding the secrets, rerun **Namma Yatra Unity Play Mode validation** and **Namma Yatra WebGL build validation** from GitHub Actions. The current environment has no Unity Editor installation, so it cannot substitute for those Unity runs.

The source implementation is complete; do not mark the route or WebGL player runtime-verified until those licensed Editor tests and a browser run pass. The Phase 2/3 branch is separate; main/production was not modified.


## CI revalidation update — 2026-12-29

This section supersedes the earlier Unity-activation blocker above for the current `unity6/crazygames-complete` branch at commit `fcaa194731ac54feecee3d5fa06246d5f5b600aa`.

- Unity activation succeeded in GitHub Actions using the repository's configured secrets.
- Static validation workflow completed successfully.
- Unity 6000.6.12f1 Play Mode integration test completed successfully: 1 test passed, 0 failed. The test output confirms the startup/menu structural checks and route/terrain/three-wheel vehicle/roadside/rendering smoke checks passed.
- Unity 6000.6.12f1 WebGL IL2CPP build completed successfully. The log reports `Build Finished, Result: Success` and `Build succeeded!`.
- WebGL artifact: `NammaYatra-WebGL`, 7,891,904 bytes, artifact ID `18138936000`; available until 2027-03-29.
- Vercel preview deployment is READY for the same commit at https://namma-yatra-html5-preview-6p97oebi4-projects-6d8c.vercel.app. The stable alias is https://namma-yatra-html5-preview.vercel.app.
- The preview HTML responds with the Namma Yatra title and Unity loading shell. A live browser confirmation of the fully rendered 3D scene and driving controls remains outstanding; it was not possible to complete browser automation in this session because the browser automation wallet balance was insufficient.
- Full-route manual driving, browser/device performance profiling and CrazyGames Preview/review remain release gates. Successful CI does not imply CrazyGames approval or publication.
