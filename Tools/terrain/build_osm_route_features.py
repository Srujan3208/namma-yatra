#!/usr/bin/env python3
"""Fetch OSM road/roadside feature geometry near the Namma Yatra route."""
import json, re, time, random
from pathlib import Path
import requests
from pyproj import Transformer
from shapely.geometry import LineString, Point, Polygon
from shapely.ops import transform as project_geometry, unary_union

ROOT=Path(__file__).resolve().parents[2]
ROUTE=ROOT/"Assets/Resources/RouteData/someshwara_agumbe_sringeri.json"
OUT=ROOT/"Assets/Resources/RouteData/route_osm_features.json"
TO_UTM=Transformer.from_crs("EPSG:4326","EPSG:32643",always_xy=True).transform
FROM_UTM=Transformer.from_crs("EPSG:32643","EPSG:4326",always_xy=True).transform

def parse_width(tags):
    for key in ("width","est_width"):
        raw=tags.get(key,"")
        match=re.search(r"([0-9]+(?:\.[0-9]+)?)\s*(m|metres?|ft|feet)?",raw)
        if match:
            value=float(match.group(1))
            if (match.group(2) or "m").lower().startswith(("ft","feet")): value*=0.3048
            if 0.1<=value<=30: return value
    return 0.0

def classify(tags,is_node=False):
    if tags.get("natural")=="water" or tags.get("waterway")=="riverbank": return "water"
    if tags.get("natural")=="wood" or tags.get("landuse")=="forest": return "forest"
    if tags.get("bridge") in ("yes","viaduct","movable"): return "bridge"
    if tags.get("barrier") in ("guard_rail","cable_barrier"): return "guardrail"
    if tags.get("barrier")=="retaining_wall" or tags.get("man_made")=="retaining_wall": return "retaining_wall"
    if tags.get("waterway") in ("ditch","drain","canal") or tags.get("man_made")=="drain": return "drainage"
    if is_node and ("traffic_sign" in tags or "traffic_sign:forward" in tags or tags.get("highway") in ("stop","give_way","traffic_signals","crossing")): return "sign"
    if any(k in tags for k in ("tourism","historic")) or tags.get("amenity") in ("place_of_worship","school","hospital") or tags.get("building") in ("temple","church","mosque"): return "landmark"
    if "highway" in tags: return "road"
    return ""

