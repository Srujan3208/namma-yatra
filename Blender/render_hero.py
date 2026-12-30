"""Scene render with the detailed vehicles. Run from the project folder."""
import bpy, math, os
ROOT=os.getcwd()
exec(open('Blender/effect_stages.py').read().split('STEPS=')[0])
lib['rickshaw'].hide_render=True
for o in [o for o in S.collection.objects if o.name.startswith('rickshaw')]: o.hide_render=True
for f in (albedo,normals,roughness,ao,hdri,soft,reflect,sss,rain): f()
def bring(n,x,y,r=0):
    with bpy.data.libraries.load(ROOT+'/Blender/vehicles.blend') as (a,b): b.objects=[n]
    o=b.objects[0]; S.collection.objects.link(o); o.hide_render=False; o.hide_set(False); o.location=(x,y,0); o.rotation_euler.z=r
cu=bpy.data.curves.new('g','FONT'); cu.body='Agumbe Ghat ↑\n6 km'; cu.size=.36; cu.align_x='CENTER'; cu.align_y='CENTER'
t=bpy.data.objects.new('g',cu); S.collection.objects.link(t); t.location=(-4.05,5.36,2.13); t.rotation_euler=(math.pi/2,0,0)
wm=bpy.data.materials.new('signwhite'); wm.use_nodes=True; wm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.9,.9,.9,1); cu.materials.append(wm)
for o in S.collection.objects:
    if o.name.startswith('sign'): o.location.x=-4.05
bring('rickshaw',-.55,-.6,math.radians(-7)); bring('bus',1.8,24,math.pi); bring('car',-1.7,31)
c.location=(.0,-7.4,2.35); c.rotation_euler=(math.radians(84),0,0); cam.lens=40
sun.energy=4.5; bg.inputs[1].default_value=.65; so.rotation_euler=(math.radians(62),0,math.radians(40))
S.render.resolution_x=960; S.render.resolution_y=540; S.cycles.samples=10; S.cycles.max_bounces=4; S.render.use_persistent_data=False; S.view_settings.view_transform='AgX'
S.view_settings.look='AgX - Medium High Contrast'; S.view_settings.exposure=0; S.cycles.samples=16
S.render.filepath=ROOT+'/Blender/hero.png'; bpy.ops.render.render(write_still=True)
