"""Renders Tools/Preview/ghat.obj (output of GhatGeometry.cs) from the reference camera."""
import bpy, math, os, random
ROOT=os.getcwd(); bpy.ops.wm.read_factory_settings(use_empty=True); S=bpy.context.scene
def mat(n,c,rough,noise=0,bump=0,metal=0,emit=0,alpha=1,trans=0):
    m=bpy.data.materials.new(n); m.use_nodes=True; t=m.node_tree; p=t.nodes['Principled BSDF']
    p.inputs['Base Color'].default_value=(*c,1); p.inputs['Roughness'].default_value=rough; p.inputs['Metallic'].default_value=metal
    p.inputs['Alpha'].default_value=alpha
    if emit: p.inputs['Emission Color'].default_value=(*c,1); p.inputs['Emission Strength'].default_value=emit
    if noise:
        g=t.nodes.new('ShaderNodeNewGeometry'); x=t.nodes.new('ShaderNodeTexNoise'); x.inputs['Scale'].default_value=noise; x.inputs['Detail'].default_value=9
        x.inputs['Roughness'].default_value=.68; t.links.new(g.outputs['Position'],x.inputs['Vector'])
        r=t.nodes.new('ShaderNodeValToRGB'); e=r.color_ramp.elements; e[0].position=.38; e[1].position=.66
        e[0].color=(*[v*.25 for v in c],1); e[1].color=(*[min(v*2.1,1) for v in c],1)
        t.links.new(x.outputs['Fac'],r.inputs['Fac']); t.links.new(r.outputs['Color'],p.inputs['Base Color'])
        if bump:
            b=t.nodes.new('ShaderNodeBump'); b.inputs['Strength'].default_value=bump; b.inputs['Distance'].default_value=.25
            t.links.new(x.outputs['Fac'],b.inputs['Height']); t.links.new(b.outputs['Normal'],p.inputs['Normal'])
    if trans:
        out=next(a for a in t.nodes if a.type=='OUTPUT_MATERIAL'); tr=t.nodes.new('ShaderNodeBsdfTranslucent'); tr.inputs['Color'].default_value=(c[0]*4,c[1]*3,c[2],1)
        mix=t.nodes.new('ShaderNodeMixShader'); mix.inputs[0].default_value=trans
        t.links.new(p.outputs[0],mix.inputs[1]); t.links.new(tr.outputs[0],mix.inputs[2]); t.links.new(mix.outputs[0],out.inputs['Surface'])
    return m
M=dict(rock=mat('rock',(.04,.043,.035),.28,1.3,1),moss=mat('moss',(.04,.085,.012),.6,2.5,.8),soil=mat('soil',(.035,.03,.018),.45,5,.6),
 bark=mat('bark',(.07,.045,.025),.7,7,.9),leaf=mat('leaf',(.025,.11,.012),.3,3,trans=.4),leafLight=mat('leafLight',(.11,.23,.02),.3,3,trans=.5),
 leafFar=mat('leafFar',(.035,.1,.05),.6,.3),fallen=mat('fallen',(.35,.17,.015),.25,9),steel=mat('steel',(.45,.48,.5),.22,metal=1),
 stone=mat('stone',(.3,.3,.26),.6,5,.7),galvanised=mat('galv',(.55,.58,.6),.3,20,.05,metal=1),river=mat('river',(.03,.09,.09),.06,1.5,.3),reflector=mat('refl',(1,.3,.02),.3,emit=1),yellow=mat('ylw',(.9,.6,.02),.3),black=mat('blk',(.01,.01,.01),.4),water=mat('water',(.75,.83,.87),.15,emit=.22,alpha=.6))
def mesh(n,v,f,m):
    me=bpy.data.meshes.new(n); me.from_pydata(v,[],f); me.materials.append(m); o=bpy.data.objects.new(n,me); S.collection.objects.link(o); return o
verts=[]; faces={}; name=None
for line in open('Tools/Preview/ghat.obj'):
    k,*r=line.split()
    if k=='usemtl': name=r[0]; faces[name]=[]
    elif k=='v': x,y,z=map(float,r); verts.append((x,z,y))
    elif k=='f': faces[name].append([int(a)-1 for a in r])
for n,f in faces.items():
    used=sorted({i for t in f for i in t}); ix={i:k for k,i in enumerate(used)}
    mesh(n,[verts[i] for i in used],[[ix[i] for i in t] for t in f],M[n])
