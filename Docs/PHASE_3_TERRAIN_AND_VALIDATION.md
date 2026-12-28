# Phase 3 — terrain, roadside reconstruction and WebGL validation

## Terrain data

The acquisition workflow uses the public Copernicus DEM GLO-30 Cloud Optimized GeoTIFF for the route's 1-degree cell. The dataset is a **digital surface model (DSM)**, not a bare-earth DTM: vegetation canopy and buildings can affect elevations. It is appropriate for broad landscape relief, not road crown, shoulder, ditch or retaining-wall dimensions.

Sources:
- https://copernicus-dem-30m.s3.amazonaws.com/readme.html
- https://registry.opendata.aws/copernicus-dem/
- https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM

The workflow crops/reprojects the COG to a 24 km square in UTM zone 43N and emits a 513×513 uint16 Unity heightmap plus metadata. A median correction is estimated against the route's interpolated SRTM90m heights. This is visual alignment only, not a geodetic datum conversion or survey adjustment.

Run GitHub Actions → Build Namma Yatra route terrain and roadside data → Run workflow. The workflow commits generated Resources assets to this feature branch. If data retrieval or processing fails, it must fail rather than invent terrain.

## OSM roadside data extraction

The same workflow queries Overpass for road, bridge, barrier, waterway/drainage, traffic-sign and named-landmark features. It projects candidates to UTM zone 43N and retains road/roadside features within 65 m of the routed centreline, with named landmarks within 250 m. Every retained feature carries its OSM element ID, raw tags and source geometry. The Unity runtime uses only these tagged features to construct section-specific guardrail, retaining-wall, drainage and bridge blockout geometry, sign markers and named landmark labels.

This is a source-derived blockout, not a final survey-grade asset pass. Default guardrail/wall/drain dimensions remain visual approximations when OSM does not publish dimensions. A bridge is only generated from a mapped OSM bridge tag. Sign markers use the mapped traffic-sign tag, not an assumed sign inventory. Named landmark labels are georeferenced, not photogrammetric models.

## Road width and shoulders

The current 4.2 m gameplay ribbon remains provisional. The OSM extract stores numeric width and shoulder-width tags where present. It does not infer widths from lanes=2. Missing width tags remain unknown; the current road mesh still needs a variable-width profile implementation and a road-edge survey/imagery pass. A shoulder=both tag confirms an attribute on the tagged way only; it does not give the shoulder width or prove continuity.

Geotagged ghat photographs show a steel guardrail in one section and a low concrete edge/retaining wall in another. They do not establish continuous extents. Do not place blanket barriers, walls, drains or bridges from those photographs alone.

## Rendering pipeline

The project declares no URP package or pipeline asset. Keep the existing Built-in Render Pipeline as the stable baseline until Unity 6000.6.12f1 can import, compile and produce a WebGL build. A pipeline migration without Editor verification risks breaking materials, runtime shaders and lighting.

Source components now include a procedural sky cubemap capture, camera color grading and subtle history blur, a planar reflection camera/water shader, a foliage transmission shader and a light-shaft volume shader. Planar reflection, foliage transmission and shafts are reusable source assets; they are not enabled on invented puddles/trees/canopy. The generated cubemap is procedural, not a photographic HDRI. These effects remain unverified in WebGL.

## Required verification

Unity Editor compilation, terrain/road contact inspection, complete Play Mode drive and WebGL build have not been run in this environment. Before release:
1. Open with Unity 6000.6.12f1 and resolve all import/compile errors.
2. Run the geospatial workflow and confirm the terrain asset is generated.
3. Confirm terrain vertical alignment and ensure the road mesh remains visible and collidable.
4. Drive the entire 36.28 km route in Play Mode; test hairpins, route joins, spawn, reset and vehicle stability.
5. Inspect every OSM-derived roadside object against its source geometry; replace approximate dimensions with survey/imagery measurements where available.
6. Implement the variable-width profile in the road ribbon from numeric OSM width samples; do not treat lane count as width.
7. Build WebGL for low/medium/high tiers; test keyboard/touch, pause, focus loss, ad pause/resume, memory and frame time.
8. Mark effects complete only after Play Mode inspection and a successful WebGL build.
