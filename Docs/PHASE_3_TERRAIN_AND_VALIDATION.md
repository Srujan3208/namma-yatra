# Phase 2/3 — route, terrain, roadside reconstruction and WebGL validation

## Terrain data — generated and runtime-integrated

The geospatial workflow downloads Copernicus DEM GLO-30 for tile N13_00_E075_00.

- Source: Copernicus DEM GLO-30, nominal 30 m posting.
- Type: digital surface model (DSM), not a bare-earth DTM; vegetation canopy/buildings may affect elevations.
- Output: 1025×1025 uint16 heightmap covering a 24 km square in UTM zone 43N.
- Terrain is smoothed modestly and median-aligned against the route's interpolated SRTM90m elevations.
- A narrow terrain corridor is cut to 0.7 m below the route profile (12 m full-strength radius, blending back to the DSM by 45 m) so DSM canopy returns do not bury the playable road.
- Runtime builds Unity Terrain and applies slope-aware procedural grass/soil/rock layers.

The 1025 grid spacing is about 23.4 m, but the effective source detail remains nominally 30 m. The higher-resolution 10 m CartoDEM/Survey of India products require access/payment or permissions in some user categories; no unrestricted, route-covering 10 m DTM was available to this build. The current terrain is suitable for regional hills/valleys, not road-scale cut/fill, crossfall, drainage or retaining-wall survey.

Sources:
- https://registry.opendata.aws/copernicus-dem/
- https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM
- https://www.nrsc.gov.in/nrscnew/Dataproducts_Thematic_cartodem.php?lang_code=en
- https://onlinemaps.surveyofindia.gov.in/AboutPortal.aspx

## Road mesh and width profile

- Route centreline: two connected OSM/OSRM LineStrings; 935 source control points, 36.28 km OSRM-routed distance.
- Mesh is densified to a maximum 8 m spacing before ribbon construction.
- Road mesh includes a subtle 40 mm centre crown; edges drop 25 mm.
- Shoulder strips are generated separately where OSM marks shoulder presence/width; outer shoulder edges are lowered for runoff.
- Width profile uses numeric OSM width where available, otherwise an explicitly class-based estimate (lane count/highway class), with a 4.2 m fallback only where no carriageway class can be matched.

Static geospatial matching found 934/935 route source points within 8 m of an extracted OSM road way. The current extract has zero numeric width tags and zero numeric shoulder-width tags. Current width values are therefore estimates, not measured road widths: two-lane trunk/primary 5.5 m; secondary 5.0 m; tertiary 4.5 m; residential/unclassified 3.8 m; service 3.2 m; track 3.0 m. Five source points remain on the 4.2 m fallback. One shoulder=both tag supports a 0.45 m per-side shoulder estimate across the matched section. These values improve visual variation but are not survey measurements.

## Source-tagged roadside features

The current extract contains 117 features including one explicitly inferred drainage vignette:
- 86 mapped road ways.
- 2 OSM-tagged bridges.
- 3 mapped water polygons.
- 1 mapped woodland polygon, with 120 deterministic vegetation placements.
- 21 named OSM landmarks.
- 1 photo-evidenced Someshwara Wildlife Sanctuary welcome sign.
- 1 photo-evidenced Agumbe Ghat guardrail section.
- 1 photo-evidenced Agumbe Ghat concrete edge/retaining-wall section.\n- 1 DEM-inferred uphill U-channel drainage vignette beside the retaining-wall photo anchor.

The runtime creates bridge deck blockouts, water surfaces with planar reflections, woodland tree clusters with foliage transmission/light-shaft effects, landmark labels, the sanctuary sign and short barrier/wall vignettes. The photo-evidence anchors use geotagged camera viewpoints; their 8 m spans, side offsets and sign dimensions are visual approximations, not surveyed object footprints.

No dedicated OSM drainage ditch/channel was found in the route corridor. The runtime builds mapped waterway=ditch/drain/canal and man_made=drain features when present. To avoid leaving the roadside drainage system visually empty, one short U-channel is placed on the DEM-inferred uphill side beside the photo-evidenced wall; this is explicitly conceptual, not a verified real-world drain. No continuous drainage network is invented. Exact drain location/size needs road-edge survey.

## Rendering effects — all twelve source implementations

| # | Requested effect | Implementation |
|---:|---|---|
| 1 | Procedural noise | Multi-scale deterministic Perlin asphalt albedo. |
| 2 | Normal maps | Generated tangent-space asphalt normal texture. |
| 3 | Roughness map | Roughness-derived smoothness in metallic-map alpha. |
| 4 | Ambient occlusion | Asphalt material AO plus low-cost depth-tap screen-space AO. |
| 5 | HDRI sky | Poly Haven Rainforest Trail 1K CC0 panorama; procedural fallback. |
| 6 | Soft shadows | Soft directional shadows with hardware-aware distance/resolution tiers. |
| 7 | Planar reflection | Throttled reflection camera on mapped water polygons; water layer excluded from reflection pass. |
| 8 | Subsurface scattering | Foliage back-light transmission approximation, not physical SSS. |
| 9 | Particles | Low-count Western Ghats atmospheric mist particles. |
| 10 | Volumetric light | Transparent forest light-shaft volumes, not raymarched volumetric fog. |
| 11 | Motion blur | Five-tap directional blur driven by camera pose change, not temporal ghost-frame blending. |
| 12 | Color grade | Exposure, contrast, saturation, warm shift and highlight shoulder. |

The project stays on Unity Built-in Render Pipeline because no verified URP migration is available. The Editor build processor configures WebGL IL2CPP, .NET Standard API compatibility, Linear color, Brotli compression with decompression fallback, data caching, hashed filenames, threads disabled, explicit-exception-only handling and a 1 GB maximum heap. It applies before WebGL builds and from the preflight menu. WebGL uses skybox-based environment reflections and avoids runtime cubemap capture; planar water reflections remain low-resolution and throttled. Desktop may capture a compact environment cubemap. Low/Medium/High quality tiers control shadows, AO, blur, antialiasing, reflections and light shafts.

## Automated validation

- Tools/validate_phase2_assets.py validates route/OSM data, Copernicus heightmap dimensions, HDRI/shader assets, source integration markers and C# syntax.
- .github/workflows/phase2-static-validation.yml runs those checks on branch pushes and pull requests.
- Assets/Tests/PlayMode/RouteRuntimePlayModeTests.cs checks route/terrain bootstrap, the three-wheel vehicle, grounded wheel contacts, photo-evidence roadside models, reflections, mist, shafts and camera effects.
- .github/workflows/unity-playmode-validation.yml runs Unity 6000.6.12f1 Play Mode tests through GameCI.\n- .github/workflows/webgl-build-validation.yml builds the WebGL player.\n- GameCI requires UNITY_LICENSE (.ulf), or UNITY_EMAIL + UNITY_PASSWORD for Personal, or UNITY_EMAIL + UNITY_PASSWORD + UNITY_SERIAL for Pro.

## Verification boundary

The geospatial asset-generation workflow and static asset/C# syntax validation have passed on the current branch. GameCI Play Mode and WebGL build workflows were attempted but cannot activate Unity because the repository has no UNITY_LICENSE or UNITY_EMAIL/UNITY_PASSWORD secrets configured. See Docs/UNITY_CI_SETUP.md. After secrets are added, rerun both workflows. A successful Play Mode smoke test still does not replace full 36.28 km manual driving or browser/device profiling.