path=[tuple(map(float,l.split(','))) for l in open('Tools/Preview/path.csv')]
def ribbon(a,b,z,m,dash=False):
    v=[]; f=[]
    for i,(x,y) in enumerate(path): v+=[(x+a,y,z),(x+b,y,z)]
    for i in range(len(path)-1):
        if dash and i%4>1: continue
        f.append((2*i,2*i+1,2*i+3,2*i+2))
    mesh('r',v,f,m)
road=mat('asphalt',(.018,.019,.022),.2,14,.25)
t=road.node_tree; p=t.nodes['Principled BSDF']; g=t.nodes.new('ShaderNodeNewGeometry'); x=t.nodes.new('ShaderNodeTexNoise'); x.inputs['Scale'].default_value=.45
t.links.new(g.outputs['Position'],x.inputs['Vector']); r=t.nodes.new('ShaderNodeMapRange'); r.inputs['From Min'].default_value=.44; r.inputs['From Max'].default_value=.56
r.inputs['To Min'].default_value=.3; r.inputs['To Max'].default_value=.02; t.links.new(x.outputs['Fac'],r.inputs['Value']); t.links.new(r.outputs['Result'],p.inputs['Roughness'])
ribbon(-3,3,0,road); line=mat('line',(.6,.6,.55),.25,11)
ribbon(-2.75,-2.62,.012,line); ribbon(2.62,2.75,.012,mat('yline',(.65,.45,.05),.25,11)); ribbon(-.06,.07,.012,line,True)
with bpy.data.libraries.load(ROOT+'/Blender/vehicles.blend') as (a,b): b.objects=['rickshaw','driver','wheel']
rick,driver,wheel=b.objects
def stand(o,loc):
    S.collection.objects.link(o); o.hide_render=False; o.location=loc
stand(rick,(-.35,0,0)); stand(driver,(-.35,0,0)); stand(wheel,(-.95,-.72,.23)); stand(wheel.copy(),(.25,-.72,.23))
def box(c,s,m):
    x,y,z=[a/2 for a in s]; v=[(c[0]+i*x,c[1]+j*y,c[2]+k*z) for k in(-1,1) for j in(-1,1) for i in(-1,1)]
    mesh('b',v,[(0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5)],m)
white=mat('sw',(.85,.85,.82),.4,emit=.15)
for x in(-4.75,-3.45): box((x,6.5,1),(.09,.09,2),M['steel'])
box((-4.1,6.53,2.45),(2.14,.05,1.2),white); box((-4.1,6.5,2.45),(2.06,.03,1.12),mat('green',(.004,.09,.035),.35))
sm=mat('refsign',(1,1,1),.5); t=sm.node_tree; im=t.nodes.new('ShaderNodeTexImage'); im.image=bpy.data.images.load(ROOT+'/Assets/Resources/Hud/ref_sign.png')
p_=t.nodes['Principled BSDF']; t.links.new(im.outputs['Color'],p_.inputs['Base Color']); t.links.new(im.outputs['Color'],p_.inputs['Emission Color']); p_.inputs['Emission Strength'].default_value=.25
q=mesh('face',[(-5.23,6.46,1.52),(-2.97,6.46,1.52),(-2.97,6.46,3.38),(-5.23,6.46,3.38)],[(0,1,2,3)],sm); uv=q.data.uv_layers.new()
for k,c_ in enumerate(((0,0),(1,0),(1,1),(0,1))): uv.data[k].uv=c_
g=random.Random(2); v=[]; f=[]
for i in range(1500):
    x,y,z=g.uniform(-8,9),g.uniform(-3,30),g.uniform(0,7); k=len(v); v+=[(x,y,z),(x+.0035,y,z),(x+.03,y,z+.2),(x+.026,y,z+.2)]; f.append((k,k+1,k+2,k+3))
