import bpy, os, tempfile
from pathlib import Path

# Minimal real export test: mesh parented to a named empty, matching rig needs.
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
pivot = bpy.data.objects.new("PREFLIGHT | wheel pivot", None)
bpy.context.collection.objects.link(pivot)
bpy.ops.mesh.primitive_cube_add(size=0.25, location=(0, 0, 0))
mesh = bpy.context.object
mesh.name = "PREFLIGHT | wheel mesh"
mesh.parent = pivot
mesh.matrix_parent_inverse = pivot.matrix_world.inverted()
bpy.ops.object.select_all(action="DESELECT")
pivot.select_set(True)
mesh.select_set(True)
bpy.context.view_layer.objects.active = mesh
out = Path(tempfile.gettempdir()) / "namma_yatra_fbx_preflight.fbx"
bpy.ops.export_scene.fbx(filepath=str(out), use_selection=True,
    object_types={"MESH", "EMPTY"}, apply_unit_scale=True,
    apply_scale_options="FBX_SCALE_ALL", bake_space_transform=False,
    axis_forward="-Z", axis_up="Y", add_leaf_bones=False)
if not out.is_file() or out.stat().st_size < 1000:
    raise RuntimeError("FBX preflight did not produce a valid file")
print("FBX_PREFLIGHT_PASSED", bpy.app.version_string, out.stat().st_size)
out.unlink()
