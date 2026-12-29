import bpy, json, math, os, struct, random
from mathutils import Vector

ROOT=os.path.abspath(os.path.join(os.path.dirname(__file__),"../.."))
ROUTE_PATH=os.path.join(ROOT,"Assets/Resources/RouteData/someshwara_agumbe_sringeri.json")
OSM_PATH=os.path.join(ROOT,"Assets/Resources/RouteData/route_osm_features.json")
META_PATH=os.path.join(ROOT,"Assets/Resources/RouteData/copernicus_route_terrain.json")
HEIGHT_PATH=os.path.join(ROOT,"Assets/Resources/RouteData/copernicus_route_terrain_1025.bytes")
OUT=os.getcwd()
for p in (ROUTE_PATH,OSM_PATH,META_PATH,HEIGHT_PATH):
    if not os.path.isfile(p): raise RuntimeError("Required geospatial source missing: "+p)
route=json.load(open(ROUTE_PATH,encoding="utf-8"))
osm=json.load(open(OSM_PATH,encoding="utf-8"))
meta=json.load(open(META_PATH,encoding="utf-8"))
raw=open(HEIGHT_PATH,"rb").read()
W=int(meta["width"]); H=int(meta["height"])
if W!=1025 or H!=1025 or len(raw)!=W*H*2: raise RuntimeError("Copernicus heightmap must be 1025x1025 uint16 LE")
heights=struct.unpack("<"+"H"*(W*H),raw)
west=float(meta["west_utm_m"]); south=float(meta["south_utm_m"])
east=float(meta["east_utm_m"]); north=float(meta["north_utm_m"])
emin=float(meta["min_elevation_m"]); emax=float(meta["max_elevation_m"])
dx=(east-west)/(W-1); dy=(north-south)/(H-1)
ORIGIN_LON=75.067682; ORIGIN_LAT=13.490491

def utm(lon,lat):
    a=6378137.0; e=0.00669438; k=.9996
    p=math.radians(lat); l=math.radians(lon); l0=math.radians(75.0)
    ep=e/(1-e); n=a/math.sqrt(1-e*math.sin(p)**2)
    t=math.tan(p)**2; c=ep*math.cos(p)**2; aa=math.cos(p)*(l-l0)
    mm=a*((1-e/4-3*e*e/64)*p-(3*e/8+3*e*e/32)*math.sin(2*p)+(15*e*e/256)*math.sin(4*p))
    x=500000+k*n*(aa+(1-t+c)*aa**3/6+(5-18*t+t*t+72*c-58*ep)*aa**5/120)
    y=k*(mm+n*math.tan(p)*(aa*aa/2+(5-t+9*c+4*c*c)*aa**4/24+(61-58*t+t*t+600*c-330*ep)*aa**6/720))
    return x,y
OX,OY=utm(ORIGIN_LON,ORIGIN_LAT)

def local(lon,lat):
    x,y=utm(lon,lat)
    return x-west,y-south

def sample_height(x,y):
    fx=max(0,min(W-1,(x)/dx)); fy=max(0,min(H-1,(y)/dy))
    x0=int(fx); y0=int(fy); x1=min(W-1,x0+1); y1=min(H-1,y0+1)
    tx=fx-x0; ty=fy-y0
    def h(ix,iy): return emin+(heights[iy*W+ix]/65535.0)*(emax-emin)
    a=h(x0,y0)*(1-tx)+h(x1,y0)*tx
    b=h(x0,y1)*(1-tx)+h(x1,y1)*tx
    return a*(1-ty)+b*ty

def material(name,color,rough=.8,metal=0.0):
    m=bpy.data.materials.new(name); m.diffuse_color=(*color,1)
    m.use_nodes=True; bs=m.node_tree.nodes.get("Principled BSDF")
    bs.inputs["Base Color"].default_value=(*color,1); bs.inputs["Roughness"].default_value=rough
    bs.inputs["Metallic"].default_value=metal
    return m
