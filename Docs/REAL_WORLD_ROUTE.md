# Real-world route research: Someshwara → Agumbe → Sringeri

## Route identity

**Start:** Someshwara village at the western foothills of Agumbe Ghat, Hebri taluk, Udupi district, Karnataka. This is the Someshwara associated with the Agumbe Ghat approach, not another place with the same name.

**Intermediate point:** Agumbe, Thirthahalli taluk, Shivamogga district.

**Destination:** Sri Sharadamba Temple, Sringeri, Chikkamagaluru district, Karnataka.

## Verified corridor

The route to reconstruct is:

1. Someshwara settlement / western foot of Agumbe Ghat
2. Agumbe Ghat ascent — the real winding hill road and its sequence of hairpin bends
3. Agumbe village / ghat summit
4. Direct Agumbe–Sringeri rural road corridor
5. Sringeri town and the approach to Sri Sharadamba Temple

A Government of India Lok Sabha answer dated 12 February 2026 identifies the connected state-road corridor as **Kundapura–Koteshwara–Halady–Someshwara–Agumbe–Sringeri**. It also references the Agumbe–Sringeri section and its junctions. This is strong confirmation of the intended corridor:
- https://sansad.in/getFile/lsapps/loksabhaquestions/annex/187/AU2126_0H3KCV.pdf

A full-route Agumbe Ghat driving video documents the Someshwara-to-Agumbe ascent/descent and describes approximately 14 sharp hairpin bends:
- https://www.youtube.com/watch?v=0I2dPyd2n_g

A further road-trip account describes a direct, narrow, winding Agumbe–Sringeri connection (rather than forcing the route through Koppa):
- https://www.team-bhp.com/forum/route-travel-queries/29949-bangalore-goa-route-queries-36.html
- https://www.team-bhp.com/forum/route-travel-queries/91125-art-travelling-between-bangalore-mangalore-udupi-156.html

The temple's mapped location is approximately 13.41614, 75.25138 (WGS84). The imported route endpoint is snapped to the nearby road on Bharati Street, not the temple building centre:
- https://www.openstreetmap.org/way/148050009

## Reconstruction rules — non-negotiable

- Do not draw a generic spline and claim it is the real route.
- The initial OSM-derived routed centreline is imported at `Assets/Resources/RouteData/someshwara_agumbe_sringeri.json` and loaded by the runtime road builder. Preserve its curvature and junction order; validate it against independent road-level references before calling it final.
- Verify the Someshwara–Agumbe Ghat section against the full-drive video; do not simplify the hairpins into a few broad curves.
- Verify the Agumbe–Sringeri connection against current OSM geometry and additional road-level references. Some consumer maps may omit or misroute this narrow direct road.
- An initial SRTM90m elevation profile is imported and interpolated along the road. Replace or refine it with a higher-resolution DEM for terrain mesh, longitudinal grade, road crossfall and cut/fill reconstruction. Road centreline alone does not provide accurate terrain.
- Use orthophotos/satellite imagery and ground-level references to place streams, bridges, forest edges, buildings, fields and roadside landmarks.
- The temple complex, town approach and Tunga river setting should be placed from georeferenced source data, not guessed.
- Keep an explicit provenance field for every imported dataset: source, retrieval date, licence, coordinate reference system and processing steps.
- Preserve the OSM attribution and ODbL obligations if OSM-derived data is distributed.

## Current confidence and remaining GIS work

**Imported and generated:** connected OSM/OSRM route centreline; Copernicus GLO-30 DSM terrain; densified 8 m road mesh with crown and class-estimated variable widths; OSM bridge/water/woodland/landmark features; geotagged-photo sign, guardrail and retaining-wall visual vignettes; twelve rendering-effect source implementations.

**Measured limitations:** OSM has no numeric road-width or shoulder-width tags in this corridor. Highway-class/lane-based width estimates are visual estimates, not survey measurements. A single shoulder=both tag supports an estimated 0.45 m shoulder on the matched section. The current DEM is a 30 m DSM, not a bare-earth DTM. The two road photos provide presence evidence for a guardrail and a concrete edge wall, but their GPS is the camera viewpoint, not the barrier footprint; the 8 m visual segments are approximations.

