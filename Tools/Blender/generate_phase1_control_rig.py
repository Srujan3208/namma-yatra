import bpy, math, os
from mathutils import Vector

OUT=os.getcwd()
bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete(use_global=False)
scene=bpy.context.scene; scene.unit_settings.system="METRIC"
scene.render.engine="BLENDER_EEVEE"; scene.render.resolution_x=1600; scene.render.resolution_y=1100; scene.render.resolution_percentage=100
scene.view_settings.view_transform="AgX"; scene.view_settings.look="AgX - Medium High Contrast"
def mat(n,c,metal=0,rough=.5):
 m=bpy.data.materials.new(n); m.diffuse_color=(*c,1); m.use_nodes=True; b=m.node_tree.nodes.get("Principled BSDF"); b.inputs["Base Color"].default_value=(*c,1); b.inputs["Metallic"].default_value=metal; b.inputs["Roughness"].default_value=rough; return m
black=mat("PBR | graphite polymer",(.018,.023,.026),.2,.34); rubber=mat("PBR | tyre and grip rubber",(.008,.01,.012),0,.84); steel=mat("PBR | brushed stainless",(.42,.47,.49),.78,.26); yellow=mat("PBR | Namma Yatra yellow",(.98,.48,.008),.25,.28); glass=mat("PBR | smoked mirror glass",(.025,.055,.065),.2,.18); white=mat("PBR | warm white",(.9,.88,.8),.05,.4); red=mat("PBR | warning red",(.75,.012,.008),.1,.25); green=mat("PBR | indicator green",(.02,.65,.08),.1,.25); screen=mat("PBR | instrument glass",(.003,.012,.014),.1,.16)
def cube(n,loc,dim,m,bev=.02):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc); o=bpy.context.object; o.name=n; o.dimensions=dim; bpy.ops.object.transform_apply(location=False,rotation=False,scale=True); o.data.materials.append(m)
 if bev: q=o.modifiers.new("Manufactured edge radii","BEVEL"); q.width=bev; q.segments=3; o.modifiers.new("Weighted normals","WEIGHTED_NORMAL")
 return o
def beam(n,a,b,r,m):
 a=Vector(a); b=Vector(b); d=b-a; bpy.ops.mesh.primitive_cylinder_add(vertices=24,radius=r,depth=d.length,location=(a+b)*.5); o=bpy.context.object; o.name=n; o.rotation_mode="QUATERNION"; o.rotation_quaternion=d.to_track_quat("Z","Y"); o.data.materials.append(m); return o
def text(s,loc,size=.08,m=white):
 c=bpy.data.curves.new("Text "+s,"FONT"); c.body=s; c.size=size; o=bpy.data.objects.new("Label | "+s,c); bpy.context.collection.objects.link(o); o.location=loc; o.rotation_euler=(math.pi/2,0,0); o.data.materials.append(m); return o
# Three tyre assemblies. Each has a dedicated axle-centred pivot for Unity steering/spin.
for i,(x,y,steer) in enumerate([(0,-1.02,True),(-.69,.70,False),(.69,.70,False)]):
 p=bpy.data.objects.new("RIG | "+("Front steer + spin" if steer else "Rear wheel "+str(i)+" spin"),None); bpy.context.collection.objects.link(p); p.location=(x,y,.42); p.empty_display_type="CIRCLE"; p.empty_display_size=.22
 bpy.ops.mesh.primitive_torus_add(major_radius=.315,minor_radius=.105,major_segments=64,minor_segments=16,location=(x,y,.42),rotation=(math.pi/2,0,0)); t=bpy.context.object; t.name="Wheel "+str(i)+" | tyre carcass"; t.data.materials.append(rubber); t.parent=p; t.location=(0,0,0)
 bpy.ops.mesh.primitive_cylinder_add(vertices=48,radius=.205,depth=.12,location=(x,y-.08,.42),rotation=(math.pi/2,0,0)); h=bpy.context.object; h.name="Wheel "+str(i)+" | alloy hub"; h.data.materials.append(steel); h.parent=p; h.location=(0,-.08,0)
 for k in range(24):
  a=2*math.pi*k/24; xx=math.sin(a)*.414; zz=math.cos(a)*.414
  q=cube("Wheel "+str(i)+" | tread "+str(k+1),(x+xx,y,.42+zz),(.052,.16,.032),rubber,.006); q.parent=p; q.location=(xx,0,zz); q.rotation_euler[1]=a