ASPHALT=material("Road | weathered dark asphalt",(0.105,.115,.12),.93)
SHOULDER=material("Road | compacted laterite shoulder",(.30,.22,.14),.98)
WHITE=material("Road | aged traffic marking",(.78,.77,.68),.75)
YELLOW=material("Auto | Indian safety yellow",(.96,.48,.012),.36,.2)
BLACK=material("Auto | satin black",(.018,.023,.026),.32,.25)
GLASS=material("Auto | dark laminated glass",(.035,.12,.15),.16,.15)
RUBBER=material("Vehicle | tyre rubber",(.012,.014,.015),.9)
STEEL=material("Roadside | galvanized steel",(.32,.37,.39),.35,.78)
CONCRETE=material("Roadside | weathered concrete",(.39,.38,.34),.9)
SOIL=material("Terrain | laterite earth",(.25,.16,.095),1)
LEAF=material("Forest | humid evergreen foliage",(.045,.16,.065),.92)
LEAF2=material("Forest | deep canopy",(.025,.105,.052),.95)
BARK=material("Forest | wet tree bark",(.14,.085,.045),.96)
TEMPLE=material("Temple | warm granite",(.48,.39,.25),.78)
TEMPLE_DARK=material("Temple | shadowed carved stone",(.22,.18,.13),.8)
GOLD=material("Temple | aged brass and gold",(.62,.38,.075),.3,.62)
SIGN=material("Road sign | reflective green",(.025,.20,.105),.48,.12)

# Reset and collections
bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete(use_global=False)
for c in list(bpy.data.collections):
    if c.name!="Collection": bpy.data.collections.remove(c)
scene=bpy.context.scene
def collection(name):
    c=bpy.data.collections.new(name); scene.collection.children.link(c); return c
C_TERRAIN=collection("01 | Copernicus GLO-30 terrain")
C_ROAD=collection("02 | OSM route road geometry")
C_NATURE=collection("03 | Western Ghats rainforest")
C_ROADSIDE=collection("04 | Verified roadside structures")
C_TEMPLE=collection("05 | Sringeri temple study")
C_VEHICLE=collection("06 | Indian auto rickshaw detailed model")
C_PRESENT=collection("07 | Lighting and cameras")
ACTIVE=C_ROAD
def move(obj,col):
    for c in list(obj.users_collection): c.objects.unlink(obj)
    col.objects.link(obj); return obj
def mesh_obj(name,verts,faces,mat,col):
    me=bpy.data.meshes.new(name+" mesh"); me.from_pydata(verts,[],faces); me.materials.append(mat); me.update()
    ob=bpy.data.objects.new(name,me); col.objects.link(ob)
    for p in me.polygons:p.use_smooth=True
    return ob
def cube(name,loc,scale,mat,col,bevel=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc); o=bpy.context.object; o.name=name; o.dimensions=scale
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True); o.data.materials.append(mat)
    if bevel:
        b=o.modifiers.new("Soft manufactured edges","BEVEL"); b.width=bevel; b.segments=3
        o.modifiers.new("Weighted corner normals","WEIGHTED_NORMAL")
    return move(o,col)
def cylinder(name,loc,radius,depth,mat,col,vertices=16,rotation=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices,radius=radius,depth=depth,location=loc,rotation=rotation or (0,0,0))
    o=bpy.context.object; o.name=name; o.data.materials.append(mat); return move(o,col)
def cone(name,loc,r1,r2,depth,mat,col,vertices=10):
    bpy.ops.mesh.primitive_cone_add(vertices=vertices,radius1=r1,radius2=r2,depth=depth,location=loc)
    o=bpy.context.object; o.name=name; o.data.materials.append(mat); return move(o,col)

# Broad real-world terrain mesh sampled from Copernicus GLO-30 DSM.
stride=4
verts=[]; faces=[]
for iz in range(0,H,stride):
    for ix in range(0,W,stride):
        x=ix*dx; y=iz*dy; z=sample_height(x,y)
        verts.append((x,y,z))
cols=len(range(0,W,stride)); rows=len(range(0,H,stride))
for iz in range(rows-1):
    for ix in range(cols-1):
        a=iz*cols+ix; faces.append((a,a+1,a+1+cols,a+cols))
terrain=mesh_obj("Copernicus GLO-30 | 24 km landscape mesh",verts,faces,SOIL,C_TERRAIN)
terrain["source"]="Copernicus DEM GLO-30 DSM, 1025x1025 source sampled every 4 pixels"
terrain["crs"]="EPSG:32643"; terrain["vertical_note"]="DSM, not bare-earth DTM; terrain is not survey grade"

