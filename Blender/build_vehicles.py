"""Detailed auto rickshaw, bus and car. Z up, front +Y, metres. Run from the project folder."""
import bpy, math, os
from mathutils import Vector
M='Assets/Resources/Models/'
bpy.ops.wm.read_factory_settings(use_empty=True)
def mat(n,c,r,metal=0):
    m=bpy.data.materials.get(n)
    if m: return m
    m=bpy.data.materials.new(n); m.use_nodes=True; p=m.node_tree.nodes['Principled BSDF']
    p.inputs['Base Color'].default_value=(*c,1); p.inputs['Roughness'].default_value=r; p.inputs['Metallic'].default_value=metal
    m.diffuse_color=(*c,1); return m
paint=mat('paint',(.012,.012,.014),.18); yellow=mat('yellow',(.85,.48,.005),.22); canvas=mat('canvas',(.016,.016,.018),.55)
rubber=mat('rubber',(.008,.008,.008),.8); chrome=mat('chrome',(.55,.57,.6),.18,1); glass=mat('glass',(.05,.09,.11),.03,.4)
red=mat('lampred',(.6,.01,.005),.1); amber=mat('lampamber',(.9,.25,.0),.1); white=mat('white',(.75,.75,.72),.4); ink=mat('ink',(.01,.01,.01),.5)
parts=[]
def finish(o,m,bevel=0,seg=3,smooth=True):
    o.data.materials.clear(); o.data.materials.append(m)
    bpy.context.view_layer.objects.active=o
    if bevel:
        b=o.modifiers.new('b','BEVEL'); b.width=bevel; b.segments=seg
        bpy.ops.object.modifier_apply(modifier=b.name)
    if smooth:
        for p in o.data.polygons: p.use_smooth=True
        o.data.set_sharp_from_angle(angle=math.radians(40))
    parts.append(o); return o
def mesh(n,v,f,m,bevel=0,seg=3):
    me=bpy.data.meshes.new(n); me.from_pydata(v,[],f); o=bpy.data.objects.new(n,me); bpy.context.collection.objects.link(o)
    return finish(o,m,bevel,seg)
def loft(n,sections,m,bevel=.04):
    """sections: (y, half_width, z_bottom, z_top, roundness) from rear to front."""
    ring=24; v=[]; f=[]
    for y,w,a,b,r in sections:
        for i in range(ring):
            t=2*math.pi*(i+.5)/ring; c,s=math.cos(t),math.sin(t)
            v.append((w*math.copysign(abs(c)**r,c), y, (a+b)/2+(b-a)/2*math.copysign(abs(s)**r,s)))
    for k in range(len(sections)-1):
        for i in range(ring):
            p=k*ring+i; q=k*ring+(i+1)%ring; f.append((p,p+ring,q+ring,q))
    f.append(tuple(range(ring))); f.append(tuple(range((len(sections)-1)*ring,len(sections)*ring))[::-1])
    return mesh(n,v,f,m,bevel,2)
def box(c,s,m,bevel=.015):
    x,y,z=[a/2 for a in s]; C=Vector(c)
    v=[C+Vector((i*x,j*y,k*z)) for k in(-1,1) for j in(-1,1) for i in(-1,1)]
    return mesh('box',v,[(0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5)],m,bevel)
def tube(points,r,m):
    cu=bpy.data.curves.new('t','CURVE'); cu.dimensions='3D'; cu.bevel_depth=r; cu.bevel_resolution=3; cu.use_fill_caps=True
    s=cu.splines.new('POLY'); s.points.add(len(points)-1)
    for p,co in zip(s.points,points): p.co=(*co,1)
    o=bpy.data.objects.new('t',cu); bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
    bpy.ops.object.convert(target='MESH'); return finish(bpy.context.object,m)
def torus(c,R,r,m):
    bpy.ops.mesh.primitive_torus_add(location=c,major_radius=R,minor_radius=r,rotation=(0,math.pi/2,0),major_segments=40,minor_segments=14)
    return finish(bpy.context.object,m)
def disc(c,r,d,m,axis='x',bevel=.008):
    rot=(0,math.pi/2,0) if axis=='x' else (math.pi/2,0,0)
    bpy.ops.mesh.primitive_cylinder_add(location=c,radius=r,depth=d,vertices=32,rotation=rot)
    return finish(bpy.context.object,m,bevel,2)
def text(s,c,size,m):
    cu=bpy.data.curves.new('s','FONT'); cu.body=s; cu.size=size; cu.align_x='CENTER'; cu.align_y='CENTER'; cu.extrude=.002
    o=bpy.data.objects.new('s',cu); bpy.context.collection.objects.link(o); o.location=c; o.rotation_euler=(math.pi/2,0,0)
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
    bpy.ops.object.convert(target='MESH'); o=bpy.context.object; o.data.materials.append(m); parts.append(o)
