import bpy
import math
from mathutils import Vector

# Namma Yatra - production Indian auto-rickshaw exterior.
# Blender Z-up, front points toward -Y, rear passenger opening toward +Y.
# Physics wheels and suspension remain Unity-owned; this file authors the visible body.

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)

def mat(name, color, metallic=0.0, roughness=0.48):
    m=bpy.data.materials.new(name)
    m.diffuse_color=(*color,1)
    m.use_nodes=True
    bs=m.node_tree.nodes.get("Principled BSDF")
    bs.inputs["Base Color"].default_value=(*color,1)
    bs.inputs["Metallic"].default_value=metallic
    bs.inputs["Roughness"].default_value=roughness
    return m

BLACK=mat("Bodywork | deep graphite black enamel",(0.018,0.024,0.028),.48,.29)
BLACK2=mat("Bodywork | textured charcoal polymer",(0.035,0.041,0.044),.12,.58)
YELLOW=mat("Livery | rich commercial auto yellow",(1.0,.57,.012),.28,.27)
GLASS=mat("Glazing | dark smoked safety glass",(.055,.105,.125),.22,.16)
GLASS_EDGE=mat("Glazing | rubber seal",(.008,.012,.014),.02,.7)
RUBBER=mat("Tyres | black rubber",(.012,.014,.016),.0,.82)
CHROME=mat("Trim | satin stainless steel",(.48,.53,.55),.82,.23)
LAMP_RED=mat("Lighting | ruby red lens",(.72,.012,.008),.08,.2)
LAMP_AMBER=mat("Lighting | amber lens",(1.0,.27,.012),.08,.22)
LAMP_WHITE=mat("Lighting | clear headlamp lens",(.92,.94,.88),.05,.18)
PLATE=mat("Plate | warm ivory enamel",(.92,.89,.76),.04,.42)
SEAT=mat("Interior | black vinyl",(.035,.032,.028),.0,.78)
DECAL=mat("Decal | warm white lettering",(.94,.92,.82),.0,.42)

def cube(name,loc,dims,material,bevel=.04,segments=4):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc)
    o=bpy.context.object; o.name=name; o.dimensions=dims
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    o.data.materials.append(material)
    if bevel:
        b=o.modifiers.new("Soft manufactured radius","BEVEL")
        b.width=bevel; b.segments=segments
        o.modifiers.new("Weighted corner normals","WEIGHTED_NORMAL")
    return o

def uv_sphere(name,loc,scale,material,segments=32,rings=16):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments,ring_count=rings,location=loc)
    o=bpy.context.object; o.name=name; o.scale=scale
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    o.data.materials.append(material)
    for p in o.data.polygons:p.use_smooth=True
    return o

def cylinder(name,loc,radius,depth,material,rotation=(math.pi/2,0,0),vertices=32):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices,radius=radius,depth=depth,location=loc,rotation=rotation)
    o=bpy.context.object; o.name=name; o.data.materials.append(material)
    for p in o.data.polygons:p.use_smooth=True
    return o

def beam(name,a,b,radius,material,vertices=12):
    a,b=Vector(a),Vector(b); d=b-a
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices,radius=radius,depth=d.length,location=(a+b)/2)
    o=bpy.context.object; o.name=name; o.rotation_mode="QUATERNION"
    o.rotation_quaternion=d.to_track_quat("Z","Y"); o.data.materials.append(material)
    for p in o.data.polygons:p.use_smooth=True
    return o

def text_mesh(name,body,loc,size,material,rotation=(math.pi/2,0,0),extrude=.001):
    cu=bpy.data.curves.new(name,"FONT"); cu.body=body; cu.size=size
    cu.extrude=extrude; cu.bevel_depth=.0005; cu.align_x="CENTER"; cu.align_y="CENTER"
    o=bpy.data.objects.new(name,cu); bpy.context.collection.objects.link(o)
    o.location=loc; o.rotation_euler=(-math.pi/2,0,0); o.scale.y=-1; o.data.materials.append(material)
    bpy.context.view_layer.objects.active=o; o.select_set(True)
    bpy.ops.object.convert(target="MESH"); o.select_set(False)
    return o