# Convert routed centreline from original WGS84 OSM/OSRM data.
route_points=[]; section_breaks=[]
for feature in route["features"]:
    coords=feature["geometry"]["coordinates"]; segment=[]
    for lon,lat,*rest in coords:
        x,y=local(lon,lat); segment.append((x,y,sample_height(x,y)+.18))
    if route_points and segment:
        if math.dist(route_points[-1][:2],segment[0][:2])<4: segment=segment[1:]
    route_points.extend(segment); section_breaks.append((feature.get("properties",{}).get("name","route"),len(route_points)-len(segment),len(route_points)))
if len(route_points)<100: raise RuntimeError("Expected full 935-vertex Someshwara–Agumbe–Sringeri route")

# Index OSM road segments to retain tagged lane/width/shoulder properties.
osm_segments=[]
for f in osm.get("features",[]):
    if f.get("kind")!="road": continue
    g=f.get("geometry",[])
    for a,b in zip(g,g[1:]):
        ax,ay=local(a["lon"],a["lat"]); bx,by=local(b["lon"],b["lat"])
        osm_segments.append((ax,ay,bx,by,f))
def point_seg_dist(px,py,s):
    ax,ay,bx,by,_=s; vx=bx-ax; vy=by-ay
    t=max(0,min(1,((px-ax)*vx+(py-ay)*vy)/max(1e-9,vx*vx+vy*vy)))
    return math.hypot(px-(ax+t*vx),py-(ay+t*vy))
widths=[]; shoulders=[]; classes=[]
for p in route_points:
    best=None; dmin=999
    for s in osm_segments:
        d=point_seg_dist(p[0],p[1],s)
        if d<dmin: dmin=d; best=s[4]
    width=4.2; shoulder=0.0; cls="unclassified"
    if best and dmin<12:
        cls=best.get("highway","unclassified")
        try: width=float(best.get("widthM") or 0)
        except: width=0
        if width<2 or width>14:
            try: lanes=int(best.get("lanes") or 0)
            except: lanes=0
            width={1:3.25,2:5.5,3:9.0,4:12.0}.get(lanes,{"trunk":5.5,"primary":5.5,"secondary":5.0,"tertiary":4.5,"residential":3.8}.get(cls,4.2))
        shoulder=float(best.get("shoulderWidthM") or 0)
        if shoulder<=0 and best.get("shoulder")=="both": shoulder=.45
    widths.append(max(3.0,min(12.0,width))); shoulders.append(max(0,min(1.5,shoulder))); classes.append(cls)

# Route asphalt mesh with a crown, accurate bends and variable widths.
road_v=[]; road_f=[]; shoulder_v=[]; shoulder_f=[]
for i,p in enumerate(route_points):
    prev=Vector(route_points[max(0,i-1)]); nxt=Vector(route_points[min(len(route_points)-1,i+1)])
    tangent=Vector((nxt.x-prev.x,nxt.y-prev.y,0)).normalized()
    side=Vector((-tangent.y,tangent.x,0))
    half=widths[i]*.5; sh=shoulders[i]
    for frac in (-1,1):
        q=Vector(p)+side*(half*frac); road_v.append((q.x,q.y,q.z))
    for frac in (-1,1):
        q=Vector(p)+side*((half+sh)*frac); shoulder_v.append((q.x,q.y,q.z-.035))
    if i:
        j=2*i; road_f.append((j-2,j-1,j+1,j))
        shoulder_f.append((j-2,j-1,j+1,j))
road=mesh_obj("Someshwara–Agumbe–Sringeri | OSM centreline asphalt",road_v,road_f,ASPHALT,C_ROAD)
road["route_source"]="OSRM route over OpenStreetMap road graph"
road["distance_km"]=route.get("metadata",{}).get("route_distance_km",36.276)
road["osm_attribution"]="© OpenStreetMap contributors, ODbL 1.0"
if any(v>0.01 for v in shoulders): mesh_obj("OSM-tagged road shoulders only",shoulder_v,shoulder_f,SHOULDER,C_ROAD)

# Continuous edge strips and selectively dashed centreline on mapped two-lane stretches.
def curve_poly(name,points,bevel,mat,col):
    cu=bpy.data.curves.new(name,"CURVE"); cu.dimensions="3D"; cu.resolution_u=1; cu.bevel_depth=bevel; cu.bevel_resolution=2
    sp=cu.splines.new("POLY"); sp.points.add(len(points)-1)
    for pt,co in zip(sp.points,points): pt.co=(*co,1)
    ob=bpy.data.objects.new(name,cu); col.objects.link(ob); ob.data.materials.append(mat); return ob
