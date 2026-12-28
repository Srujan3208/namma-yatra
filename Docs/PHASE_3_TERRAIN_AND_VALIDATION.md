# Phase 3 — terrain, roadside reconstruction and WebGL validation

## Terrain data — generated

The workflow downloads the public Copernicus DEM GLO-30 Cloud Optimized GeoTIFF for tile N13_00_E075_00. The dataset is a **digital surface model (DSM)**, not a bare-earth DTM: vegetation canopy and buildings can affect elevations.

- Output: 1025×1025 uint16 heightmap over a 24 km square.
- CRS: UTM zone 43N, matching the route mesh and OSM roadside geometry.
- Output grid spacing: approximately 23.4 m; source is nominally 30 m.
- The DEM is smoothed modestly and median-aligned against the route's interpolated SRTM90m heights. A narrow terrain corridor is then cut to 0.7 m below the same route elevation profile (12 m full-strength radius, blending back to the DSM by 45 m) so canopy/building returns do not bury the playable road. This is a gameplay road cut, not a surveyed cross-section or geodetic adjustment.
- Processed terrain range in the successful build: approximately 80–1,153 m.

Sources:
- https://copernicus-dem-30m.s3.amazonaws.com/readme.html
- https://registry.opendata.aws/copernicus-dem/
- https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM

The generated heightmap and metadata are committed under Assets/Resources/RouteData. The runtime creates a Unity Terrain from these files and applies slope-aware procedural grass/soil/rock texture layers. Terrain/road contact still needs Editor inspection; the DSM cannot establish road-scale crown, crossfall, shoulders, drainage or retaining-wall dimensions.

## OSM roadside data — generated

The Overpass extract contains 113 source-tagged features in the selected route corridor:
- 86 mapped road ways.
- 2 OSM-tagged bridge ways (bridge=yes).
- 3 mapped water polygons.
- 1 mapped woodland polygon, with 120 deterministic vegetation placements clipped to the road corridor.
- 21 named landmarks.

The Unity runtime builds the two bridge deck blockouts, water surfaces with planar reflections, mapped woodland tree clusters with foliage transmission/light-shaft effects, and named landmark markers/labels. Bridge deck width is still provisional where OSM has no numeric width. Landmark labels/markers are not photogrammetric building models.

The current extract contains **no mapped guardrail, retaining-wall or traffic-sign features**, and no dedicated drainage feature after excluding a nearby stream from the drainage category. The two geotagged Agumbe Ghat photographs show a guardrail and a concrete edge/retaining wall in their respective frames, but do not establish feature extents. They are not extended into guessed continuous geometry.

## Road widths and shoulders

The road ribbon samples numeric OSM width tags against the route geometry in UTM zone 43N. Numeric shoulder-width tags generate separate shoulder strips. However, the current extract has **zero numeric road-width values and zero numeric shoulder-width values**. One road way has a shoulder presence tag but no width. Therefore, the entire current route still uses the provisional 4.2 m gameplay ribbon, and no numeric shoulder strips are generated.

The width-profile system is ready to consume tagged measurements when present; it does not infer carriageway width from lanes=2 or invent a shoulder width. Accurate variable widths and shoulders require road-edge imagery or survey measurements for the untagged sections.

## Rendering pipeline and effects

The project declares no URP package or pipeline asset. The Built-in Render Pipeline is retained as the stable baseline. The runtime loads a Poly Haven Rainforest Trail 1K CC0 HDRI, with procedural sky fallback; captures an environment cubemap; and applies camera color grade and subtle history blur. OSM water polygons receive planar reflections. OSM woodland polygons receive low-poly foliage with a transmission/SSS approximation and low-cost light shafts. Mist particles and soft shadows remain configured.

A hardware-aware runtime quality controller applies Low/Medium/High shadow, reflection, antialiasing and blur settings. These are source implementations, not a verified WebGL pipeline. No Unity Editor import, shader compilation, Play Mode visual inspection or WebGL build has run in this environment.

## Required verification

1. Open with Unity 6000.6.12f1 and run **Namma Yatra → Run Project & WebGL Preflight**.
2. Resolve all import/compile errors and inspect the terrain/road contact, particularly elevation mismatch and terrain occlusion.
3. Inspect both mapped bridges, all three water polygons, woodland trees, landmark labels and OSM IDs against the source geometry.
4. Drive the complete 36.28 km route in Play Mode; test hairpins, joins, spawn, reset, braking and vehicle stability.
5. Add guardrails, retaining walls, drainage and traffic signs only after verified section-specific geometry is sourced.
6. Obtain actual road-edge widths and shoulder widths from imagery/survey; do not use lane count as a substitute.
7. Build WebGL for low/medium/high tiers; test touch/keyboard, pause, focus loss, ad pause/resume, reflections, memory and frame time.
8. Only then mark the route and rendering pipeline validated.