# Cockpit dashboard, binnacle, steering pivot and rim.
cube("Cockpit | dashboard shell",(0,0,1.15),(1.55,.38,.32),black,.09); cube("Cockpit | instrument binnacle",(0,-.02,1.38),(.94,.32,.22),black,.07); cube("Cockpit | cluster glass",(0,-.205,1.39),(.78,.025,.14),screen,.02)
for i,(x,r) in enumerate([(-.25,.052),(0,.064),(.25,.052)]):
 bpy.ops.mesh.primitive_cylinder_add(vertices=48,radius=r,depth=.025,location=(x,-.228,1.39),rotation=(math.pi/2,0,0)); o=bpy.context.object; o.name="Cockpit | gauge bezel "+str(i); o.data.materials.append(steel)
 beam("Cockpit | red needle "+str(i),(x,-.25,1.39),(x+r*.48,-.25,1.39+r*.12),.003,red)
sp=bpy.data.objects.new("RIG | Steering column pivot",None); bpy.context.collection.objects.link(sp); sp.location=(0,-.42,1.44); sp.empty_display_type="CIRCLE"; sp.empty_display_size=.16
bpy.ops.mesh.primitive_torus_add(major_radius=.265,minor_radius=.032,major_segments=64,minor_segments=16,location=(0,-.42,1.44),rotation=(math.pi/2,0,0)); o=bpy.context.object; o.name="Cockpit | steering rim"; o.data.materials.append(rubber); o.parent=sp; o.location=(0,0,0)
def parent_keep_world(obj,parent):
 world=obj.matrix_world.copy()
 obj.parent=parent
 obj.matrix_world=world
 return obj
for i,a in enumerate([0,2*math.pi/3,4*math.pi/3]):
 parent_keep_world(beam("Cockpit | steering spoke "+str(i),(0,-.42,1.44),(math.sin(a)*.24,-.42,1.44+math.cos(a)*.24),.018,steel),sp)
beam("Cockpit | steering column",(0,-.08,1.15),(0,-.37,1.39),.055,steel)
# Separate articulated service-brake and accelerator pedal pivots.
cube("Cockpit | footwell",(0,-.10,.78),(1.05,.70,.09),black,.025)
for x,n in [(-.24,"Service brake"),(.24,"Accelerator")]:
 p=bpy.data.objects.new("RIG | "+n+" hinge pivot",None); bpy.context.collection.objects.link(p); p.location=(x,-.34,.84); p.empty_display_type="PLAIN_AXES"; p.empty_display_size=.1
 q=cube("Cockpit | "+n+" pedal",(x,-.42,.88),(.17,.055,.25),steel,.02); q.parent=p; q.location=(0,-.08,.04)
 for j in range(4):
  grip=cube("Cockpit | "+n+" grip "+str(j),(x,-.455,.80+j*.045),(.13,.012,.012),black,.003)
  parent_keep_world(grip,p)
beam("Cockpit | handbrake lever",(-.12,.18,1.02),(-.12,-.02,1.24),.025,steel); cube("Cockpit | handbrake grip",(-.12,-.02,1.24),(.09,.13,.065),rubber,.025)
beam("Cockpit | gear shaft",(.13,.24,1.02),(.13,.08,1.28),.022,steel); bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=12,radius=.07,location=(.13,.08,1.28)); bpy.context.object.name="Cockpit | gear knob"; bpy.context.object.data.materials.append(black); text("D N R",(.13,-.01,1.31),.045)
for i,(x,m) in enumerate([(-.48,green),(-.34,red),(.34,yellow),(.48,green)]): cube("Cockpit | rocker switch "+str(i),(x,-.215,1.15),(.09,.035,.055),m,.01)
# Exterior mirrors, stalks and reflective faces.
for side in (-1,1):
 beam("Exterior | mirror arm",(side*.72,-.70,1.75),(side*.98,-.84,1.95),.018,steel)
 bpy.ops.mesh.primitive_uv_sphere_add(segments=32,ring_count=16,radius=1,location=(side, -.86,1.97)); o=bpy.context.object; o.name="Exterior | mirror shell"; o.scale=(.13,.07,.09); o.data.materials.append(black)
 cube("Exterior | mirror glass",(side,-.927,1.97),(.18,.012,.11),glass,.025)