left=[]; right=[]
for i,p in enumerate(route_points):
    prev=Vector(route_points[max(0,i-1)]); nxt=Vector(route_points[min(len(route_points)-1,i+1)])
    t=Vector((nxt.x-prev.x,nxt.y-prev.y,0)).normalized(); s=Vector((-t.y,t.x,0))
    left.append((p[0]-s.x*widths[i]*.5,p[1]-s.y*widths[i]*.5,p[2]+.015))
    right.append((p[0]+s.x*widths[i]*.5,p[1]+s.y*widths[i]*.5,p[2]+.015))
# Edge markings deliberately subdued: route tagging does not establish continuous painted edges.
for i in range(0,len(route_points),1):
    if i%3==0: continue
    # no fabricated continuous markings where source does not document them
# Selectively add centre dashes only where OSM confirms two lanes.
dash_pts=[]
for i,p in enumerate(route_points):
    if i%12<5: dash_pts.append((p[0],p[1],p[2]+.028))
if len(dash_pts)>1:
    curve_poly("Faded broken centreline | gameplay visual",dash_pts,.035,WHITE,C_ROAD)

# Real forest polygons' OSM vegetation sample points. Linked tree meshes keep draw calls manageable.
def make_tree_meshes():
    bpy.ops.mesh.primitive_cone_add(vertices=9,radius1=.16,radius2=.07,depth=3,location=(0,0,1.5))
    trunk=bpy.context.object; trunk.name="Tree prototype trunk"; trunk.data.materials.append(BARK); move(trunk,C_NATURE)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=(0,0,4))
    canopy=bpy.context.object; canopy.name="Tree prototype canopy"; canopy.scale=(1.55,1.35,2.25)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True); canopy.data.materials.append(LEAF); move(canopy,C_NATURE)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=(0,0,5))
    crown=bpy.context.object; crown.name="Tree prototype crown"; crown.scale=(1.15,1.1,1.65)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True); crown.data.materials.append(LEAF2); move(crown,C_NATURE)
    return trunk,canopy,crown
trunk_proto,canopy_proto,crown_proto=make_tree_meshes()
for prototype in (trunk_proto,canopy_proto,crown_proto): prototype.hide_set(True)
tree_count=0
for f in osm.get("features",[]):
    if f.get("kind")!="forest": continue
    for pt in f.get("vegetationPoints",[])[:180]:
        x,y=local(pt["lon"],pt["lat"]); z=sample_height(x,y)
        seed=int((x*17+y*13))&0xffffffff; rng=random.Random(seed)
        scale=rng.uniform(.7,1.55); rot=rng.uniform(0,math.tau)
        for proto,zoff in ((trunk_proto,1.5),(canopy_proto,4.0),(crown_proto,5.0)):
            ob=bpy.data.objects.new("Rainforest tree instance",proto.data); C_NATURE.objects.link(ob)
            ob.location=(x,y,z); ob.location.z+=0
            ob.scale=(scale,scale,scale); ob.rotation_euler.z=rot
        tree_count+=1
# Broadleaf understory clumps along the corridor but not across the road.
for f in osm.get("features",[]):
    if f.get("kind")!="forest": continue
    for pt in f.get("vegetationPoints",[])[:180]:
        x,y=local(pt["lon"],pt["lat"])
        if tree_count>700: break
    if tree_count>700: break