**Not present in the available extract:** dedicated roadside drainage ditches/channels and OSM traffic-sign nodes. One historical photo documents a Someshwara Wildlife Sanctuary welcome sign; its game placement is approximate. No continuous guardrail or drainage network is fabricated.

## Coordinate and licence notes

The temple coordinate above is a mapped feature point, not a surveyed vehicle entrance. The exact Someshwara start point must be selected from the OSM feature matching the Agumbe Ghat foothill settlement and checked against the approach road. Do not use coordinates for the Someshwara Wildlife Sanctuary or another Someshwara village by mistake.

OpenStreetMap data is © OpenStreetMap contributors, licensed under ODbL: https://www.openstreetmap.org/copyright

## Phase 2 route data imported — 28 December 2026

The first playable geographic centreline has now been imported into the Unity project:

- Asset: `Assets/Resources/RouteData/someshwara_agumbe_sringeri.json`
- Geometry: two connected LineString features, Someshwara–Agumbe and Agumbe–Sringeri.
- Total OSRM-routed distance: **36.276 km** (not a surveyed road-distance measurement).
- Coordinates: 935 WGS84 route vertices, [longitude, latitude, elevation metres].
- Start snapped to the mapped Thirthahalli–Udupi Highway near Someshwara: 75.067682 E, 13.490491 N.
- Agumbe waypoint snapped to the mapped road near the Agumbe village centre: 75.096115 E, 13.508946 N.
- Destination route snap: Bharati Street near Sri Sharadamba Temple: 75.251676 E, 13.416955 N.
- Elevation: OpenTopoData SRTM90m samples at approximately 500m intervals, interpolated along the route. Imported profile range is approximately 136–699m. This is coarse terrain elevation, not surveyed road elevation.
- Source/provenance and licence details are stored in the GeoJSON metadata. OSM attribution and ODbL obligations must be preserved.

The runtime bootstrap now loads this TextAsset from Resources and generates the road ribbon and MeshCollider from its geographic coordinates. The rickshaw spawn is aligned to the start of the imported route. If the route asset is unavailable or parsing fails, the old temporary test track remains as a fallback.

### Accuracy limitations still open

1. The 4.2m Unity road width is a provisional gameplay width, not a measured width. It must be checked against Street View/ground imagery and should eventually vary by segment.
2. The OSRM route is calculated on the current OSM road graph; it is not a direct survey trace. Inspect the ghat hairpins and Agumbe–Sringeri leg against Street View/video before calling it final.
3. SRTM90m is too coarse to reproduce sharp road crossfall, retaining walls, cut slopes or individual embankments. A higher-quality DEM and terrain tiles are still required.
4. Guardrails, crash barriers, culverts, bridges, road signs, buildings, forest edge and the temple approach are not yet modeled from measured references.
5. The current route ribbon has a single provisional width and does not yet include a complete terrain mesh, road shoulders or drainage geometry.

### OpenStreetMap road attributes and Street View coverage check

A corridor tag check on 28 December 2026 found:

- The Someshwara–Agumbe road is mapped as NH169A / Thirthahalli–Udupi Highway. Sampled OSM ways include `highway=trunk`, `lanes=2`, `surface=asphalt` and, on a mapped segment, `shoulder=both`. These tags vary between individual ways and must not be assumed continuous.
- The Agumbe–Sringeri road is mapped as SH27, with a sampled way named `Agumbe - Sringeri Rd.` and `highway=primary`. Lane count, width and surface tags were not consistently available.
- A bridge is mapped close to the Agumbe waypoint. It should be checked against imagery before detailed modeling.

Google Maps Street View was queried at multiple coordinates along the route, including the ghat, the Agumbe area, the SH27 leg and the Sringeri approach. The public Maps pages returned **“No Street View imagery available here”** at the sampled points, so continuous Street View inspection could not be completed in this session. This does not prove that every point along the route lacks coverage.