def wheel(x,y,r=.23):
    torus((x,y,r),r-.07,.07,rubber); disc((x,y,r),r-.11,.09,chrome)
    disc((x,y,r),.05,.16,paint)
    for k in range(5):
        a=k*1.2566; disc((x+math.copysign(.055,x or 1),y+.08*math.cos(a),r+.08*math.sin(a)),.012,.02,paint)
    for d in(-.035,.035): torus((x+d,y,r),r-.004,.006,paint)
def save(name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]; bpy.ops.object.join(); o=bpy.context.object; o.name=name
    bpy.ops.wm.obj_export(filepath=M+name+'.obj',export_selected_objects=True,export_triangulated_mesh=True,forward_axis='Z',up_axis='Y')
    print(name,len(o.data.polygons)); parts.clear(); o.hide_set(True); o.hide_render=True
# ---------- auto rickshaw ----------
loft('tub',[(-1.08,.62,.34,.90,.3),(-.9,.66,.3,.92,.3),(.3,.65,.3,.9,.3),(.55,.56,.32,.84,.35)],paint)
loft('nose',[(.55,.50,.34,1.0,.45),(.9,.38,.36,1.02,.5),(1.18,.22,.42,.86,.6)],yellow)
loft('hood',[(-1.07,.57,1.04,1.66,.42),(-.98,.64,1.0,1.76,.42),(-.3,.65,1.5,1.82,.55),(.35,.61,1.55,1.80,.55),(.72,.52,1.56,1.72,.6)],canvas,.05)
box((0,-.3,.93),(1.34,1.62,.09),yellow,.03)
box((0,-1.045,1.07),(1.16,.07,.24),canvas,.03)
for s in(-1,1): box((s*.6,-.78,1.08),(.06,.52,.26),canvas,.03)
for s in(-1,1):
    x=s*.6
    tube([(x,.55,.9),(x*.95,.74,1.3),(x*.86,.72,1.62)],.028,paint)
    tube([(x*1.04,-.2,.95),(x*1.03,-.2,1.6)],.022,paint)
    tube([(x*1.07,-1.02,.55),(x*1.07,-.2,.55),(x*1.02,.45,.5)],.018,chrome)
    tube([(x*.95,.72,1.2),(s*.74,.78,1.25)],.012,paint); box((s*.76,.79,1.27),(.09,.04,.17),paint,.02); box((s*.76,.765,1.27),(.07,.006,.14),glass,.003)
    for dx in(.55,.59,.63,.67):                          # rear mudguard arch
        tube([(s*dx,-.72+.275*math.cos(math.radians(k)),.23+.275*math.sin(math.radians(k))) for k in range(20,161,10)],.022,paint)
    box((s*.5,-1.1,.72),(.135,.05,.30),chrome,.025)        # tail lamp housing and lenses
    box((s*.5,-1.13,.77),(.105,.025,.15),red,.012); box((s*.5,-1.13,.635),(.105,.025,.085),amber,.012)
    disc((s*.5,-1.13,.45),.028,.015,red,'y')
box((0,-1.075,1.36),(.64,.03,.34),rubber,.05); box((0,-1.094,1.36),(.57,.012,.27),glass,.03)   # rear window
box((0,-1.085,.66),(.74,.03,.40),paint,.02)
for k in range(8): box((0,-1.108,.52+k*.042),(.66,.02,.018),rubber,.006)                       # engine louvres
box((0,-1.13,.37),(1.26,.09,.11),yellow,.035)
for s in(-1,1): box((s*.6,-1.14,.37),(.1,.11,.14),rubber,.025)
box((0,-1.185,.36),(.42,.012,.15),yellow,.008); text('KA 20 AY\n4208',(0,-1.194,.36),.062,ink)
box((0,-1.092,.95),(1.27,.02,.035),chrome,.006); box((0,-1.108,.97),(.12,.012,.04),chrome,.004)
text('Namma Yatra',(0,-1.096,1.665),.13,white)
def line(p): tube([(a,-1.094,b) for a,b in p],.0035,white)
for x,w,h in((0,.085,.1),(-.17,.06,.055),(.17,.06,.055)):                                       # temple line art
    z=1.56
    line([(x-w,z-.0),(x+w,z),(x+w,z+h*.25),(x-w,z+h*.25),(x-w,z)])
    for i in range(1,4): line([(x-w*(1-i*.24),z+h*.25*i),(x+w*(1-i*.24),z+h*.25*i),(x,z+h*.25*(i+1))  ,(x-w*(1-i*.24),z+h*.25*i)])
    for dx in(-.5,0,.5): line([(x+dx*w,z),(x+dx*w,z+h*.2)])