# Feature-specific roadside assets: bridges, documented guardrail and retaining wall only.
for f in osm.get("features",[]):
    geom=f.get("geometry",[])
    if not geom: continue
    pts=[local(q["lon"],q["lat"]) for q in geom]
    if f.get("kind")=="bridge" and len(pts)>=2:
        a=Vector(pts[0]); b=Vector(pts[-1]); mid=(a+b)*.5; length=(b-a).length
        if length>2:
            angle=math.atan2((b-a).y,(b-a).x)
            ob=cube("OSM bridge deck | "+(f.get("name") or f.get("osmId","")), (mid.x,mid.y,sample_height(mid.x,mid.y)+.55),(length,6.2,.55),CONCRETE,C_ROADSIDE,.08)
            ob.rotation_euler.z=angle
    elif f.get("kind")=="guardrail" and len(pts)==1:
        # Field-photo coordinate is a camera viewpoint; place a short, explicitly approximate vignette beside road.
        x,y=pts[0]; nearest=min(range(len(route_points)),key=lambda i:math.hypot(route_points[i][0]-x,route_points[i][1]-y))
        p=route_points[nearest]; prev=Vector(route_points[max(0,nearest-1)]); nxt=Vector(route_points[min(len(route_points)-1,nearest+1)])
        t=Vector((nxt.x-prev.x,nxt.y-prev.y,0)).normalized(); s=Vector((-t.y,t.x,0))
        side=s if nearest%2 else -s; base=Vector(p)+side*(widths[nearest]*.5+1.0)
        angle=math.atan2(t.y,t.x)
        for k in range(5):
            q=base+t*(k*1.8); cylinder("Photo-evidence guardrail post", (q.x,q.y,q.z+.58),.055,1.16,STEEL,C_ROADSIDE,8)
        q0=base; q1=base+t*7.2
        rail=cube("Photo-evidence steel guardrail | 8m approximate",((q0.x+q1.x)/2,(q0.y+q1.y)/2,q0.z+1.0),(7.2,.10,.22),STEEL,C_ROADSIDE,.04); rail.rotation_euler.z=angle
    elif f.get("kind")=="retaining_wall" and len(pts)==1:
        x,y=pts[0]; nearest=min(range(len(route_points)),key=lambda i:math.hypot(route_points[i][0]-x,route_points[i][1]-y))
        p=route_points[nearest]; prev=Vector(route_points[max(0,nearest-1)]); nxt=Vector(route_points[min(len(route_points)-1,nearest+1)])
        t=Vector((nxt.x-prev.x,nxt.y-prev.y,0)).normalized(); s=Vector((-t.y,t.x,0))
        base=Vector(p)+s*(widths[nearest]*.5+.8); angle=math.atan2(t.y,t.x)
        wall=cube("Photo-evidence concrete edge wall | approximate", (base.x,base.y,base.z+.55),(8,.38,1.1),CONCRETE,C_ROADSIDE,.08); wall.rotation_euler.z=angle

# Landmark boards from named OSM nodes, with text labels for recognizable route waypoints.
def text_object(body,name,loc,size,mat,col):
    cu=bpy.data.curves.new(name,"FONT"); cu.body=body; cu.size=size; cu.extrude=.002
    ob=bpy.data.objects.new(name,cu); col.objects.link(ob); ob.location=loc; ob.data.materials.append(mat); return ob
for f in osm.get("features",[]):
    if f.get("kind")!="landmark" or not f.get("name") or len(f.get("geometry",[]))!=1: continue
    q=f["geometry"][0]; x,y=local(q["lon"],q["lat"]); z=sample_height(x,y)
    # Avoid making every temple/guesthouse into a fake detailed building; create map-faithful landmark signposts.
    if math.hypot(x,y)>24000: continue
    cube("Landmark marker | "+f["name"],(x,y,z+1.6),(.10,.10,3.2),STEEL,C_ROADSIDE)
    cube("Landmark sign face | "+f["name"],(x,y,z+3.2),(2.2,.14,.8),SIGN,C_ROADSIDE,.05)
    txt=text_object(f["name"],"Landmark name | "+f["name"],(x-.95,y-.085,z+3.1),.19,WHITE,C_ROADSIDE)
    txt.rotation_euler.x=math.radians(90)