# Main lower shell: a broad, softly rounded commercial three-wheeler tub.
cube("Chassis | lower monocoque", (0,0,.70), (1.48,2.52,.48), BLACK,.19,8)
cube("Body | front apron", (0,-1.205,.94), (1.36,.12,.40), BLACK,.09,6)
cube("Body | front yellow fascia", (0,-1.272,.91), (1.22,.035,.14), YELLOW,.035,4)
cube("Body | rear lower fascia", (0,1.245,.83), (1.39,.10,.38), BLACK2,.055,5)

# Full-width yellow belt wraps the waist and follows the rounded corners.
cube("Livery | rear waist band", (0,1.302,1.015), (1.40,.035,.17), YELLOW,.025,4)
cube("Livery | front waist band", (0,-1.282,1.015), (1.36,.035,.17), YELLOW,.025,4)
for side in (-1,1):
    cube("Livery | side yellow waist band", (side*.748,0,1.015), (.035,2.30,.17), YELLOW,.025,4)
    cube("Body | side lower quarter panel", (side*.715,.02,1.18), (.07,2.05,.43), BLACK,.055,5)

# Cabin side walls and framed windows. Front is -Y, rear is +Y.
for side in (-1,1):
    cube("Cabin | side pillar front", (side*.70,-.89,1.62), (.10,.13,.91), BLACK,.045,4)
    cube("Cabin | side pillar centre", (side*.70,.02,1.63), (.09,.12,.91), BLACK,.04,4)
    cube("Cabin | side pillar rear", (side*.70,.91,1.62), (.10,.14,.91), BLACK,.045,4)
    cube("Cabin | side glass", (side*.704,.00,1.68), (.022,1.62,.66), GLASS,.035,5)
    cube("Cabin | side window lower seal", (side*.716,.00,1.315), (.035,1.72,.045), GLASS_EDGE,.018,3)
    cube("Cabin | side window upper seal", (side*.716,.00,2.035), (.035,1.72,.045), GLASS_EDGE,.018,3)

# Front windshield and broad curved-look roof with a deep rounded perimeter.
cube("Cabin | windscreen rubber surround", (0,-1.015,1.66), (1.35,.10,.88), GLASS_EDGE,.10,6)
cube("Cabin | panoramic front windshield", (0,-1.072,1.67), (1.20,.025,.70), GLASS,.085,6)
cube("Cabin | roof canopy", (0,-.015,2.145), (1.68,2.25,.20), BLACK,.18,8)
for side in (-1,1):
    beam("Trim | polished roof gutter", (side*.78,-1.03,2.12),(side*.78,1.03,2.12),.018,CHROME)
    cube("Cabin | roof drip edge", (side*.80,-.01,2.075), (.035,2.08,.055), BLACK2,.02,3)

# Rear window: wide dark glass in a thick, rounded surround like the reference.
cube("Cabin | rear window outer seal", (0,1.095,1.72), (1.18,.11,.72), GLASS_EDGE,.105,7)
cube("Cabin | rear smoked window", (0,1.155,1.73), (1.02,.025,.55), GLASS,.075,6)
cube("Cabin | rear window lower rail", (0,1.17,1.405), (1.15,.055,.065), CHROME,.025,3)

# Rear engine cover and characteristic horizontal cooling louvers.
cube("Rear | engine access cover", (0,1.315,1.12), (1.22,.055,.43), BLACK2,.055,5)
for i in range(5):
    z=1.00+i*.062
    cube("Rear | cooling louvre %02d"%(i+1), (0,1.352,z), (.91,.025,.018), BLACK,.008,2)
for side in (-1,1):
    cube("Rear | vertical tail lamp housing", (side*.59,1.345,.91), (.17,.075,.36), BLACK,.035,4)
    cube("Rear | red tail lamp upper lens", (side*.59,1.388,1.005), (.115,.018,.12), LAMP_RED,.025,4)
    cube("Rear | amber tail lamp centre lens", (side*.59,1.389,.90), (.115,.018,.075), LAMP_AMBER,.018,3)
    cube("Rear | red tail lamp lower lens", (side*.59,1.389,.815), (.115,.018,.065), LAMP_RED,.016,3)
    cube("Rear | lamp reflector", (side*.59,1.39,.73), (.115,.018,.035), CHROME,.01,2)

