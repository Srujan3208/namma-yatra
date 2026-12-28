# Built-in WebGL rendering effects

The project remains on Unity's Built-in Render Pipeline because the checked-in project does not yet contain URP assets or a validated URP package version for the pinned editor. These additions are intentionally lightweight and avoid a pipeline migration.

## Implemented source components

- Procedural environment cubemap capture from the configured skybox, assigned as the custom reflection environment. This is a generated cubemap, not a photographic HDRI.
- Built-in camera color grade and subtle previous-frame blending in a single low-cost shader. Motion blur is deliberately weak and can be disabled in the component; low-tier WebGL should set it to zero.
- Planar reflection camera component and water shader for explicitly authored planar puddle/water meshes. It is not attached to the route road because the route contains no verified water/puddle surfaces.
- Foliage transmission shader as a low-cost subsurface-scattering approximation, not physically based SSS.
- Light-shaft volume shader for authored canopy gaps; it is a transparent cone/volume approximation, not full volumetric fog.

## Scene integration boundary

The bootstrap attaches the camera effect and captures the environment cubemap after the runtime main camera is available. The reflection, foliage and light-shaft shaders are reusable building blocks; no unverified puddles, forest trees or shafts are spawned merely to claim visual completion.

## WebGL quality policy

- High: procedural reflection cubemap, color grade, motion blur at low strength, optional planar reflection on water, foliage transmission and authored shafts.
- Medium: color grade and foliage transmission; planar reflection update throttled; motion blur reduced.
- Low: color grade only; disable motion blur, planar reflections and light shafts; reduce particle counts and shadow distance.

## Validation status

Shader source and component wiring require import/compile, Play Mode visual inspection and a WebGL build in Unity 6000.6.12f1 before being marked validated. WebGL performance and support for image effects must be checked on the actual target browsers/devices. The current environment does not provide Unity Editor or its license, so these runtime gates remain open.