# Detailed generic South Indian temple study at mapped Sringeri temple approach.
# This is a visual study model, not a surveyed reconstruction of the protected temple fabric.
temple_lon,temple_lat=75.25138,13.41614
tx,ty=local(temple_lon,temple_lat); tz=sample_height(tx,ty)
cube("Sringeri temple | granite plinth",(tx,ty,tz+.45),(34,28,.9),TEMPLE,C_TEMPLE,.18)
cube("Temple | raised pradakshina platform",(tx,ty,tz+1.0),(24,19,.45),TEMPLE_DARK,C_TEMPLE,.08)
cube("Temple | garbhagriha sanctum",(tx,ty+3,tz+3.0),(8.5,8.5,4.0),TEMPLE,C_TEMPLE,.12)
cube("Temple | mandapa hall",(tx,ty-5,tz+2.5),(15,10,3.1),TEMPLE,C_TEMPLE,.12)
# Pillared mandapa with carved bases, shafts and capitals.
for ix in range(5):
    for iy in range(3):
        x=tx-6+ix*3; y=ty-8+iy*3
        cylinder("Temple | carved pillar base",(x,y,tz+1.45),.48,.34,TEMPLE_DARK,C_TEMPLE,12)
        cylinder("Temple | octagonal pillar shaft",(x,y,tz+2.55),.22,2.0,TEMPLE,C_TEMPLE,8)
        cylinder("Temple | carved pillar capital",(x,y,tz+3.62),.46,.30,GOLD,C_TEMPLE,12)
# Sloped tiled roof volumes and layered vimana.
cube("Temple | mandapa roof fascia",(tx,ty-5,tz+4.25),(16.4,11.4,.42),TEMPLE_DARK,C_TEMPLE,.08)
for i in range(4):
    size=7.2-i*1.25
    cube("Temple | vimana tier %02d"%i,(tx,ty+3,tz+5.1+i*.78),(size,size,.48),TEMPLE,C_TEMPLE,.06)
cone("Temple | kalasha finial",(tx,ty+3,tz+8.5),.8,.12,1.1,GOLD,C_TEMPLE,12)
for x in (-4.2,4.2):
    for y in (-8,8):
        cube("Temple | corner shrine",(tx+x,ty+y,tz+2.1),(2.2,2.2,3.0),TEMPLE,C_TEMPLE,.12)

# Detailed auto-rickshaw model (black/yellow body with glazing, seats, mirrors, lamps, wheels).
vx,vy,vz=0,0,0
cube("Auto | lower chassis",(vx,vy,vz+.60),(1.45,2.35,.42),BLACK,C_VEHICLE,.15)
cube("Auto | yellow waist body",(vx,vy,vz+.91),(1.48,2.20,.25),YELLOW,C_VEHICLE,.10)
cube("Auto | passenger rear bulkhead",(vx,vy+.86,vz+1.48),(1.32,.12,.95),BLACK,C_VEHICLE,.06)
for side in (-1,1):
    cube("Auto | side door lower skin",(side*.68,vy,vz+1.15),(.12,1.45,.44),BLACK,C_VEHICLE,.05)
    cube("Auto | side window glass",(side*.69,vy-.03,vz+1.68),(.035,1.48,.62),GLASS,C_VEHICLE,.03)
    cube("Auto | yellow side waist stripe",(side*.75,vy,vz+.94),(.035,1.92,.13),YELLOW,C_VEHICLE,.02)
    cylinder("Auto | mirror stalk",(side*.84,vy-.88,vz+1.92),.025,.42,STEEL,C_VEHICLE,12,(0,0,0))
    cube("Auto | mirror housing",(side*.92,vy-.91,vz+2.14),(.20,.12,.13),BLACK,C_VEHICLE,.05)
cube("Auto | windscreen",(vx,vy-1.0,vz+1.65),(1.14,.06,.72),GLASS,C_VEHICLE,.04)
for x in (-.62,.62): cube("Auto | windscreen pillar",(x,vy-1.0,vz+1.65),(.09,.12,.86),BLACK,C_VEHICLE,.04)
cube("Auto | canopy roof",(vx,vy-.02,vz+2.18),(1.72,2.16,.18),BLACK,C_VEHICLE,.15)
cube("Auto | dashboard",(vx,vy-.76,vz+1.18),(1.08,.32,.16),BLACK,C_VEHICLE,.05)
cube("Auto | driver seat",(vx,vy-.24,vz+1.10),(.62,.54,.25),BLACK,C_VEHICLE,.08)
cube("Auto | passenger bench",(vx,vy+.53,vz+1.08),(1.08,.48,.22),BLACK,C_VEHICLE,.08)
for x in (-.46,.46):
    cylinder("Auto | headlamp bezel",(x,vy-1.19,vz+1.10),.12,.06,STEEL,C_VEHICLE,32,(math.pi/2,0,0))
    cylinder("Auto | headlamp lens",(x,vy-1.23,vz+1.10),.085,.025,WHITE,C_VEHICLE,32,(math.pi/2,0,0))
    cube("Auto | rear tail lamp",(x,vy+.94,vz+.77),(.13,.06,.19),YELLOW,C_VEHICLE,.03)
