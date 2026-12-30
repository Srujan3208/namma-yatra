import bpy
import math
import os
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


# ---------------------------------------------------------------------------
# Detailed driver cockpit: steering wheel, column, instrument cluster, pedals.
# Driver sits facing -Y; steering wheel plane faces the driver (normal along Y).
# ---------------------------------------------------------------------------
COCKPIT=mat("Interior | satin black cockpit polymer",(.025,.031,.034),.18,.42)
DIAL=mat("Instruments | deep smoked dial glass",(.006,.012,.016),.28,.18)
TICK=mat("Instruments | warm ivory markings",(.92,.88,.73),.05,.34)
NEEDLE=mat("Instruments | signal red needles",(.86,.035,.018),.12,.28)
RUBBER_GRIP=mat("Controls | textured steering grip",(.018,.021,.022),.0,.72)
PEDAL=mat("Controls | brushed aluminium pedal faces",(.32,.36,.37),.72,.3)
LED_GREEN=mat("Indicators | green telltale",(.025,.8,.12),.1,.2)
LED_AMBER=mat("Indicators | amber telltale",(1,.32,.015),.1,.2)

# Sculpted instrument binnacle with three analogue dials.
cube("Cockpit | instrument binnacle hood",(0,-.865,1.355),(.82,.31,.19),COCKPIT,.075,6)
cube("Cockpit | instrument fascia",(0,-.99,1.34),(.72,.035,.145),BLACK2,.035,5)
for idx,(x,r) in enumerate([(-.235,.052),(0,.066),(.235,.052)]):
    cylinder("Cockpit | gauge bezel %02d"%(idx+1),(x,-1.014,1.35),r,.022,CHROME,rotation=(math.pi/2,0,0),vertices=48)
    cylinder("Cockpit | gauge glass %02d"%(idx+1),(x,-1.03,1.35),r*.84,.009,DIAL,rotation=(math.pi/2,0,0),vertices=48)
    # radial graduations and fine needle geometry on the gauge face
    for tick in range(9):
        a=math.radians(-135+tick*33.75)
        p1=(x+math.sin(a)*r*.52,-1.037,1.35+math.cos(a)*r*.52)
        p2=(x+math.sin(a)*r*.72,-1.037,1.35+math.cos(a)*r*.72)
        beam("Cockpit | gauge graduation",p1,p2,.0025,TICK,6)
    beam("Cockpit | gauge needle",(x,-1.041,1.35),(x+r*.48,-1.041,1.35+r*.13),.0035,NEEDLE,8)
    uv_sphere("Cockpit | gauge pivot",(x,-1.044,1.35),(.009,.004,.009),CHROME,12,8)

# Steering column and authentic three-spoke steering wheel.
beam("Cockpit | steering column",(0,-.80,1.31),(0,-.48,1.51),.043,CHROME,20)
uv_sphere("Cockpit | steering column shroud",(0,-.48,1.51),(.095,.085,.10),COCKPIT)
wheel_torus=bpy.ops.mesh.primitive_torus_add(major_radius=.205,minor_radius=.025,
    major_segments=64,minor_segments=12,location=(0,-.43,1.54),rotation=(math.pi/2,0,0))
steer=bpy.context.object;steer.name="Cockpit | steering wheel padded rim";steer.data.materials.append(RUBBER_GRIP)
for poly in steer.data.polygons:poly.use_smooth=True
uv_sphere("Cockpit | steering horn hub",(0,-.455,1.54),(.065,.025,.065),BLACK2)
cylinder("Cockpit | horn centre badge",(0,-.482,1.54),.035,.012,YELLOW,rotation=(math.pi/2,0,0),vertices=32)
for i,angle in enumerate([0,120,240]):
    a=math.radians(angle)
    beam("Cockpit | steering wheel spoke %d"%(i+1),
         (0,-.45,1.54),
         (math.sin(a)*.185,-.45,1.54+math.cos(a)*.185),.012,CHROME,12)

