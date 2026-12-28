#!/usr/bin/env python3
"""Fetch OSM road/roadside feature geometry near the Namma Yatra route."""
import json, re, time
from pathlib import Path
import requests
from pyproj import Transformer
from shapely.geometry import LineString, Point
from shapely.ops import transform as project_geometry, unary_union

ROOT=Path(__file__).resolve().parents[2]
ROUTE=ROOT/"Assets/Resources/RouteData/someshwara_agumbe_sringeri.json"
OUT=ROOT/"Assets/Resources/RouteData/route_osm_features.json"
TO_UTM=Transformer.from_crs("EPSG:4326","EPSG:32643",always_xy=True).transform

def parse_width(tags):
    for key in ("width","est_width"):
        raw=tags.get(key,"")
        match=re.search(r"([0-9]+(?:\.[0-9]+)?)\s*(m|metres?|ft|feet)?",raw)
        if match:
            value=float(match.group(1))
            if (match.group(2) or "m").lower().startswith(("ft","feet")): value*=0.3048
            if 1.5<=value<=30: return value
    return 0.0

def classify(tags,is_node=False):
    if tags.get("bridge") in ("yes","viaduct","movable"): return "bridge"
    if tags.get("barrier") in ("guard_rail","cable_barrier","fence"): return "guardrail"
    if tags.get("barrier") in ("wall","retaining_wall") or tags.get("man_made")=="embankment": return "retaining_wall"
    if tags.get("waterway") in ("ditch","drain","stream") or tags.get("man_made")=="drain": return "drainage"
    if is_node and ("traffic_sign" in tags or tags.get("highway") in ("stop","give_way","traffic_signals","crossing")): return "sign"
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
      way["man_made"="embankment"]{bbox};
      node["traffic_sign"]{bbox};
      node["highway"~"^(stop|give_way|traffic_signals|crossing)$"]{bbox};
      node["tourism"]{bbox}; node["historic"]{bbox};
      node["amenity"="place_of_worship"]{bbox};
    );out body geom;"""
    payload=None
    for endpoint in ("https://overpass-api.de/api/interpreter","https://overpass.kumi.systems/api/interpreter"):
        try:
            response=requests.post(endpoint,data={"data":query},timeout=210); response.raise_for_status()
            payload=response.json(); break
        except Exception as exc:
            print(f"Overpass endpoint failed: {endpoint}: {exc}"); time.sleep(2)
    if payload is None: raise RuntimeError("All Overpass endpoints failed.")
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
            geom=LineString([(p["lon"],p["lat"]) for p in geometry])
        projected=project_geometry(TO_UTM,geom)
        if projected.distance(route_union)>(250 if kind=="landmark" else 65): continue
        output.append({
            "osmId":f'{element["type"]}/{element["id"]}',"kind":kind,"geometry":coords,
            "name":tags.get("name",""),"ref":tags.get("ref",""),"highway":tags.get("highway",""),
            "surface":tags.get("surface",""),"lanes":tags.get("lanes",""),
            "widthM":parse_width(tags),
            "shoulder":tags.get("shoulder",""),
            "shoulderWidthM":parse_width({"width":tags.get("shoulder:width:both",tags.get("shoulder:width",""))}),
            "bridge":tags.get("bridge",""),"barrier":tags.get("barrier",""),
            "waterway":tags.get("waterway",""),"manMade":tags.get("man_made",""),
            "trafficSign":tags.get("traffic_sign",""),"height":tags.get("height",""),"tags":tags
        })
    result={"source":"OpenStreetMap via Overpass API","retrievedUtc":time.strftime("%Y-%m-%dT%H:%M:%SZ",time.gmtime()),
      "license":"OpenStreetMap contributors, ODbL 1.0","bbox":[west,south,east,north],
      "routeCorridorFilterMeters":65,"landmarkFilterMeters":250,"featureCount":len(output),"features":output}
    OUT.write_text(json.dumps(result,separators=(",",":"),ensure_ascii=False)+"\n",encoding="utf-8")
    print(f"Saved {len(output)} OSM roadside features.")

if __name__=="__main__": main()