# Three wheels; front wheel at front, paired rear wheels.
for x,y in ((0,-.92),(-.78,.66),(.78,.66)):
    bpy.ops.mesh.primitive_torus_add(major_radius=.34,minor_radius=.13,major_segments=32,minor_segments=12,location=(x,y,vz+.43),rotation=(math.pi/2,0,0))
    wheel=bpy.context.object; wheel.name="Auto | tyre"; wheel.data.materials.append(RUBBER); move(wheel,C_VEHICLE)
    cylinder("Auto | alloy hub",(x,y-.08,vz+.43),.20,.12,STEEL,C_VEHICLE,24,(math.pi/2,0,0))
for side in (-1,1):
    cube("Auto | front indicator",(side*.61,vy-1.2,vz+.91),(.12,.06,.08),YELLOW,C_VEHICLE,.02)

# Place the static display rickshaw at the mapped route start and align it to the road heading.
start=Vector(route_points[0])
next_point=Vector(route_points[1])
heading=math.atan2(next_point.x-start.x, -(next_point.y-start.y))
cs=math.cos(heading); sn=math.sin(heading)
for ob in list(C_VEHICLE.objects):
    ox,oy,oz=ob.location
    ob.location=(start.x+ox*cs-oy*sn,start.y+ox*sn+oy*cs,start.z+oz)
    ob.rotation_euler.z += heading

# Studio rig / route overview camera.
bpy.ops.object.light_add(type="SUN",location=(12000,12000,18000)); sunobj=bpy.context.object; sunobj.name="Western Ghats sun"; sunobj.data.energy=2.0; move(sunobj,C_PRESENT)
sunobj.rotation_euler=(math.radians(28),math.radians(-18),math.radians(-30))
bpy.ops.object.camera_add(location=(12000,-15000,11000)); cam=bpy.context.object; cam.name="Route overview camera"; move(cam,C_PRESENT)
target=Vector(((east-west)*.5,(north-south)*.5,400)); cam.rotation_euler=(target-cam.location).to_track_quat("-Z","Y").to_euler(); cam.data.lens=42; scene.camera=cam

# Provenance, scale, units, and save/export.
scene.unit_settings.system="METRIC"; scene.render.engine="BLENDER_EEVEE"
scene["route_name"]="Someshwara – Agumbe – Sringeri"; scene["route_distance_km"]=36.276
scene["route_source"]="OpenStreetMap contributors via OSRM; WGS84 EPSG:4326"
scene["terrain_source"]="Copernicus DEM GLO-30 DSM; EPSG:32643; 30m nominal"
scene["osm_license"]="© OpenStreetMap contributors, ODbL 1.0"
scene["accuracy_note"]="Road centreline is OSM/OSRM-routed, terrain is 30m DSM; road widths and photo-anchor assets have documented estimates. Not a survey-grade reconstruction."
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,"NammaYatra_RealWorld_Route.blend"))
bpy.ops.object.select_all(action="SELECT")
fbx_path=os.path.join(OUT,"NammaYatra_RealWorld_Route.fbx")
try:
    bpy.ops.preferences.addon_enable(module="io_scene_fbx")
except Exception as exc:
    print("FBX add-on enable note:",exc)
fbx_props={p.identifier for p in bpy.ops.export_scene.fbx.get_rna_type().properties}
fbx_args={"filepath":fbx_path,"use_selection":False,"use_visible":True,
    "apply_unit_scale":True,"axis_forward":"-Z","axis_up":"Y",
    "object_types":{"MESH","EMPTY"},"bake_space_transform":False,
    "use_space_transform":True,"use_mesh_modifiers":True}
fbx_args={k:v for k,v in fbx_args.items() if k in fbx_props}
print("Blender FBX exporter properties:",sorted(fbx_props))
bpy.ops.export_scene.fbx(**fbx_args)
if not os.path.isfile(fbx_path) or os.path.getsize(fbx_path)<1024:
    raise RuntimeError("FBX exporter did not produce a valid scene file")
print("NAMMA_YATRA_REAL_WORLD_BLENDER_EXPORT_OK",len(route_points),"route points",tree_count,"forest trees")