# Column-mounted indicator and wiper stalks with end knobs.
for side,label in [(-1,"indicator"),(1,"wiper")]:
    beam("Cockpit | "+label+" stalk",(side*.035,-.51,1.49),(side*.17,-.55,1.43),.009,BLACK2,10)
    uv_sphere("Cockpit | "+label+" stalk knob",(side*.17,-.55,1.43),(.018,.018,.018),CHROME,12,8)

# Accelerator, service brake and clutch-style left foot plate in driver footwell.
cube("Cockpit | driver footwell",(0,-.34,.87),(.86,.55,.075),BLACK2,.035,4)
for idx,(x,z,w,h,label) in enumerate([(-.25,.94,.12,.20,"clutch footrest"),(0,.94,.12,.20,"service brake pedal"),(.25,.94,.12,.20,"accelerator pedal")]):
    pedal=cube("Cockpit | "+label,(x,-.48,z),(w,.045,h),PEDAL,.025,4)
    for k in range(4):
        cube("Cockpit | pedal anti-slip rib",(x,-.507,z-h*.32+k*h*.21),(w*.78,.012,.012),BLACK,.004,2)
beam("Cockpit | pedal linkage brake",(0,-.27,.91),(0,-.39,.98),.012,CHROME,8)
beam("Cockpit | pedal linkage throttle",(.25,-.27,.91),(.25,-.39,.98),.012,CHROME,8)

# Gear selector, handbrake and tactile switch bank.
beam("Cockpit | gear selector shaft",(.37,-.42,.92),(.37,-.62,1.10),.018,CHROME,10)
uv_sphere("Cockpit | gear selector knob",(.37,-.62,1.10),(.045,.045,.045),BLACK2,20,12)
beam("Cockpit | handbrake lever",(-.34,-.28,.91),(-.34,-.48,1.12),.018,CHROME,10)
uv_sphere("Cockpit | handbrake grip",(-.34,-.48,1.12),(.025,.055,.025),RUBBER_GRIP,16,10)
for i,(x,material) in enumerate([(-.22,LED_GREEN),(0,LED_AMBER),(.22,LED_GREEN)]):
    uv_sphere("Cockpit | warning telltale %02d"%(i+1),(x,-1.02,1.245),(.014,.008,.014),material,12,8)

# Body finishing: layered wheel-arch lips, door seams, window seals and protective trim.
for side in (-1,1):
    for y in (-.82,.78):
        # Arch lip sits above the independent Unity wheel collider visual.
        beam("Body | wheel arch front lip",(side*.70,y-.25,.67),(side*.70,y+.25,.67),.025,BLACK2,12)
    beam("Body | side waist chrome pinstripe",(side*.755,-.98,1.115),(side*.755,.98,1.115),.009,CHROME,8)
    cube("Body | lower door seam",(side*.752,.42,.91),(.012,.012,.30),GLASS_EDGE,.004,2)
    cube("Body | side reflector",(side*.77,.98,.88),(.018,.11,.045),LAMP_AMBER,.012,3)
    cube("Body | rear quarter protective trim",(side*.76,1.03,.72),(.045,.25,.07),BLACK2,.02,3)

# Front grille, ventilation perforations, wiper arms and cabin interior finishing.
cube("Front | lower ventilation grille",(0,-1.31,.78),(.48,.025,.105),BLACK2,.018,3)
for i in range(9):
    x=-.20+i*.05
    cube("Front | grille vertical slot",(x,-1.328,.78),(.009,.008,.075),CHROME,.003,2)
for side in (-1,1):
    beam("Cabin | windshield wiper arm",(side*.20,-1.096,1.30),(side*.38,-1.096,1.30),.008,BLACK2,8)
# Upholstery piping and stitched seat divisions.
for side in (-1,1):
    beam("Interior | seat piping",(side*.49,.38,1.13),(side*.49,.79,1.13),.009,CHROME,8)