def main():
    route=json.loads(ROUTE.read_text(encoding="utf-8"))
    route_lines=[]; all_coords=[]
    for feature in route["features"]:
        coords=feature["geometry"]["coordinates"]; all_coords.extend(coords)
        route_lines.append(project_geometry(TO_UTM,LineString([(p[0],p[1]) for p in coords])))
    route_union=unary_union(route_lines)
    lons=[p[0] for p in all_coords]; lats=[p[1] for p in all_coords]
    pad=.004; south,west,north,east=min(lats)-pad,min(lons)-pad,max(lats)+pad,max(lons)+pad
    bbox=f"({south},{west},{north},{east})"
    query=f"""[out:json][timeout:180];(
      way["highway"]{bbox}; way["barrier"]{bbox}; way["waterway"]{bbox};
      way["man_made"="embankment"]{bbox}; way["man_made"="retaining_wall"]{bbox};
      way["natural"~"^(wood|water)$"]{bbox}; way["landuse"="forest"]{bbox};
      way["waterway"="riverbank"]{bbox};
      node["traffic_sign"]{bbox};
      node["highway"~"^(stop|give_way|traffic_signals|crossing)$"]{bbox}; node["traffic_sign"]{bbox}; node["traffic_sign:forward"]{bbox};
      node["tourism"]{bbox}; node["historic"]{bbox};
      node["amenity"="place_of_worship"]{bbox};
    );out body geom;"""
    endpoints=("https://overpass-api.de/api/interpreter",
      "https://overpass.private.coffee/api/interpreter",
      "https://overpass.kumi.systems/api/interpreter")
    headers={"User-Agent":"NammaYatra-RouteAssetBuilder/1.0 (https://github.com/Srujan3208/namma-yatra)",
      "Accept":"application/json"}
    payload=None
    for endpoint in endpoints:
        for attempt in range(3):
            try:
                response=requests.post(endpoint,data={"data":query},headers=headers,timeout=210)
                if response.status_code in (429,502,503,504):
                    delay=min(30,8*(attempt+1))
                    print(f"Overpass busy at {endpoint} ({response.status_code}); retrying in {delay}s.")
                    time.sleep(delay)
                    continue
                response.raise_for_status()
                payload=response.json()
                break
            except Exception as exc:
                print(f"Overpass endpoint failed: {endpoint}: {exc}")
                time.sleep(3)
        if payload is not None: break
    if payload is None:
        print("WARNING: OSM extract unavailable after retries. Terrain generation can still be committed; rerun this workflow later for roadside features.")
        return
    output=[]
    for element in payload.get("elements",[]):
        tags=element.get("tags",{}); is_node=element.get("type")=="node"
        kind=classify(tags,is_node)
        if not kind: continue
        if is_node:
            coords=[{"lon":element["lon"],"lat":element["lat"]}]
            geom=Point(element["lon"],element["lat"])
        else:
            geometry=element.get("geometry",[])
            if len(geometry)<2: continue
            coords=[{"lon":p["lon"],"lat":p["lat"]} for p in geometry]
            pairs=[(p["lon"],p["lat"]) for p in geometry]
            if kind in ("forest","water") and pairs[0]==pairs[-1]:
                geom=Polygon(pairs)
            else:
                geom=LineString(pairs)
        projected=project_geometry(TO_UTM,geom)
        limit=250 if kind=="landmark" else 180 if kind=="forest" else 150 if kind=="water" else 65
        if projected.distance(route_union)>limit: continue
        vegetation=[]
        if kind=="forest" and projected.geom_type in ("Polygon","MultiPolygon"):
            clipped=projected.intersection(route_union.buffer(140)).difference(route_union.buffer(8))
            if not clipped.is_empty:
                minx,miny,maxx,maxy=clipped.bounds
                rng=random.Random(int(element["id"]))
                for _ in range(4000):
                    if len(vegetation)>=120: break
                    x=rng.uniform(minx,maxx);y=rng.uniform(miny,maxy)
                    if clipped.contains(Point(x,y)):
                        lon,lat=FROM_UTM(x,y)
                        vegetation.append({"lon":lon,"lat":lat})
        output.append({
            "osmId":f'{element["type"]}/{element["id"]}',"kind":kind,"geometry":coords,
            "vegetationPoints":vegetation,
            "natural":tags.get("natural",""),"landuse":tags.get("landuse",""),
            "name":tags.get("name",""),"ref":tags.get("ref",""),"highway":tags.get("highway",""),
            "surface":tags.get("surface",""),"lanes":tags.get("lanes",""),
            "widthM":parse_width(tags),
            "shoulder":tags.get("shoulder",""),
            "shoulderWidthM":parse_width({"width":tags.get("shoulder:width:both",tags.get("shoulder:width",""))}),
            "bridge":tags.get("bridge",""),"barrier":tags.get("barrier",""),
            "waterway":tags.get("waterway",""),"manMade":tags.get("man_made",""),
            "trafficSign":tags.get("traffic_sign") or tags.get("traffic_sign:forward",""),"height":tags.get("height",""),"tags":tags
        })
    # Geotagged field-photo evidence is kept as an explicit, provenance-labelled visual feature.
    # The coordinates are camera viewpoints, not surveyed object footprints; runtime extents/offsets are approximate.
    photo_features=[
      {"osmId":"photo/wikimedia-16043204810","kind":"sign",
       "name":"Someshwara Wildlife Sanctuary welcome sign",
       "reference":"Wikimedia Commons: Someshwara WLS welcome sign, Agumbe Ghat top end; Dinesh Valke; 2014-12-28; CC BY-SA 2.0. GPS is camera viewpoint; object offset/heading not surveyed.",
       "trafficSign":"WELCOME TO\\nSOMESHWARA WILDLIFE\\nSANCTUARY","geometry":[{"lon":75.080824,"lat":13.495627}]},
      {"osmId":"photo/wikimedia-57090-guardrail","kind":"guardrail",
       "name":"Agumbe Ghat steel guardrail — photo evidence",
       "reference":"Wikimedia Commons: Agumbe ghat (57090).jpg; Nativeplants garden; 2026-05-21; CC BY-SA 4.0. GPS is camera viewpoint; 8 m span/offset are visual approximations.",
       "barrier":"guard_rail","geometry":[{"lon":75.076753,"lat":13.491588}]},
      {"osmId":"photo/wikimedia-49719-retaining-wall","kind":"retaining_wall",
       "name":"Agumbe Ghat concrete edge wall — photo evidence",
       "reference":"Wikimedia Commons: Agumbe ghat (49719).jpg; Nativeplants garden; 2026-05-21; CC BY-SA 4.0. GPS is camera viewpoint; 8 m span/offset are visual approximations.",
       "manMade":"retaining_wall","geometry":[{"lon":75.078445,"lat":13.494478}]},
      {"osmId":"photo/terrain-inferred-agumbe-uphill-drain","kind":"drainage",
       "name":"Agumbe Ghat uphill runoff channel — terrain-inferred",
       "reference":"Not OSM-mapped or visible in the cited photograph. Short 8 m conceptual channel on the DEM-inferred uphill side beside the retaining-wall photo anchor; not a verified drain location or dimension.",
       "manMade":"drain","widthM":0.45,"geometry":[{"lon":75.078445,"lat":13.494478}]}
    ]
    known={feature["osmId"] for feature in output}
    for feature in photo_features:
      if feature["osmId"] in known: continue
      feature.setdefault("vegetationPoints",[])
      feature.setdefault("natural","");feature.setdefault("landuse","")
      feature.setdefault("ref","");feature.setdefault("highway","")
      feature.setdefault("surface","");feature.setdefault("lanes","")
      feature.setdefault("widthM",0);feature.setdefault("shoulder","")
      feature.setdefault("shoulderWidthM",0);feature.setdefault("bridge","")
      feature.setdefault("waterway","");feature.setdefault("height","")
      feature.setdefault("tags",{})
      output.append(feature)

    result={"source":"OpenStreetMap via Overpass API","retrievedUtc":time.strftime("%Y-%m-%dT%H:%M:%SZ",time.gmtime()),
      "license":"OpenStreetMap contributors, ODbL 1.0","bbox":[west,south,east,north],
      "routeCorridorFilterMeters":65,"landmarkFilterMeters":250,"featureCount":len(output),"features":output}
    OUT.write_text(json.dumps(result,separators=(",",":"),ensure_ascii=False)+"\n",encoding="utf-8")
    print(f"Saved {len(output)} OSM roadside features.")

if __name__=="__main__": main()