mesh('rain',v,f,mat('rain',(.7,.8,.9),.2,emit=.5,alpha=.35))
cam=bpy.data.cameras.new('c'); cam.lens=32; cam.shift_y=-.068; c=bpy.data.objects.new('c',cam); S.collection.objects.link(c)
c.location=(.1,-8.1,1.95); c.rotation_euler.x=math.pi/2; S.camera=c
sun=bpy.data.lights.new('s','SUN'); sun.energy=7; sun.color=(1,.77,.45); sun.angle=.05
so=bpy.data.objects.new('s',sun); S.collection.objects.link(so); so.rotation_euler=(math.radians(-55),0,math.radians(-12))
fill=bpy.data.lights.new('f','SUN'); fill.energy=1.6; fill.color=(.65,.78,1); fo=bpy.data.objects.new('f',fill); S.collection.objects.link(fo); fo.rotation_euler=(math.radians(50),0,math.radians(10))
w=bpy.data.worlds.new('w'); S.world=w; w.use_nodes=True; t=w.node_tree; bg=t.nodes['Background']
tc=t.nodes.new('ShaderNodeTexCoord'); x=t.nodes.new('ShaderNodeTexNoise'); x.inputs['Scale'].default_value=2.5; x.inputs['Detail'].default_value=10
mp=t.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value=(1,1,2.8); t.links.new(tc.outputs['Generated'],mp.inputs[0]); t.links.new(mp.outputs[0],x.inputs['Vector'])
r=t.nodes.new('ShaderNodeValToRGB'); e=r.color_ramp.elements; e[0].position=.42; e[1].position=.7; e[0].color=(.22,.36,.5,1); e[1].color=(.95,.93,.87,1)
t.links.new(x.outputs['Fac'],r.inputs['Fac']); t.links.new(r.outputs['Color'],bg.inputs[0]); bg.inputs[1].default_value=.9
S.render.engine='CYCLES'; S.cycles.samples=14; S.cycles.use_denoising=True; S.cycles.max_bounces=4; S.cycles.transparent_max_bounces=12
S.render.resolution_x=1280; S.render.resolution_y=720; S.view_settings.view_transform='AgX'; S.view_settings.look='AgX - Medium High Contrast'; S.view_settings.exposure=.3
S.view_layers[0].use_pass_mist=True; w.mist_settings.start=10; w.mist_settings.depth=170; w.mist_settings.falloff='LINEAR'
S.use_nodes=True; n=S.node_tree; n.nodes.clear()
rl=n.nodes.new('CompositorNodeRLayers'); mx=n.nodes.new('CompositorNodeMixRGB'); fac=n.nodes.new('CompositorNodeMath'); fac.operation='MULTIPLY'; fac.inputs[1].default_value=.75
out=n.nodes.new('CompositorNodeComposite'); n.links.new(rl.outputs['Mist'],fac.inputs[0]); n.links.new(fac.outputs[0],mx.inputs[0]); n.links.new(rl.outputs['Image'],mx.inputs[1])
mx.inputs[2].default_value=(.36,.45,.47,1); n.links.new(mx.outputs[0],out.inputs[0])
LEVEL=int(os.environ.get('LEVEL','12'))
def unlink(m,name):
    s_=m.node_tree.nodes['Principled BSDF'].inputs[name] if 'Principled BSDF' in m.node_tree.nodes else None
    if s_ and s_.is_linked: m.node_tree.links.remove(s_.links[0])
if LEVEL<12 or 'LEVEL' in os.environ:
    for m in bpy.data.materials:
        if not m.use_nodes or m.name in('refsign',):
            continue
        if LEVEL<1: unlink(m,'Base Color')
        if LEVEL<2: unlink(m,'Normal')
        if LEVEL<3: unlink(m,'Roughness')
        for a in m.node_tree.nodes:
            if a.type=='MIX_SHADER' and LEVEL<8: a.inputs[0].default_value=0
    if LEVEL>=4:
        for m in bpy.data.materials:
            if not m.use_nodes or 'Principled BSDF' not in m.node_tree.nodes: continue
            i_=m.node_tree.nodes['Principled BSDF'].inputs['Base Color']
            if not i_.is_linked: continue
            a_=m.node_tree.nodes.new('ShaderNodeAmbientOcclusion'); a_.inputs['Distance'].default_value=1.5
            m.node_tree.links.new(i_.links[0].from_socket,a_.inputs['Color']); m.node_tree.links.new(a_.outputs['Color'],i_)
    if LEVEL<5:
        if bg.inputs[0].is_linked: t.links.remove(bg.inputs[0].links[0])
        bg.inputs[0].default_value=(.45,.5,.55,1)
    if LEVEL<6: sun.angle=0
    if LEVEL<7: p=road.node_tree.nodes['Principled BSDF']; unlink(road,'Roughness'); p.inputs['Roughness'].default_value=.6
    if LEVEL<9: bpy.data.objects['rain'].hide_render=True
    if LEVEL<10: fac.inputs[1].default_value=0
    S.render.resolution_x=480; S.render.resolution_y=270; S.cycles.samples=8
S.render.filepath=ROOT+('/Blender/fx_%02d.png'%LEVEL if 'LEVEL' in os.environ else '/Blender/hero.png'); bpy.ops.render.render(write_still=True)
