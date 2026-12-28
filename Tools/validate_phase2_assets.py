#!/usr/bin/env python3
"""Static integrity checks for the Namma Yatra Phase 2/3 runtime asset slice."""
from __future__ import annotations
import json
import math
from pathlib import Path
import tree_sitter
import tree_sitter_c_sharp

ROOT = Path(__file__).resolve().parents[1]

def read_json(path: str):
    with (ROOT / path).open(encoding="utf-8") as f:
        return json.load(f)

def require(condition: bool, message: str):
    if not condition:
        raise SystemExit("FAIL: " + message)
    print("PASS: " + message)

route = read_json("Assets/Resources/RouteData/someshwara_agumbe_sringeri.json")
route_points = []
for feature in route.get("features", []):
    geometry = feature.get("geometry", {})
    if geometry.get("type") == "LineString":
        route_points.extend(geometry.get("coordinates", []))
require(len(route_points) >= 900, f"route geometry has {len(route_points)} points")
require(all(len(p) >= 3 and all(math.isfinite(float(v)) for v in p[:3]) for p in route_points),
        "route coordinates and elevations are finite")
require(route["features"][0]["geometry"]["coordinates"][-1][:2] ==
        route["features"][1]["geometry"]["coordinates"][0][:2],
        "Someshwara–Agumbe and Agumbe–Sringeri legs join exactly")

osm = read_json("Assets/Resources/RouteData/route_osm_features.json")
features = osm.get("features", [])
counts = {}
for feature in features:
    counts[feature.get("kind", "unknown")] = counts.get(feature.get("kind", "unknown"), 0) + 1
require(osm.get("featureCount") == len(features), "OSM feature count matches serialized feature array")
require(counts.get("road") == 86 and counts.get("bridge") == 2 and counts.get("water") == 3,
        "86 road ways, 2 bridges and 3 water polygons are present")
require(counts.get("forest") == 1 and counts.get("landmark") == 21,
        "mapped woodland polygon and 21 named landmarks are present")
for feature_id, kind in [
    ("photo/wikimedia-16043204810", "sign"),
    ("photo/wikimedia-57090-guardrail", "guardrail"),
    ("photo/wikimedia-49719-retaining-wall", "retaining_wall"),
    ("photo/terrain-inferred-agumbe-uphill-drain", "drainage"),
]:
    require(any(f.get("osmId") == feature_id and f.get("kind") == kind and f.get("reference")
                for f in features), f"photo-evidence {kind} has provenance metadata")

# Reproduce the route-to-OSM proximity pass and verify that the runtime has real section variation.
origin_lon, origin_lat = 75.067682, 13.490491
lat_scale = 110540.0
lon_scale = 111320.0 * math.cos(math.radians(origin_lat))
def local_xy(point):
    return ((float(point["lon"]) - origin_lon) * lon_scale,
            (float(point["lat"]) - origin_lat) * lat_scale)
def distance_to_segment(p, a, b):
    dx, dy = b[0]-a[0], b[1]-a[1]
    den = dx*dx + dy*dy
    t = 0.0 if den <= 1e-9 else max(0.0, min(1.0, ((p[0]-a[0])*dx + (p[1]-a[1])*dy)/den))
    return math.hypot(p[0]-(a[0]+dx*t), p[1]-(a[1]+dy*t))
def estimated_width(feature):
    width = float(feature.get("widthM") or 0)
    if 2 <= width <= 20:
        return round(max(2.5, min(12.0, width)), 2)
    lanes = str(feature.get("lanes") or "")
    if lanes.isdigit() and 1 <= int(lanes) <= 4:
        return {1: 3.25, 2: 5.5, 3: 9.0, 4: 12.0}[int(lanes)]
    return {"trunk":5.5,"primary":5.5,"secondary":5.0,"tertiary":4.5,
            "unclassified":3.8,"residential":3.8,"service":3.2,"track":3.0}.get(
                str(feature.get("highway") or "").lower(), 0.0)

road_segments = []
for feature in features:
    if feature.get("kind") != "road":
        continue
    geometry = feature.get("geometry") or []
    for a, b in zip(geometry, geometry[1:]):
        road_segments.append((local_xy(a), local_xy(b), estimated_width(feature),
                              feature.get("shoulderWidthM", 0) or (0.45 if feature.get("shoulder") == "both" else 0.0)))