# Separate landscape HUD layout mockup: no controls are allowed to overlap.
cube("HUD MOCKUP | backing",(3.1,0,1.25),(3.4,.10,1.95),black,.10); cube("HUD MOCKUP | gameplay viewport",(3.1,-.065,1.30),(3.2,.018,1.65),screen,.02)
cube("HUD | route progress top",(3.1,-.09,2.06),(2.55,.02,.20),black,.07); text("SOMESHWARA  >  AGUMBE  >  SRINGERI",(3.1,-.11,2.03),.07)
for x,n,z in [(1.78,"CAMERA",1.62),(1.78,"HORN",1.28)]: cube("HUD | "+n,(x,-.11,z),(.28,.035,.28),steel,.12); text(n,(x,-.14,z-.02),.045,black)
cube("HUD | steering touch zone",(2.12,-.11,.72),(.62,.035,.62),steel,.22); text("STEER",(2.12,-.14,.70),.07,black)
for x,n in [(4.10,"BRAKE"),(4.53,"ACCEL")]: cube("HUD | "+n,(x,-.11,.70),(.34,.045,.65),steel,.05); text(n,(x,-.15,.68),.055,black)
cube("HUD | speed capsule",(3.12,-.11,.52),(.92,.04,.28),black,.1); text("000 km/h",(3.12,-.14,.50),.1)
cube("HUD | pause action",(4.47,-.11,2.02),(.26,.04,.26),yellow,.12); text("II",(4.47,-.14,2.0),.1,black)
scene["asset_scope"]="Phase 1 wheel pivot rig, cockpit control hardware, mirrors and landscape HUD layout mockup"
scene["animation_principles"]="Solid drawing, staging, arcs, slow-in/slow-out, timing, follow-through, secondary action, appeal, anticipation, pose-to-pose; restrained tyre/suspension squash only"
scene["unity_axes_note"]="Blender Z-up. Wheel pivots are axle-centred; Unity axis conversion must be validated at import."
bpy.ops.object.light_add(type="AREA",location=(1,-4,5)); key=bpy.context.object; key.data.energy=1800; key.data.shape="DISK"; key.data.size=5
bpy.ops.object.light_add(type="AREA",location=(-4,1,3)); fill=bpy.context.object; fill.data.energy=900; fill.data.size=4
bpy.ops.object.camera_add(location=(6,-8,5)); cam=bpy.context.object; cam.data.lens=48; cam.rotation_euler=(Vector((1.5,0,1.05))-cam.location).to_track_quat("-Z","Y").to_euler(); scene.camera=cam
scene.render.filepath=os.path.join(OUT,"NammaYatra_Phase1_ControlRig_Review.png")
bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,"NammaYatra_Phase1_ControlRig.blend"))
bpy.ops.object.select_all(action="DESELECT")
for obj in scene.objects:
    if obj.type in {"MESH", "EMPTY"}:
        obj.select_set(True)
bpy.context.view_layer.objects.active = next((o for o in scene.objects if o.type == "MESH"), None)
# FBX preserves the named wheel/control empties and their parent relationships for Unity.
# Blender 5.0 FBX exporter no longer exposes use_selection. Filter object_types,
# and temporarily hide non-asset cameras/lights so only rig meshes and empties export.
# Blender releases have changed FBX operator properties. Inspect the live RNA
# contract and pass only supported properties; never guess a version-specific kwarg.
_hidden = []
for _obj in scene.objects:
    if _obj.type not in {"MESH", "EMPTY"}:
        _hidden.append((_obj, _obj.hide_get()))
        _obj.hide_set(True)
try:
    fbx_operator = bpy.ops.export_scene.fbx
    fbx_properties = {prop.identifier for prop in fbx_operator.get_rna_type().properties}
    fbx_options = {
        "filepath": os.path.join(OUT, "NammaYatra_Phase1_ControlRig.fbx"),
        "apply_unit_scale": True,
        "apply_scale_options": "FBX_SCALE_ALL",
        "bake_space_transform": False,
        "object_types": {"MESH", "EMPTY"},
        "axis_forward": "-Z",
        "axis_up": "Y",
        "add_leaf_bones": False,
        "use_selection": True,
    }
    fbx_options = {key: value for key, value in fbx_options.items() if key in fbx_properties}
    if "filepath" not in fbx_options:
        raise RuntimeError("Blender FBX exporter does not expose a filepath property")
    print("FBX exporter supported properties:", sorted(fbx_properties))
    print("FBX exporter selected options:", sorted(fbx_options))
    fbx_operator(**fbx_options)
finally:
    for _obj, _was_hidden in _hidden:
        _obj.hide_set(_was_hidden)
fbx_path = os.path.join(OUT, "NammaYatra_Phase1_ControlRig.fbx")
if not os.path.isfile(fbx_path) or os.path.getsize(fbx_path) < 1000:
    raise RuntimeError("FBX exporter did not produce a valid rig file")
bpy.ops.object.select_all(action="SELECT")
bpy.ops.wm.obj_export(filepath=os.path.join(OUT,"NammaYatra_Phase1_ControlRig.obj"),export_selected_objects=True,export_materials=True,export_uv=True,export_normals=True,forward_axis="NEGATIVE_Z",up_axis="Y")
for f in ["NammaYatra_Phase1_ControlRig.blend","NammaYatra_Phase1_ControlRig.obj","NammaYatra_Phase1_ControlRig.fbx","NammaYatra_Phase1_ControlRig_Review.png"]:
 if not os.path.isfile(os.path.join(OUT,f)) or os.path.getsize(os.path.join(OUT,f))<1000: raise RuntimeError("Missing Phase 1 output: "+f)
print("NAMMA_YATRA_PHASE1_CONTROL_RIG_OK | BLEND + FBX + OBJ + REVIEW PNG")
