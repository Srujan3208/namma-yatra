#!/usr/bin/env python3
"""Build a Unity heightmap from Copernicus DEM GLO-30 for Namma Yatra.
The source is a 30 m digital surface model (DSM), not a bare-earth DTM.
"""
import json, math, os
from pathlib import Path
import numpy as np
import rasterio
from rasterio.transform import from_bounds
from rasterio.warp import Resampling, reproject, transform
from rasterio.windows import from_bounds as window_from_bounds
from scipy.ndimage import gaussian_filter, distance_transform_edt

ROOT = Path(__file__).resolve().parents[2]
ROUTE = ROOT / "Assets/Resources/RouteData/someshwara_agumbe_sringeri.json"
OUT = ROOT / "Assets/Resources/RouteData"
DEM_URL = ("https://copernicus-dem-30m.s3.eu-central-1.amazonaws.com/"
 "Copernicus_DSM_COG_10_N13_00_E075_00_DEM/"
 "Copernicus_DSM_COG_10_N13_00_E075_00_DEM.tif")
SIZE, HALF_EXTENT_M, NODATA = 513, 12000.0, -9999.0

def utm43(lon, lat):
    x, y = transform("EPSG:4326", "EPSG:32643", [lon], [lat])
    return float(x[0]), float(y[0])

def main():
    route = json.loads(ROUTE.read_text(encoding="utf-8"))
    coords = [p for f in route["features"] for p in f["geometry"]["coordinates"]]
    if len(coords) < 10: raise RuntimeError("Route GeoJSON is missing coordinates.")
    xy = [utm43(p[0], p[1]) for p in coords]
    cx = (min(p[0] for p in xy) + max(p[0] for p in xy)) / 2
    cy = (min(p[1] for p in xy) + max(p[1] for p in xy)) / 2
    left, bottom, right, top = cx-12000, cy-12000, cx+12000, cy+12000
    dst_transform = from_bounds(left, bottom, right, top, SIZE, SIZE)
    with rasterio.Env(GDAL_DISABLE_READDIR_ON_OPEN="EMPTY_DIR", CPL_VSIL_CURL_ALLOWED_EXTENSIONS=".tif"):
      with rasterio.open(DEM_URL) as src:
        west, south, east, north = transform("EPSG:32643","EPSG:4326",
          [left,right,right,left],[bottom,bottom,top,top])
        bounds=(min(west),min(south),max(east),max(north))
        window=window_from_bounds(*bounds,transform=src.transform).round_offsets().round_lengths()
        window=window.intersection(rasterio.windows.Window(0,0,src.width,src.height))
        source=src.read(1,window=window).astype(np.float32)
        dem=np.full((SIZE,SIZE),NODATA,dtype=np.float32)
        reproject(source=source,destination=dem,src_transform=src.window_transform(window),
          src_crs=src.crs,src_nodata=src.nodata,dst_transform=dst_transform,
          dst_crs="EPSG:32643",dst_nodata=NODATA,resampling=Resampling.bilinear)
    valid=dem!=NODATA
    if valid.mean()<0.98: raise RuntimeError(f"DEM coverage incomplete: {valid.mean():.1%}")
    if not valid.all():
      _,nearest=distance_transform_edt(~valid,return_indices=True)
      dem[~valid]=dem[tuple(nearest[:,~valid])]
    dem=gaussian_filter(dem,sigma=0.8,mode="nearest")
    # Median correction aligns broad DSM elevations to the route's interpolated SRTM90m profile.
    offsets=[]
    for p,(x,y) in zip(coords,xy):
      col,row=~dst_transform*(x,y); ri,ci=int(round(row)),int(round(col))
      if 0<=ri<SIZE and 0<=ci<SIZE and len(p)>=3: offsets.append(float(p[2])-float(dem[ri,ci]))
    if len(offsets)<20: raise RuntimeError("Insufficient route/DEM overlap.")
    correction=float(np.median(offsets)); aligned=dem+correction
    minimum,maximum=float(aligned.min()),float(aligned.max())
    if not math.isfinite(minimum) or maximum-minimum<10: raise RuntimeError("Invalid DEM range.")
    packed=np.flipud(np.rint(np.clip((aligned-minimum)/(maximum-minimum),0,1)*65535).astype("<u2"))
    OUT.mkdir(parents=True,exist_ok=True)
    (OUT/"copernicus_route_terrain_513.bytes").write_bytes(packed.tobytes())
    meta={"source":"Copernicus DEM GLO-30 Public, AWS Open Data","source_url":DEM_URL,
      "source_type":"DSM (vegetation/buildings may affect heights)","license":"Copernicus DEM GLO-30 public licence",
      "source_resolution":"nominal 30 m; native grid spacing varies with latitude","crs":"EPSG:32643",
      "width":SIZE,"height":SIZE,"west_utm_m":left,"south_utm_m":bottom,"east_utm_m":right,"north_utm_m":top,
      "min_elevation_m":minimum,"max_elevation_m":maximum,"vertical_alignment_median_offset_m":correction,
      "vertical_alignment_note":"Median match to route SRTM90m elevations; not a geodetic survey.",
      "smoothing_sigma_pixels":0.8,"retrieved_utc":os.environ.get("SOURCE_DATE_EPOCH","workflow-run"),
      "route_vertices_used":len(offsets)}
    (OUT/"copernicus_route_terrain.json").write_text(json.dumps(meta,indent=2)+"\n",encoding="utf-8")
    print(f"Generated {SIZE}x{SIZE}; elevation {minimum:.1f}-{maximum:.1f}m; vertical correction {correction:.1f}m.")

if __name__=="__main__": main()