for i in range(5):
    cube("Interior | seat stitch",(0,.42+i*.075,1.119),(.78,.006,.004),BLACK2,.002,2)

# Physically based colour response: warm yellow enamel, graphite clearcoat,
# rubber roughness, neutral glass, satin alloy and restrained warm highlights.
for material in bpy.data.materials:
    if not material.use_nodes: continue
    bs=material.node_tree.nodes.get("Principled BSDF")
    if not bs: continue
    if "Bodywork | deep graphite" in material.name:
        bs.inputs["Coat Weight"].default_value=.32
        bs.inputs["Coat Roughness"].default_value=.22
    if "Livery | rich commercial" in material.name:
        bs.inputs["Coat Weight"].default_value=.24
        bs.inputs["Coat Roughness"].default_value=.2
    if "Glazing | dark smoked" in material.name:
        bs.inputs["IOR"].default_value=1.47
        bs.inputs["Transmission Weight"].default_value=.08
    if "Tyres | black rubber" in material.name:
        bs.inputs["Roughness"].default_value=.88

# Save an editable native Blender master and configure a clean studio preview.
scene=bpy.context.scene
scene.render.engine="CYCLES"
scene.cycles.device="CPU"
scene.cycles.samples=16
scene.render.resolution_x=1600
scene.render.resolution_y=1200
scene.render.resolution_percentage=100
scene.render.image_settings.file_format="PNG"
scene.view_settings.view_transform="AgX"
scene.view_settings.look="AgX - Medium High Contrast"
scene.view_settings.exposure=0.0
scene.view_settings.gamma=1.0
scene.world.color=(.18,.18,.18)
bpy.ops.object.light_add(type="AREA",location=(4,-5,5))
key=bpy.context.object;key.name="Studio | large softbox key";key.data.energy=850;key.data.shape="DISK";key.data.size=5
key.rotation_euler=(math.radians(25),0,math.radians(25))
bpy.ops.object.light_add(type="AREA",location=(-4,1,3.5))
fill=bpy.context.object;fill.name="Studio | cool soft fill";fill.data.energy=500;fill.data.size=4
fill.rotation_euler=(math.radians(20),0,math.radians(-125))
bpy.ops.object.light_add(type="AREA",location=(1,4,4))
rim=bpy.context.object;rim.name="Studio | warm rim";rim.data.energy=700;rim.data.size=3
rim.rotation_euler=(math.radians(35),0,math.radians(165))
bpy.ops.object.camera_add(location=(4.8,-6.8,3.7))
studio=bpy.context.object;studio.name="Studio | rickshaw three-quarter hero camera";studio.data.lens=52
studio.rotation_euler=(Vector((0,0,1.15))-studio.location).to_track_quat("-Z","Y").to_euler()
scene.camera=studio
scene.render.filepath=os.path.abspath("NammaYatra_Rickshaw_Studio.png")
bpy.ops.render.render(write_still=True)
print("NAMMA_YATRA_RICKSHAW_STUDIO_RENDER_OK")

# Convert remaining modifiers to stable meshes and export all authored parts.
bpy.ops.object.select_all(action="SELECT")
for o in bpy.context.selected_objects:
    if o.type=="MESH":
        bpy.context.view_layer.objects.active=o
        for mod in list(o.modifiers):
            try:bpy.ops.object.modifier_apply(modifier=mod.name)
            except Exception:pass
bpy.ops.wm.save_as_mainfile(filepath="NammaYatra_Rickshaw_Body.blend")
bpy.ops.object.select_all(action="SELECT")
bpy.ops.wm.obj_export(filepath="NammaYatra_Rickshaw_Body.obj",export_selected_objects=True,
    export_materials=True,export_uv=True,export_normals=True,
    forward_axis="NEGATIVE_Z",up_axis="Y")
print("NAMMA_YATRA_RICKSHAW_PRODUCTION_BODY_EXPORT_OK")