matched_points = 0
shouldered_points = 0
estimated_width_values = set()
for coordinate in route_points:
    point = local_xy({"lon": coordinate[0], "lat": coordinate[1]})
    best_distance, selected = 8.0, None
    for a, b, width, shoulder in road_segments:
        distance = distance_to_segment(point, a, b)
        if distance < best_distance:
            best_distance, selected = distance, (width, shoulder)
    if selected:
        matched_points += 1
        if selected[0] > 0:
            estimated_width_values.add(selected[0])
        if selected[1] > 0:
            shouldered_points += 1
require(matched_points >= 900, f"{matched_points}/{len(route_points)} route points match OSM road ways within 8 m")
require(len(estimated_width_values) >= 3, "OSM class/lane tags produce a variable road-width profile")
require(shouldered_points > 0, f"{shouldered_points} route control points receive tagged shoulder estimates")

terrain = read_json("Assets/Resources/RouteData/copernicus_route_terrain.json")
heightmap = ROOT / "Assets/Resources/RouteData/copernicus_route_terrain_1025.bytes"
require(terrain.get("width") == 1025 and terrain.get("height") == 1025,
        "Copernicus terrain metadata is 1025x1025")
require(heightmap.exists() and heightmap.stat().st_size == 1025 * 1025 * 2,
        "Copernicus uint16 heightmap has exact byte length")
require(terrain.get("source_type", "").startswith("DSM"),
        "terrain source is explicitly documented as a surface model")

hdri = ROOT / "Assets/Resources/Rendering/rainforest_trail_1k.hdr"
require(hdri.exists() and hdri.stat().st_size > 500_000, "Poly Haven 1K HDRI asset exists")

shader_paths = [
    "Assets/Resources/Shaders/HDRIPanoramic.shader",
    "Assets/Resources/Shaders/WebGLGradeMotion.shader",
    "Assets/Resources/Shaders/PlanarWater.shader",
    "Assets/Resources/Shaders/FoliageTransmission.shader",
    "Assets/Resources/Shaders/LightShaftVolume.shader",
]
for path in shader_paths:
    require((ROOT / path).exists(), f"runtime shader exists: {Path(path).name}")

source_checks = {
    "Assets/Scripts/Rendering/ProceduralRoadMaterialFactory.cs": [
        "Mathf.PerlinNoise", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap"
    ],
    "Assets/Scripts/Rendering/WebGlCameraEffects.cs": [
        "DepthTextureMode.Depth", "_MotionVector", "SetAmbientOcclusion"
    ],
    "Assets/Scripts/Rendering/PlanarReflectionSurface.cs": [
        "CalculateReflectionMatrix", "GL.invertCulling", "reflectionCamera.transform.rotation"
    ],
    "Assets/Scripts/Environment/OsmRoadsideFeatureRuntime.cs": [
        "BuildForest", "BuildWater", "BuildPhotoEvidenceSegment", "PlanarReflectionSurface"
    ],
    "Assets/Scripts/Route/GeoJsonRoadBuilder.cs": [
        "EstimateRoadWidth", "DensifyProfile", "Vector3.up*.04f", "BuildShoulders"
    ],
    "Assets/Scripts/Rendering/WebGLQualityConfigurator.cs": [
        "Tier.Low", "Tier.Medium", "Tier.High", "ConfigureQuality"
    ],
    "Assets/Editor/NammaYatraWebGLBuildProcessor.cs": [
        "IPreprocessBuildWithReport", "WebGLCompressionFormat.Brotli",
        "PlayerSettings.WebGL.dataCaching", "PlayerSettings.WebGL.threadsSupport"
    ],
}
for path, needles in source_checks.items():
    text = (ROOT / path).read_text(encoding="utf-8")
    require(all(needle in text for needle in needles), f"runtime implementation markers present: {Path(path).name}")

manifest = read_json("Packages/manifest.json")
require("com.unity.test-framework" in manifest.get("dependencies", {}),
        "Unity Test Framework package is declared")
require((ROOT / "Assets/Tests/PlayMode/RouteRuntimePlayModeTests.cs").exists(),
        "Play Mode integration smoke test exists")

# Parse every C# source file with the C# grammar so syntax errors are caught before Unity CI.
language = tree_sitter.Language(tree_sitter_c_sharp.language())
parser = tree_sitter.Parser(language)
cs_files = list((ROOT / "Assets").rglob("*.cs"))
syntax_errors = []
for path in cs_files:
    tree = parser.parse(path.read_bytes())
    if tree.root_node.has_error:
        syntax_errors.append(str(path.relative_to(ROOT)))
require(not syntax_errors, "C# syntax parse passed for " + str(len(cs_files)) + " source files" +
        (": " + ", ".join(syntax_errors) if syntax_errors else ""))

print("Namma Yatra Phase 2/3 static validation completed.")
