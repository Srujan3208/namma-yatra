"""Renders the scene 13 times, adding one effect per stage.
Run from the project folder: blender -b -P Blender/effect_stages.py"""
import bpy, math, os, random, sys
ROOT=os.getcwd()
src=open(ROOT+'/Blender/build_models.py').read()
setup=src[src.index('# ---- preview scene'):src.index("S.render.engine='CYCLES'")]
bpy.ops.wm.open_mainfile(filepath=ROOT+'/Blender/namma_yatra_models.blend')
lib={o.name:o for o in bpy.data.objects}
exec(setup)
S.render.engine='CYCLES'; S.cycles.samples=8; S.cycles.use_denoising=True
S.render.resolution_x=640; S.render.resolution_y=360; S.view_settings.view_transform='Standard'
mats=[m for m in bpy.data.materials if m.use_nodes]
def N(m,kind): return m.node_tree.nodes.new(kind)
def link(m,a,b): m.node_tree.links.new(a,b)
def bsdf(m): return next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
noisy={}
for m in mats:
    if m.name.split('.')[0] in('rock','moss','bark','leaf','road','stone'):
        t=N(m,'ShaderNodeNewGeometry'); n=N(m,'ShaderNodeTexNoise'); n.inputs['Scale'].default_value=3.5; n.inputs['Detail'].default_value=8
        link(m,t.outputs['Position'],n.inputs['Vector']); noisy[m]=n
    bsdf(m).inputs['Roughness'].default_value=.7
so.data.angle=0; bg.inputs[0].default_value=(.5,.55,.6,1)
def albedo():
    for m,n in noisy.items():
        p=bsdf(m); c=p.inputs['Base Color'].default_value[:3]
        r=N(m,'ShaderNodeValToRGB'); r.color_ramp.elements[0].position=.35; r.color_ramp.elements[1].position=.68
        r.color_ramp.elements[0].color=(*[v*.35 for v in c],1); r.color_ramp.elements[1].color=(*[min(v*1.9,1) for v in c],1)
        link(m,n.outputs['Fac'],r.inputs['Fac']); link(m,r.outputs['Color'],p.inputs['Base Color'])
def normals():
    for m,n in noisy.items():
        b=N(m,'ShaderNodeBump'); b.inputs['Strength'].default_value=.15 if m.name.startswith('road') else .9; b.inputs['Distance'].default_value=.15
        link(m,n.outputs['Fac'],b.inputs['Height']); link(m,b.outputs['Normal'],bsdf(m).inputs['Normal'])
def roughness():
    for m,n in noisy.items():
        r=N(m,'ShaderNodeMapRange'); r.inputs['From Min'].default_value=.35; r.inputs['From Max'].default_value=.65
        r.inputs['To Min'].default_value=.25; r.inputs['To Max'].default_value=.85
        link(m,n.outputs['Fac'],r.inputs['Value']); link(m,r.outputs['Result'],bsdf(m).inputs['Roughness'])
def ao():
    for m in noisy:
        p=bsdf(m); i=p.inputs['Base Color']
        if not i.is_linked: continue
        a=N(m,'ShaderNodeAmbientOcclusion'); a.inputs['Distance'].default_value=1.2
        link(m,i.links[0].from_socket,a.inputs['Color']); link(m,a.outputs['Color'],i)
def hdri():
    e=w.node_tree.nodes.new('ShaderNodeTexEnvironment'); e.image=bpy.data.images.load(ROOT+'/Assets/Resources/Rendering/rainforest_trail_1k.hdr')
    w.node_tree.links.new(e.outputs['Color'],bg.inputs[0]); bg.inputs[1].default_value=1.0
def soft(): so.data.angle=math.radians(7)
def reflect():
    m=road; p=bsdf(m); l=p.inputs['Roughness']
    r=N(m,'ShaderNodeMapRange'); r.inputs['From Min'].default_value=.45; r.inputs['From Max'].default_value=.55
    r.inputs['To Min'].default_value=.22; r.inputs['To Max'].default_value=.01
    q=N(m,'ShaderNodeTexNoise'); q.inputs['Scale'].default_value=.5; g=N(m,'ShaderNodeNewGeometry')
    link(m,g.outputs['Position'],q.inputs['Vector']); link(m,q.outputs['Fac'],r.inputs['Value']); link(m,r.outputs['Result'],l)
def sss():
    for m in mats:
        if not m.name.startswith('leaf'): continue
        out=next(n for n in m.node_tree.nodes if n.type=='OUTPUT_MATERIAL')
        t=N(m,'ShaderNodeBsdfTranslucent'); t.inputs['Color'].default_value=(.35,.65,.08,1); x=N(m,'ShaderNodeMixShader'); x.inputs[0].default_value=.45
        link(m,bsdf(m).outputs[0],x.inputs[1]); link(m,t.outputs[0],x.inputs[2]); link(m,x.outputs[0],out.inputs['Surface'])
def rain():
    g=random.Random(9); v=[]; f=[]
    for i in range(2200):
        x,y,z=g.uniform(-9,9),g.uniform(-3,30),g.uniform(0,8); k=len(v)
        v+=[(x,y,z),(x+.006,y,z),(x+.046,y,z+.35),(x+.04,y,z+.35)]; f.append((k,k+1,k+2,k+3))
    me=bpy.data.meshes.new('rain'); me.from_pydata(v,[],f); m=bpy.data.materials.new('drop'); m.use_nodes=True
    p=bsdf(m); p.inputs['Emission Color'].default_value=(.7,.8,.9,1); p.inputs['Emission Strength'].default_value=.6; p.inputs['Alpha'].default_value=.45
    me.materials.append(m); S.collection.objects.link(bpy.data.objects.new('rain',me))
def shafts():
    me=bpy.data.meshes.new('air'); c=[(x,y,z) for x in(-14,14) for y in(-10,90) for z in(-.1,14)]
    me.from_pydata(c,[],[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)])
    m=bpy.data.materials.new('air'); m.use_nodes=True; m.node_tree.nodes.remove(bsdf(m))
    out=next(n for n in m.node_tree.nodes if n.type=='OUTPUT_MATERIAL'); s=N(m,'ShaderNodeVolumeScatter')
    s.inputs['Density'].default_value=.018; s.inputs['Anisotropy'].default_value=.6; link(m,s.outputs[0],out.inputs['Volume'])
    me.materials.append(m); S.collection.objects.link(bpy.data.objects.new('air',me))
STEPS=[None,albedo,normals,roughness,ao,hdri,soft,reflect,sss,rain,shafts,None,None]
first,last=[int(a) for a in sys.argv[sys.argv.index('--')+1:]] if '--' in sys.argv else (0,10)
for i in range(last+1):
    if STEPS[i]: STEPS[i]()
    if i>=first: S.render.filepath=f'{ROOT}/Blender/stage_{i:02}.png'; bpy.ops.render.render(write_still=True)
