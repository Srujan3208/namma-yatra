# Phase 3 — terrain, roadside reconstruction and WebGL validation

## Terrain data

The acquisition workflow uses the public Copernicus DEM GLO-30 Cloud Optimized GeoTIFF for the route's 1-degree cell. The dataset is a **digital surface model (DSM)**, not a bare-earth DTM: vegetation canopy and buildings can affect elevations. It is appropriate for broad landscape relief, not road crown, shoulder, ditch or retaining-wall dimensions.

Sources:
- https://copernicus-dem-30m.s3.amazonaws.com/readme.html
- https://registry.opendata.aws/copernicus-dem/
- https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM

The workflow crops/reprojects the COG to a 24 km square in UTM zone 43N and emits a 1025×1025 uint16 Unity heightmap plus metadata. At this extent, the heightmap grid spacing is approximately 23.4 m, with the source dataset nominally 30 m. A median correction is estimated against the route's interpolated SRTM90m heights. This is visual alignment only, not a geodetic datum conversion or survey adjustment.

Run GitHub Actions → Build Namma Yatra route terrain and roadside data → Run workflow on branch phase-3/terrain-roadside-webgl. The workflow commits generated Resources assets to this feature branch. If data retrieval or processing fails, it must fail rather than invent terrain.

## OSM roadside data extraction

The same workflow queries Overpass for road, bridge, barrier, waterway/drainage, traffic-sign and named-landmark features. It projects candidates to UTM zone 43N and retains road/roadside features within 65 m of the routed centreline, with named landmarks within 250 m. Every retained feature carries its OSM element ID, raw tags and source geometry.

The Unity runtime uses tagged OSM geometry to construct section-specific guardrail, retaining-wall, drainage and bridge blockout geometry, sign markers and named landmark labels. This is a source-derived blockout, not a final survey-grade asset pass. Default guardrail/wall/drain dimensions remain visual approximations when OSM does not publish dimensions. A bridge is only generated from a mapped OSM bridge tag. Sign markers use the mapped traffic-sign tag, not an assumed sign inventory. Named landmark labels are georeferenced, not photogrammetric models.

## Road widths and shoulders

The road ribbon now samples numeric OSM width tags against the route geometry in UTM zone 43N. Numeric shoulder-width tags generate separate shoulder strips. Where the OSM extract has no numeric width, the mesh keeps the 4.2 m provisional gameplay width. Where a shoulder is tagged but its width is not, no numeric shoulder width is invented. The system does not infer carriageway width from lanes=2.

This improves only the ways with numeric tags; it does not establish complete coverage. The remaining route still needs road-edge imagery/survey measurements for untagged sections. The current mesh uses a map centreline and should not be described as a verified road-edge reconstruction.

Geotagged ghat photographs show a steel guardrail in one section and a low concrete edge/retaining wall in another. They do not establish continuous extents. Do not place blanket barriers, walls, drains or bridges from those photographs alone.

## Rendering pipeline

The project declares no URP package or pipeline asset. Keep the existing Built-in Render Pipeline as the stable baseline until Unity 6000.6.12f1 can import, compile and produce a WebGL build. A pipeline migration without Editor verification risks breaking materials, runtime shaders and lighting.

Source components now include a procedural sky cubemap capture, camera color grading and subtle history blur, a planar reflection camera/water shader, a foliage transmission shader and a light-shaft volume shader. Planar reflection, foliage transmission and shafts are reusable source assets; they are not enabled on invented puddles/trees/canopy. The generated cubemap is procedural, not a photographic HDRI. These effects remain unverified in WebGL.

## Required verification

Unity Editor compilation, terrain/road contact inspection, complete Play Mode drive and WebGL build have not been run in this environment. Before release:
1. Run the geospatial workflow and confirm the terrain and OSM files are generated.
2. Open with Unity 6000.6.12f1 and resolve all import/compile errors.
3. Confirm terrain vertical alignment and ensure the road mesh remains visible and collidable.
4. Drive the entire 36.28 km route in Play Mode; test hairpins, route joins, spawn, reset and vehicle stability.
5. Inspect every OSM-derived roadside object against its source geometry; replace approximate dimensions with survey/imagery measurements where available.
6. Check all numeric road-width and shoulder-width sections against source OSM IDs and independent road imagery.
7. Build WebGL for low/medium/high tiers; test keyboard/touch, pause, focus loss, ad pause/resume, memory and frame time.
8. Mark effects complete only after Play Mode inspection and a successful WebGL build.
