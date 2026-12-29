import bpy
import math
from mathutils import Vector

# Namma Yatra production rickshaw body shell.
# Blender coordinates: Z up, front points along -Y (Unity FBX forward becomes +Z).
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)

def material(name, color, metallic=0.0, roughness=0.55, transmission=0.0):
    m=bpy.data.materials.new(name)
    m.diffuse_color=(*color,1.0)
    m.use_nodes=True
    bs=m.node_tree.nodes.get("Principled BSDF")
    bs.inputs["Base Color"].default_value=(*color,1.0)
    bs.inputs["Metallic"].default_value=metallic
    bs.inputs["Roughness"].default_value=roughness
    if "Transmission" in bs.inputs: bs.inputs["Transmission"].default_value=transmission
    return m

BLACK=material("Auto | satin black painted metal",(0.018,0.026,0.03),.48,.28)
YELLOW=material("Auto | safety yellow enamel",(1.0,.57,.012),.32,.3)
GLASS=material("Auto | smoked laminated glass",(.045,.12,.16),.22,.12,.18)
RUBBER=material("Auto | textured rubber",(.012,.014,.016),.02,.82)
CHROME=material("Auto | brushed stainless steel",(.48,.54,.56),.82,.23)
LAMP=material("Auto | warm headlamp lens",(.95,.82,.52),.1,.16)
RED=material("Auto | rear lamp red",(.62,.012,.009),.12,.2)
WHITE=material("Auto | registration plate",(.92,.91,.82),.05,.42)

def bevel_cube(name, loc, dims, mat, bevel=.06, segments=3):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o=bpy.context.object; o.name=name; o.dimensions=dims
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    o.data.materials.append(mat)
    if bevel:
        mod=o.modifiers.new("Manufactured radiused edges","BEVEL")
        mod.width=bevel; mod.segments=segments
        mod.profile=.5
        o.modifiers.new("Weighted corner normals","WEIGHTED_NORMAL")
    return o

def cylinder(name, loc, radius, depth, mat, vertices=48, rotation=(math.pi/2,0,0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices,radius=radius,depth=depth,location=loc,rotation=rotation)
    o=bpy.context.object; o.name=name; o.data.materials.append(mat)
    for p in o.data.polygons: p.use_smooth=True
    return o

# Rounded lower body, cabin side shells and the characteristic curved roof.
bevel_cube("Body | lower black chassis",(0,0,.72),(1.48,2.48,.54),BLACK,.18,5)
bevel_cube("Body | yellow waist belt",(0,-.01,.98),(1.505,2.35,.20),YELLOW,.065,4)
bevel_cube("Body | rear cabin panel",(0,.96,1.43),(1.38,.12,.92),BLACK,.08,4)
for x in (-.69,.69):
    bevel_cube("Body | side lower panel",(x,.12,1.12),(.10,1.72,.40),BLACK,.045,3)
    bevel_cube("Body | side window frame",(x,.08,1.67),(.085,1.70,.73),BLACK,.06,4)
    bevel_cube("Body | side smoked glass",(x*1.005,.08,1.69),(.025,1.48,.54),GLASS,.025,3)
    # side yellow belt remains visible across the body
    bevel_cube("Body | side yellow livery",(x*1.02,.06,.99),(.035,1.95,.16),YELLOW,.025,3)

# Windscreen, front fascia and canopy roof.
bevel_cube("Cabin | front windscreen",(0,-1.02,1.63),(1.18,.055,.74),GLASS,.055,4)
bevel_cube("Cabin | left windscreen pillar",(-.64,-1.0,1.63),(.105,.13,.86),BLACK,.045,3)
bevel_cube("Cabin | right windscreen pillar",(.64,-1.0,1.63),(.105,.13,.86),BLACK,.045,3)
bevel_cube("Cabin | roof canopy",(0,-.02,2.12),(1.68,2.18,.18),BLACK,.15,6)
bevel_cube("Cabin | front yellow apron",(0,-1.19,.98),(1.18,.12,.28),YELLOW,.07,4)
bevel_cube("Cabin | rear yellow band",(0,1.035,.99),(1.34,.06,.16),YELLOW,.035,3)

# Driver compartment and passenger bench visible through the glass.
bevel_cube("Interior | dashboard",(0,-.83,1.17),(1.14,.32,.16),BLACK,.06,3)
bevel_cube("Interior | driver seat",(0,-.30,1.06),(.62,.55,.22),material("Seat | charcoal vinyl",(.035,.032,.028),0,.78),.09,4)
bevel_cube("Interior | passenger bench",(0,.55,1.08),(1.08,.48,.20),material("Seat | passenger vinyl",(.045,.04,.035),0,.8),.09,4)

# Headlamps, indicators, mirrors, grab rails and rear lights.
for x in (-.48,.48):
    cylinder("Lighting | headlamp bezel",(x,-1.255,1.13),.115,.055,CHROME,48)
    cylinder("Lighting | headlamp lens",(x,-1.29,1.13),.085,.018,LAMP,48)
    bevel_cube("Lighting | amber front indicator",(x*1.28,-1.255,.91),(.13,.045,.075),YELLOW,.025,3)
    bevel_cube("Lighting | red rear tail lamp",(x*1.22,1.04,.78),(.14,.05,.20),RED,.035,3)
    # Mirror stems and housings
    cylinder("Mirror | stalk",(x*1.42,-.82,1.83),.018,.42,CHROME,16,(0,0,0))
    bevel_cube("Mirror | housing",(x*1.55,-.86,2.02),(.20,.10,.13),BLACK,.05,4)
    bevel_cube("Mirror | glass",(x*1.55,-.918,2.02),(.15,.012,.085),GLASS,.025,3)

# Stainless bumpers and grab rails.
for y in (-1.25,1.20):
    cylinder("Trim | tubular bumper",(0,y,.55),.035,1.55,CHROME,24,(0,math.pi/2,0))
for x in (-.76,.76):
    cylinder("Trim | side step",(x,.25,.50),.035,1.05,CHROME,20,(math.pi/2,0,0))

# Number plate (intentionally generic, not a real registration).
bevel_cube("Plate | rear number plate",(0,1.105,.64),(.48,.025,.13),WHITE,.018,2)
bevel_cube("Plate | front number plate",(0,-1.275,.72),(.42,.025,.12),WHITE,.018,2)

# Smooth, curved-looking roof rain gutter and rear window surround.
for x in (-.72,.72):
    cylinder("Trim | roof gutter",(x,-.02,2.08),.025,2.15,CHROME,16,(math.pi/2,0,0))

# Keep export selection limited to the body shell; physics wheels stay Unity-controlled.
bpy.ops.object.select_all(action="SELECT")
for o in bpy.context.selected_objects: o.select_set(True)
bpy.context.view_layer.objects.active=bpy.context.selected_objects[0]
bpy.ops.export_scene.fbx(filepath="NammaYatra_Rickshaw_Body.fbx",use_selection=True,
    apply_unit_scale=True,bake_space_transform=False,axis_forward="-Z",axis_up="Y",
    object_types={"MESH"},mesh_smooth_type="FACE",add_leaf_bones=False,path_mode="AUTO")
print("NAMMA_YATRA_RICKSHAW_BODY_EXPORT_OK")
