import bpy, os
source=os.path.join(os.getcwd(),"NammaYatra_RealWorld_Route.blend")
if not os.path.isfile(source): raise RuntimeError("Georeferenced Blender source file is missing")
bpy.ops.wm.open_mainfile(filepath=source)
collection=bpy.data.collections.get("05 | Sringeri temple study")
if collection is None or len(collection.objects)==0: raise RuntimeError("Sringeri temple collection is empty")
bpy.ops.object.select_all(action="DESELECT")
selected=0
for obj in collection.all_objects:
    if obj.type in {"MESH","EMPTY"}:
        obj.hide_set(False)
        obj.select_set(True)
        selected+=1
if selected==0: raise RuntimeError("No exportable temple geometry")
bpy.context.view_layer.objects.active=next(o for o in collection.all_objects if o.select_get())
out=os.path.join(os.getcwd(),"NammaYatra_Sringeri_Temple.obj")
bpy.ops.wm.obj_export(filepath=out,export_selected_objects=True,
    export_materials=True,export_uv=True,export_normals=True,
    forward_axis="NEGATIVE_Z",up_axis="Y")
if not os.path.isfile(out) or os.path.getsize(out)<1024: raise RuntimeError("Temple OBJ export failed")
print("NAMMA_YATRA_TEMPLE_EXPORT_OK",selected,os.path.getsize(out))