line([(-.27,1.555),(.27,1.555)])
tube([(-.55,-1.0,1.775),(0,-1.01,1.79),(.55,-1.0,1.775)],.012,rubber)
tube([(.42,-1.12,.33),(.42,-1.24,.31)],.03,chrome)
disc((0,1.17,.78),.09,.06,chrome,'y'); disc((0,1.205,.78),.07,.012,glass,'y')
box((0,.73,1.33),(.98,.025,.5),glass,.02); tube([(-.1,.75,1.1),(.2,.75,1.35)],.008,rubber)
box((0,-.62,1.02),(1.12,.34,.14),canvas,.05); box((0,-.82,1.27),(1.12,.11,.4),canvas,.05)    # seats
box((0,.12,1.02),(.4,.3,.12),canvas,.05); tube([(-.24,.52,1.15),(0,.5,1.2),(.24,.52,1.15)],.018,chrome)
# fine parts: trim, rivets, wipers, exhaust, mud flaps, indicators, roof rack, raindrops
import random; g=random.Random(5)
for s in(-1,1):
    tube([(s*.662,-1.08,.90),(s*.662,.3,.90),(s*.57,.55,.84)],.008,chrome)
    tube([(s*.663,-.98,.62),(s*.663,.22,.62)],.006,chrome)
    for k in range(17):
        disc((s*.668,-1.02+k*.085,.86),.008,.006,chrome)
    box((s*.6,-1.02,.22),(.2,.02,.2),rubber,.006)
    disc((s*.5,-1.135,.905),.03,.02,amber,'y')
    box((s*.655,-.45,1.62),(.008,.62,.05),yellow,.002)
    tube([(s*.56,-.95,1.79),(s*.56,.45,1.83)],.012,chrome)
for y in(-.75,-.3,.15): tube([(-.56,y,1.82),(.56,y,1.82)],.009,chrome)
for x in(-.25,.25): tube([(x,.755,1.11),(x+.18,.757,1.34)],.006,rubber)
tube([(.3,-.7,.3),(.42,-1.0,.3),(.42,-1.22,.3)],.028,chrome); disc((.42,-1.235,.3),.02,.01,ink,'y')
for k in range(33): disc((-.62+k*.0388,-1.114,.905),.0045,.004,chrome,'y')
for k in range(260):
    x,y=g.uniform(-.5,.5),g.uniform(-.92,.25)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=g.uniform(.004,.009),location=(x,y,1.815+.0*x-.02*abs(x)))
    finish(bpy.context.object,glass)
save('rickshaw')
# ---------- separate parts so they can move ----------
def spoke_wheel():
    torus((0,0,.23),.16,.07,rubber); disc((0,0,.23),.12,.09,chrome); disc((0,0,.23),.05,.17,paint)
    for k in range(6):
        a=k*1.0472
        for x in(-.056,.056): disc((x,.085*math.cos(a),.23+.085*math.sin(a)),.014,.022,paint)
    for k in range(36):
        a=k*math.pi/18; box((0,.229*math.cos(a),.23+.229*math.sin(a)),(.11,.018,.018),rubber,.003)
spoke_wheel()
for o in parts: o.location.z-=.23
save('wheel')
skin=mat('skin',(.32,.15,.08),.55); shirt=mat('shirt',(.45,.3,.1),.8); hair=mat('hair',(.006,.004,.003),.5)
loft('torso',[(.05,.17,1.02,1.48,.6),(.14,.2,1.04,1.52,.6),(.22,.15,1.08,1.46,.6)],shirt,.03)
for r,c,m in((.105,(0,.17,1.62),skin),(.11,(0,.145,1.645),hair)):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r,location=c,segments=24,ring_count=14); finish(bpy.context.object,m)
for s in(-1,1):
    tube([(s*.18,.14,1.45),(s*.27,.3,1.24),(s*.21,.5,1.19)],.042,shirt); tube([(s*.23,.47,1.2),(s*.2,.53,1.19)],.035,skin)
    tube([(s*.09,.08,1.08),(s*.13,.42,1.02),(s*.13,.55,.55)],.065,paint)
save('driver')
# ---------- traffic ----------
for name,L,W,H,body in(('bus',7.6,1.15,2.9,mat('busred',(.35,.02,.02),.25)),('car',3.8,.86,1.5,mat('carwhite',(.6,.62,.65),.2))):
    h=L/2
    loft('b',[(-h,W*.92,.45,H*.93,.25),(-h*.8,W,.4,H,.25),(h*.7,W,.4,H*.98,.25),(h,W*.85,.5,H*.6 if name=='car' else H*.9,.35)],body,.06)
    for s in(-1,1):
        for y in(-h*.62,h*.62): wheel(s*(W-.04),y,.34 if name=='car' else .45)
        box((s*(W+.005),-h*.05,H*.7),(.012,L*.66,H*.24),glass,.004)
        for k in range(-3,4): box((s*(W+.012),k*L*.1,H*.7),(.012,.05,H*.25),paint,.004)
        disc((s*W*.6,h+.01,H*.32),.1,.05,white,'y'); box((s*W*.65,-h-.01,H*.34),(.18,.04,.14),red)
    box((0,h*(.995),H*(.72 if name=='bus' else .5)),(W*1.55,.02,H*(.28 if name=='bus' else .12)),glass,.01)
    box((0,-h-.005,H*.68),(W*1.4,.02,H*.2),glass,.01)
    save(name)
bpy.ops.wm.save_as_mainfile(filepath=os.getcwd()+'/Blender/vehicles.blend')