For visual reference, use the available full-drive footage and ground photographs while keeping uncertain roadside objects unmodeled:
- Someshwara–Agumbe full drive: https://www.youtube.com/watch?v=0I2dPyd2n_g
- Agumbe Ghat driver-view footage: https://www.youtube.com/watch?v=OMtvpg7qkIU

A 2026 report describes narrow stretches, dense fog, faded road markings and missing safety barriers on parts of Agumbe Ghat. Therefore, do not place continuous guardrails or fresh road markings along the whole route without section-specific evidence.
### Geotagged road-level photo references

Google Maps Street View did not return usable imagery at the sampled points, so geotagged ground-level photographs near the imported route were inspected as an alternative:

- **13.491588 N, 75.076753 E** — 21 May 2026 photo: narrow asphalt carriageway, white edge line visible on the left, a steel guardrail on the right, dense tropical canopy and a steep vegetated cut slope. No centreline marking is visible in this frame.
  - https://commons.wikimedia.org/wiki/File:Agumbe_ghat_(57090).jpg
- **13.494478 N, 75.078445 E** — 21 May 2026 photo: tight asphalt bend, low concrete retaining/edge wall on the inside, dense broadleaf vegetation close to the road and no guardrail visible in the photographed frame.
  - https://commons.wikimedia.org/wiki/File:Agumbe_ghat_(49719).jpg

These two nearby references demonstrate that roadside protection varies by section: steel guardrail in one view, a low concrete wall in another. Do not model a continuous identical guardrail. Use the images to guide material/shape studies only; do not bundle or trace the photographs as game textures without complying with their CC BY-SA 4.0 licence and attribution requirements. The images are dated 2026-05-21 and are useful references, not a substitute for a full current road survey.


## Phase 3 geospatial extraction — 28 December 2026

The first Copernicus/OSM roadside asset pass is generated and committed on branch phase-3/terrain-roadside-webgl.

- Copernicus DEM GLO-30 tile N13_00_E075_00 produced a 1025×1025 heightmap over a 24 km square in UTM zone 43N. It is a DSM, not a bare-earth DTM; 30 m source data cannot provide road-scale shoulder/ditch/wall geometry.
- Overpass extract contains 86 road ways, 2 OSM-tagged bridge ways, 3 water polygons, 1 mapped woodland polygon and 21 named landmarks.
- Two bridge ways are tagged bridge=yes and reference SH27 / SH65. Their widths are not tagged, so the visual deck width remains provisional.
- Current extract has no guardrail, retaining-wall or traffic-sign feature tags; no dedicated drainage feature is modeled.
- No road way has a numeric width tag; one road way has shoulder=both but no numeric shoulder width. Thus the 4.2 m road mesh width remains provisional and no shoulder strips are generated from measurements.
- Three OSM water polygons are used for planar reflection surfaces. One mapped woodland polygon provides a constrained procedural tree cluster and low-cost foliage/shaft effects.
- Twenty-one OSM-named landmarks are represented by georeferenced labels/markers, not detailed photogrammetric models.

These counts describe the current OSM extract, not the real-world absence of untagged features. Missing widths, guardrails, walls, drains and signs require independent road-edge imagery, official asset data or field survey before precise reconstruction.
\n## Current runtime status — 28 December 2026\n\n- OSM extract: 117 features (86 roads, 2 bridges, 3 water polygons, 1 woodland polygon, 21 named landmarks, 3 photo-evidence objects and 1 DEM-inferred drainage vignette).\n- 934 of 935 route source points match an OSM road way within 8 m. Class-estimated widths are used where OSM has no numeric widths.\n- Three water polygons have planar reflections; the woodland polygon has 120 deterministic tree placements, foliage transmission and light shafts.\n- The welcome sign, one guardrail vignette and one retaining-wall vignette are generated from geotagged photo evidence with explicitly approximate object offsets/extents.\n- No dedicated drainage channel was found in OSM. The runtime supports mapped drain/ditch tags and adds one explicitly conceptual uphill U-channel beside the retaining-wall photo anchor; it is not a verified drain.\n- Twelve rendering effects have source implementations; static and Play Mode CI workflows are added.\n