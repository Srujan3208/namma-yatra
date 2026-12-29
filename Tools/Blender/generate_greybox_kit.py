import bpy
import math
import os
from mathutils import Vector

# Namma Yatra modular greybox asset kit.
# Compatible with Blender 3.4+ background mode.
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
for datablocks in (bpy.data.meshes, bpy.data.curves, bpy.data.materials):
    pass

def mat(name, value):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color = (*value, 1.0)
    return m

MAT_ROAD = mat("GB_Road_Concrete", (0.30, 0.32, 0.34))
MAT_GROUND = mat("GB_Terrain", (0.42, 0.44, 0.46))
MAT_STRUCTURE = mat("GB_Structure", (0.56, 0.58, 0.60))
MAT_DARK = mat("GB_Dark_Details", (0.18, 0.20, 0.22))
MAT_GLASS = mat("GB_Glass", (0.38, 0.42, 0.46))
MAT_FOLIAGE = mat("GB_Foliage", (0.34, 0.38, 0.34))
MAT_WHEEL = mat("GB_Rubber", (0.10, 0.11, 0.12))

def finish(obj, name, material):
    obj.name = name
    if material:
        obj.data.materials.append(material)
    return obj

def cube(name, loc, scale, material):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o=bpy.context.object
    o.dimensions=scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(o,name,material)

def cyl(name, loc, radius, depth, material, vertices=16, rotation=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=loc, rotation=rotation or (0,0,0))
    return finish(bpy.context.object,name,material)

def cone(name, loc, r1, r2, depth, material, vertices=12):
    bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=r1, radius2=r2, depth=depth, location=loc)
    return finish(bpy.context.object,name,material)

def mesh_obj(name, verts, faces, material):
    mesh=bpy.data.meshes.new(name+"_Mesh")
    mesh.from_pydata(verts, [], faces); mesh.materials.append(material); mesh.update()
    obj=bpy.data.objects.new(name,mesh); bpy.context.collection.objects.link(obj)
    return obj

def road_strip(name, points, width=6.0, material=MAT_ROAD):
    verts=[]; faces=[]
    for i,p in enumerate(points):
        p=Vector(p)
        if i==0: tangent=Vector(points[1])-p
        elif i==len(points)-1: tangent=p-Vector(points[i-1])
        else: tangent=Vector(points[i+1])-Vector(points[i-1])
        side=Vector((-tangent.y,tangent.x,0)).normalized()*(width*0.5)
        verts.extend([tuple(p-side),tuple(p+side)])
        if i: j=2*i; faces.append((j-2,j-1,j+1,j))
    return mesh_obj(name,verts,faces,material)

def wheel(name, loc, radius=0.48, width=0.22):
    return cyl(name,loc,radius,width,MAT_WHEEL,20,(math.pi/2,0,0))

def tree(name, x, y, z=0, height=7):
    cyl(name+"_Trunk",(x,y,z+height*.25),.22,height*.5,MAT_DARK,10)
    cone(name+"_Canopy_Lower",(x,y,z+height*.62),height*.30,.08,height*.62,MAT_FOLIAGE)
    cone(name+"_Canopy_Upper",(x,y,z+height*.82),height*.23,.02,height*.48,MAT_FOLIAGE)

# Road modules: straight, S-curve and hairpin. Local origin is module centre.
road_strip("Road_Straight_20m",[(-10,0,0),(10,0,0)],6.0)
road_strip("Road_S_Curve_24m",[(-12,-3,0),(-8,-2,0),(-4,1,0),(0,3,0),(4,2,0),(8,-1,0),(12,-3,0)],6.0)
hairpin=[(-8,-10,0),(-4,-10,0),(0,-9,0),(4,-7,0),(7,-3,0),(8,2,0),(6,7,0),(2,10,0),(-3,10,0),(-7,7,0),(-8,3,0)]
road_strip("Road_Hairpin_180deg_Blockout",hairpin,6.0)
# Shoulder / retaining-wall / barrier sample pieces
cube("Road_Shoulder_Left",(0,3.6,-.08),(20,.9,.16),MAT_GROUND)
cube("Retaining_Wall_Straight",(0,4.1,.8),(12,.35,1.6),MAT_STRUCTURE)
for x in range(-9,10,2):
    cyl("Guardrail_Post",(x,3.45,.65),.09,1.3,MAT_DARK,8)
cube("Guardrail_Rail",(0,3.45,1.15),(20,.12,.16),MAT_STRUCTURE)

# Bridge module
cube("Bridge_Deck",(0,0,.25),(18,7,.5),MAT_STRUCTURE)
for x in (-6,6):
    cube("Bridge_Pier",(x,0,-2),(1,1,4),MAT_DARK)
for y in (-3.25,3.25):
    cube("Bridge_Parapet",(0,y,.95),(18,.28,1.4),MAT_STRUCTURE)

# Terrain blockout tile and rock forms
cube("Terrain_Blockout_Tile",(0,0,-1.1),(30,30,2),MAT_GROUND)
for i,(x,y,s) in enumerate([(-9,-7,1.7),(-5,8,2.1),(9,6,1.5),(11,-8,2.4)]):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=s,location=(x,y,0))
    o=bpy.context.object; o.scale=(1.4,1.0,.8); bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    finish(o,"Rock_Blockout_%02d"%i,MAT_STRUCTURE)

