# Namma Yatra — data and asset attribution

## OpenStreetMap road geometry
- Data: OpenStreetMap contributors.
- Routing: OSRM public routing service, using the driving profile and full GeoJSON geometry.
- Licence: Open Database Licence (ODbL) 1.0.
- In-game credit: “Map data © OpenStreetMap contributors (ODbL) · openstreetmap.org/copyright”.
- Source: https://www.openstreetmap.org/copyright
- Route asset: `Assets/Resources/RouteData/someshwara_agumbe_sringeri.json`

## Elevation
- Dataset: SRTM 90m (Version 3), sampled through OpenTopoData.
- Service: https://www.opentopodata.org/
- Dataset information: https://www.opentopodata.org/datasets/srtm/
- Values are sampled at approximately 500m intervals and interpolated along the route. They are not survey-grade.

## Procedural textures
- Asphalt albedo, normal, roughness-derived smoothness and material AO maps are generated procedurally by project code at runtime. They are not copied from third-party texture packs.

## Geotagged road-level visual references
- Agumbe Ghat photo, 13.491588 N, 75.076753 E, author Nativeplants garden, 21 May 2026: https://commons.wikimedia.org/wiki/File:Agumbe_ghat_(57090).jpg — CC BY-SA 4.0.
- Agumbe Ghat photo, 13.494478 N, 75.078445 E, author Nativeplants garden, 21 May 2026: https://commons.wikimedia.org/wiki/File:Agumbe_ghat_(49719).jpg — CC BY-SA 4.0.
- These are visual research references only and are not bundled in the game. If any image or derivative is included, preserve author attribution, link the CC BY-SA 4.0 licence and comply with share-alike requirements.

## Visual reference footage
- Public road videos are used only as visual research references. Do not redistribute video frames, audio or footage as game assets without separate permission.

## Copernicus terrain
- Dataset: Copernicus DEM GLO-30, public AWS Open Data Cloud Optimized GeoTIFF tile N13_00_E075_00.
- Source: https://registry.opendata.aws/copernicus-dem/
- Tile listing: https://copernicus-dem-30m.s3.amazonaws.com/tileList.txt
- Product documentation and licence: https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM
- The input is a digital surface model (DSM), not a bare-earth DTM. Vegetation/buildings may affect heights. The generated route tile is median-aligned to the route's SRTM90m elevations; this is not a survey adjustment.

## HDRI
- Asset: Rainforest Trail 1K HDRI, Poly Haven.
- Authors: Dimitrios SavvaPhotography and Jarod GuestProcessing.
- Source: https://polyhaven.com/a/rainforest_trail
- Download: https://dl.polyhaven.org/file/ph-assets/HDRIs/hdr/1k/rainforest_trail_1k.hdr
- Licence: CC0.
- The panorama supplies forest lighting/sky ambience only; it is not a photograph of the Someshwara–Agumbe–Sringeri route.

## Future third-party assets
- Before adding any external texture, model, sound or vegetation pack, record its creator, source URL, licence and any required attribution here.
