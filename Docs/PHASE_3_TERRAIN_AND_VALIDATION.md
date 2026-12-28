# Phase 3 — terrain, roadside reconstruction and WebGL validation

## Terrain data

The acquisition workflow uses the public Copernicus DEM GLO-30 Cloud Optimized GeoTIFF for the route's 1-degree cell. The dataset is a **digital surface model (DSM)**, not a bare-earth DTM: vegetation canopy and buildings can affect elevations. It is appropriate for broad landscape relief, not road crown, shoulder, ditch or retaining-wall dimensions.

Sources:
- https://copernicus-dem-30m.s3.amazonaws.com/readme.html
- https://registry.opendata.aws/copernicus-dem/
- https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM

The workflow crops/reprojects the COG to a 24 km square in UTM zone 43N and emits a 513×513 uint16 Unity heightmap plus metadata. A median correction is estimated against the route's interpolated SRTM90m heights. This is visual alignment only, not a geodetic datum conversion or survey adjustment.

Run GitHub Actions → Build Namma Yatra route terrain → Run workflow. The workflow commits the generated Resources assets to this feature branch. If data retrieval or processing fails, it must fail rather than invent terrain.

## Road width and roadside assets

The current route GeoJSON has two route-leg geometries, not a surveyed road-edge dataset. The 4.2 m game road width remains provisional. OSM lanes=2 does not determine carriageway width. An OSM shoulder=both tag confirms a shoulder attribute only on the specific tagged way; it does not provide a shoulder width or prove continuity.

Geotagged ghat photographs show a steel guardrail in one section and a low concrete edge/retaining wall in another. They do not establish continuous extents. No blanket guardrail, wall, drain, bridge or sign mesh should be placed from those references alone.

Each future roadside feature must retain its OSM way/node ID or georeferenced image provenance, geometry, retrieval date and confidence. Unknown dimensions remain provisional. Do not infer widths from lane count or place signs from generic assumptions.

## Rendering pipeline

The project currently declares no URP package or pipeline asset. Keep the existing Built-in Render Pipeline as the stable baseline until Unity 6000.6.12f1 can import, compile and produce a WebGL build. A pipeline migration without Editor verification risks breaking materials, runtime shaders and lighting.

The remaining effects need WebGL-safe implementations and separate quality tiers: licensed HDRI/cubemap, planar reflections only on explicit water/puddle surfaces, foliage transmission approximation rather than physical SSS, low-cost light shafts rather than full-screen volumetrics, subtle optional camera-history motion blur, and restrained color grading that does not affect HUD readability.

## Required verification

Unity Editor compilation, terrain/road contact inspection, complete Play Mode drive and WebGL build have not been run in this environment. Before release:
1. Open with Unity 6000.6.12f1 and resolve all import/compile errors.
2. Confirm terrain vertical alignment and ensure the road mesh remains visible and collidable.
3. Drive the entire 36.28 km route in Play Mode; test hairpins, route joins, spawn, reset and vehicle stability.
4. Place roadside features only where source geometry supports them.
5. Build WebGL for low/medium/high tiers; test keyboard/touch, pause, focus loss, ad pause/resume, memory and frame time.
6. Mark effects complete only after Play Mode inspection and a successful WebGL build.