# Tree variants
tree("Tree_Conifer_Blockout_A",-10,-10,0,8)
tree("Tree_Conifer_Blockout_B",-13,4,0,6)
tree("Tree_Conifer_Blockout_C",12,11,0,9)
tree("Tree_Conifer_Blockout_D",14,-4,0,7)

# Rickshaw blockout, front points toward +X.
cube("Rickshaw_Chassis",(0,0,1.0),(3.0,1.45,.42),MAT_DARK)
cube("Rickshaw_Cabin",(0.0,0,2.0),(2.35,1.42,1.65),MAT_STRUCTURE)
cube("Rickshaw_Roof",(-.05,0,2.95),(2.6,1.55,.18),MAT_DARK)
cube("Rickshaw_Windscreen",(1.18,0,2.35),(.08,1.15,.82),MAT_GLASS)
cube("Rickshaw_Front_Nose",(1.45,0,1.55),(.55,1.2,.62),MAT_STRUCTURE)
wheel("Rickshaw_Front_Wheel",(1.35,0,.58),.42,.22)
wheel("Rickshaw_Rear_Wheel",(-.95,-.78,.58),.42,.22)
wheel("Rickshaw_Rear_Wheel",(-.95,.78,.58),.42,.22)
cube("Rickshaw_Seat",(-.25,0,1.55),(.9,1.0,.25),MAT_DARK)

# Traffic vehicle blockouts
def car(name, x, y, z=0, length=4.2, width=1.85, height=1.35):
    cube(name+"_Body",(x,y,z+height*.45),(length,width,height*.55),MAT_STRUCTURE)
    cube(name+"_Cabin",(x-.25,y,z+height*1.0),(length*.48,width*.86,height*.55),MAT_GLASS)
    for dx in (-length*.32,length*.32):
        for dy in (-width*.52,width*.52):
            wheel(name+"_Wheel",(x+dx,y+dy,z+.42),.4,.18)
car("Traffic_Car_Blockout",8,-12)
car("Traffic_Jeep_Blockout",-9,13,length=4.6,width=2.0,height=1.6)
# Bus
cube("Traffic_Bus_Body",(0,15,1.5),(8,2.5,2.8),MAT_STRUCTURE)
cube("Traffic_Bus_Window_Band",(0,15,2.15),(7.4,2.54,.8),MAT_GLASS)
for x in (-2.8,2.8):
    for y in (13.7,16.3): wheel("Traffic_Bus_Wheel",(x,y,.55),.52,.22)

# Sringeri temple architectural massing blockout
cube("Temple_Platform",(0,30,.35),(18,14,.7),MAT_DARK)
cube("Temple_Main_Mandapa",(0,31,2.0),(9,7,3.0),MAT_STRUCTURE)
cube("Temple_Sanctum",(0,35,3.0),(5.0,5.0,4.2),MAT_STRUCTURE)
for x in (-3.5,3.5):
    for y in (28.5,33.5):
        cyl("Temple_Pillar",(x,y,2.1),.22,3.4,MAT_DARK,12)
# Tiered shikhara / tower silhouette
for i in range(5):
    size=4.8-i*.72
    cube("Temple_Tower_Tier_%02d"%i,(0,35,5.0+i*.62),(size,size,.48),MAT_STRUCTURE)
cone("Temple_Tower_Cap",(0,35,8.4),1.25,.12,1.1,MAT_DARK,8)
# Entry gateway
cube("Temple_Gateway_Base",(0,22,1.7),(6,1.2,3.4),MAT_STRUCTURE)
for x in (-2.0,-1.0,0,1.0,2.0):
    cube("Temple_Gateway_Recess",(x,21.35,2.2),(.45,.12,1.4),MAT_DARK)

# Directional sun and camera for easy inspection
bpy.ops.object.light_add(type='SUN', location=(12,-18,25))
sun=bpy.context.object; sun.name="Greybox_Sun"; sun.data.energy=2.0
sun.rotation_euler=(math.radians(25),math.radians(-25),math.radians(-25))
bpy.ops.object.camera_add(location=(38,-48,42))
cam=bpy.context.object; cam.name="Greybox_Overview_Camera"
direction=Vector((0,10,0))-cam.location; cam.rotation_euler=direction.to_track_quat('-Z','Y').to_euler()
cam.data.lens=42
bpy.context.scene.camera=cam

# Organise the generated pack and set a useful viewport.
bpy.ops.object.select_all(action='SELECT')
bpy.context.view_layer.objects.active=bpy.context.selected_objects[0]
for obj in bpy.context.selected_objects:
    obj.select_set(False)
# Save editable source and export FBX for Unity.
out_blend=os.path.join(os.getcwd(),"NammaYatra_Greybox_Kit.blend")
out_fbx=os.path.join(os.getcwd(),"NammaYatra_Greybox_Kit.fbx")
bpy.ops.wm.save_as_mainfile(filepath=out_blend)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=out_fbx, use_selection=True, apply_unit_scale=True, bake_space_transform=False, object_types={'MESH','EMPTY','CAMERA','LIGHT'}, mesh_smooth_type='FACE', add_leaf_bones=False, path_mode='AUTO')
print("NAMMA_YATRA_BLENDER_EXPORT_OK", out_blend, out_fbx)
