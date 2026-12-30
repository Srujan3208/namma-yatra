"""Refines the models in Blender, saves a .blend, re-exports OBJ and renders a preview.
Run: blender -b -P Blender/build_models.py   (from the project folder)"""
import bpy, math, os, random
ROOT=os.getcwd(); M=ROOT+'/Assets/Resources/Models/'
NAMES=['rickshaw','rock','tree','fern','marker','guardrail','sign','temple']
bpy.ops.wm.read_factory_settings(use_empty=True)
lib={}
for name in NAMES:
    bpy.ops.wm.obj_import(filepath=M+name+'.obj')
    o=bpy.context.selected_objects[0]; o.name=name; bpy.context.view_layer.objects.active=o
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.remove_doubles(threshold=.001) if name not in('tree','fern') else None
    bpy.ops.object.mode_set(mode='OBJECT')
    if name in('rickshaw','marker','temple','sign','guardrail'):
        b=o.modifiers.new('bevel','BEVEL'); b.width=.045 if name=='rickshaw' else .025; b.segments=3; b.limit_method='ANGLE'
        bpy.ops.object.modifier_apply(modifier=b.name)
        bpy.ops.object.shade_auto_smooth()
    bpy.ops.wm.obj_export(filepath=M+name+'.obj',export_selected_objects=True,export_triangulated_mesh=True)
    lib[name]=o
for m in bpy.data.materials:
    p=m.node_tree.nodes.get('Principled BSDF'); n=m.name.split('.')[0]
    p.inputs['Roughness'].default_value={'road':.12,'chrome':.25,'black':.3,'yellow':.28,'glass':.05,'red':.2}.get(n,.7)
    if n=='chrome': p.inputs['Metallic'].default_value=.9
bpy.ops.wm.save_as_mainfile(filepath=ROOT+'/Blender/namma_yatra_models.blend')
# ---- preview scene (Blender is Z-up, the vehicle faces +Y) ----
S=bpy.context.scene; R=random.Random(4)
for o in lib.values(): o.hide_render=True
def put(n,x,y,z=0,s=1,r=0):
    o=lib[n].copy(); S.collection.objects.link(o); o.hide_render=False
    o.location=(x,y,z); o.scale=(s,s,s); o.rotation_euler.z=r; return o
def strip(n,x0,x1,z,mat,y0=-12,y1=140):
    me=bpy.data.meshes.new(n); me.from_pydata([(x0,y0,z),(x1,y0,z),(x1,y1,z),(x0,y1,z)],[],[(0,1,2,3)])
    me.materials.append(mat); S.collection.objects.link(bpy.data.objects.new(n,me))
def mat(n):
    return next(m for m in bpy.data.materials if m.name.split('.')[0]==n)
road=bpy.data.materials.new('road'); road.use_nodes=True
p=road.node_tree.nodes['Principled BSDF']; p.inputs['Base Color'].default_value=(.025,.028,.033,1); p.inputs['Roughness'].default_value=.12
strip('ground',-30,-3.6,-.03,mat('moss')); strip('road',-3.6,3.6,0,road)
for x in(-3.15,3.05): strip('edge',x,x+.1,.01,mat('white'))
for y in range(-12,120,6): strip('dash',-.06,.06,.01,mat('white'),y,y+3)
for y in range(-4,90,4): put('guardrail',4,y+2); put('marker',-3.9,y)
for y in range(-4,70,3):
    for k in range(3): put('rock',-8.6-k*.5+R.uniform(-.6,.6),y,.8+k*2,R.uniform(1.5,2.1),R.uniform(0,6))
    for _ in range(4): put('fern',-R.uniform(4.3,7),y+R.uniform(-1.5,1.5),0,R.uniform(1,1.7),R.uniform(0,6))
for y in range(5,80,6):
    put('tree',6.5+R.uniform(0,3),y,-1.5,R.uniform(.8,1.1),R.uniform(0,6)); put('tree',-11,y+3,3,R.uniform(.8,1),R.uniform(0,6))
put('sign',-4.8,5.5,0,.85,math.pi); put('temple',17,75,0,1,math.pi); put('rickshaw',-.9,0,0,1,math.pi)
cam=bpy.data.cameras.new('c'); cam.lens=30; c=bpy.data.objects.new('c',cam); S.collection.objects.link(c)
c.location=(.2,-6.5,2.5); c.rotation_euler=(math.radians(84),0,0); S.camera=c
sun=bpy.data.lights.new('s','SUN'); sun.energy=5; sun.color=(1,.82,.55); sun.angle=.03
so=bpy.data.objects.new('s',sun); S.collection.objects.link(so); so.rotation_euler=(math.radians(55),0,math.radians(-35))
w=bpy.data.worlds.new('w'); S.world=w; w.use_nodes=True
bg=w.node_tree.nodes['Background']; bg.inputs[0].default_value=(.42,.55,.58,1); bg.inputs[1].default_value=.8
S.render.engine='CYCLES'; S.cycles.samples=24; S.cycles.use_denoising=True
S.render.resolution_x=1280; S.render.resolution_y=720
S.view_settings.view_transform='AgX'; S.view_settings.look='AgX - Medium High Contrast'
S.render.filepath=ROOT+'/Blender/preview.png'; bpy.ops.render.render(write_still=True)