# Rear yellow bumper trim and registration panel.
cube("Rear | yellow bumper belt", (0,1.365,.675), (1.40,.07,.105), YELLOW,.035,4)
cube("Rear | black bumper", (0,1.39,.535), (1.48,.12,.12), BLACK,.045,4)
cube("Rear | number plate surround", (0,1.455,.735), (.54,.025,.145), BLACK,.018,3)
cube("Rear | ivory registration plate", (0,1.472,.735), (.47,.012,.105), PLATE,.012,3)
text_mesh("Rear | Namma Yatra registration", "KA 20 AY 4208",(0,1.482,.735),.064,BLACK,rotation=(math.pi/2,0,0),extrude=.0005)

# Front headlamp cluster, indicators and front protective bumper.
cube("Front | headlamp cowl", (0,-1.305,1.18), (.62,.10,.25), BLACK,.09,6)
for side in (-1,1):
    cylinder("Front | round headlamp bezel",(side*.43,-1.335,1.17),.105,.045,CHROME)
    cylinder("Front | headlamp lens",(side*.43,-1.365,1.17),.078,.018,LAMP_WHITE)
    cube("Front | amber indicator",(side*.62,-1.33,.99),(.13,.04,.075),LAMP_AMBER,.025,3)
beam("Front | tubular bumper",(-.72,-1.34,.56),(.72,-1.34,.56),.035,CHROME)

# Mirrors and mirror arms, with realistic small housings.
for side in (-1,1):
    beam("Mirror | support arm",(side*.62,-.91,1.80),(side*.91,-.91,2.02),.018,CHROME)
    uv_sphere("Mirror | black housing",(side*.94,-.91,2.04),(.115,.065,.085),BLACK)
    cube("Mirror | reflective glass",(side*.94,-.974,2.04),(.145,.012,.075),GLASS,.025,3)

# Interior visible through the front and side glazing.
cube("Interior | dashboard", (0,-.80,1.23), (1.16,.32,.15), BLACK2,.055,4)
cube("Interior | driver seat base", (0,-.35,1.02), (.58,.52,.18), SEAT,.075,4)
cube("Interior | driver seat back", (0,-.08,1.32), (.58,.16,.58), SEAT,.075,4)
cube("Interior | passenger bench", (0,.58,1.02), (1.08,.48,.19), SEAT,.075,4)
cube("Interior | floor", (0,.18,.82), (1.22,1.55,.07), BLACK2,.035,3)

# Subtle white rear branding and a simple temple line-art mark.
text_mesh("Brand | Namma Yatra rear script","Namma Yatra",(0,1.49,1.245),.105,DECAL,extrude=.0007)
# Temple outline graphic: stepped plinth, sanctum and tiered vimana made from fine raised strokes.
y=1.485
for z,w in [(1.105,.56),(1.125,.48),(1.145,.38)]:
    cube("Brand | temple plinth",(0,y,z),(w,.008,.012),DECAL,.003,2)
cube("Brand | temple sanctum",(0,y,1.185),(.22,.008,.07),DECAL,.004,2)
for i in range(4):
    w=.20-i*.035; z=1.23+i*.035
    cube("Brand | temple vimana tier",(0,y,z),(w,.008,.018),DECAL,.004,2)
uv_sphere("Brand | temple kalasha",(0,y,1.31),(.018,.008,.025),DECAL,12,8)
for side in (-1,1):
    cube("Brand | temple side shrine",(side*.22,y,1.18),(.10,.008,.045),DECAL,.004,2)

# Side access handles, step plates and stainless trim.
for side in (-1,1):
    beam("Trim | side step rail",(side*.76,-.05,.56),(side*.76,.75,.56),.035,CHROME)
    cube("Trim | door handle",(side*.755,.35,1.34),(.025,.13,.035),CHROME,.012,3)
    cube("Trim | lower sill",(side*.75,-.72,.78),(.035,.38,.08),BLACK2,.025,3)

# Convert remaining modifiers to stable meshes and export all authored parts.
bpy.ops.object.select_all(action="SELECT")
for o in bpy.context.selected_objects:
    if o.type=="MESH":
        bpy.context.view_layer.objects.active=o
        for mod in list(o.modifiers):
            try:bpy.ops.object.modifier_apply(modifier=mod.name)
            except Exception:pass
bpy.ops.wm.obj_export(filepath="NammaYatra_Rickshaw_Body.obj",export_selected_objects=True,
    export_materials=True,export_uv=True,export_normals=True,
    forward_axis="NEGATIVE_Z",up_axis="Y")
print("NAMMA_YATRA_RICKSHAW_PRODUCTION_BODY_EXPORT_OK")
