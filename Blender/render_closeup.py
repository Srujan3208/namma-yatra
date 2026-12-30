"""Sharp close-up of the rickshaw with its moving parts in place."""
import bpy, math, os
src=open('Blender/render_csharp.py').read()
src=src.replace("c.location=(.1,-8.1,1.95); c.rotation_euler.x=math.pi/2","c.location=(3.15,-5.2,2.05); c.rotation_euler=(math.radians(79),0,math.radians(33))")
src=src.replace("cam.lens=32; cam.shift_y=-.068","cam.lens=45")
src=src.replace("S.cycles.samples=14","S.cycles.samples=24").replace("=1280; S.render.resolution_y=720","=1280; S.render.resolution_y=720")
extra="""
ROOTB=ROOT+'/Blender/vehicles.blend'
def bring(n,loc):
    with bpy.data.libraries.load(ROOTB) as (a,b): b.objects=[n]
    q=b.objects[0]; S.collection.objects.link(q); q.hide_render=False; q.location=loc; q.rotation_euler.z=o.rotation_euler.z; return q
bring('driver',o.location)
turn=o.rotation_euler.z
from mathutils import Matrix, Vector
for x,y in((0,1.02),(-.6,-.72),(.6,-.72)):
    p=Matrix.Rotation(turn,3,'Z')@Vector((x,y,0))+o.location
    bring('wheel',(p.x,p.y,.23))
"""
src=src.replace("def box(c,s,m):",extra+"def box(c,s,m):",1).replace("/Blender/hero.png","/Blender/closeup.png")
exec(src)
