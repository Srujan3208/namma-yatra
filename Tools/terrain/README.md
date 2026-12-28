# Geospatial asset generation

The route terrain and roadside source extract are built by the GitHub Actions workflow.

- build_route_terrain.py reads the public Copernicus GLO-30 COG for the route tile and emits a 1025x1025 Unity heightmap plus provenance metadata.
- build_osm_route_features.py queries Overpass for tagged roads, bridges, barriers, drainage, signs and nearby named landmarks; it retains source OSM IDs and geometry.
- Both generated assets are loaded from Unity Resources at runtime.

The GLO-30 input is a DSM, not a bare-earth DTM. Numeric road and shoulder widths are only used where OSM publishes those tags. No widths are inferred from lane count. Default barrier/wall/drain dimensions are blockout approximations when OSM has no dimensions.

Run the Build Namma Yatra route terrain and roadside data workflow on phase-3/terrain-roadside-webgl. The workflow validates and commits generated assets to that branch.
