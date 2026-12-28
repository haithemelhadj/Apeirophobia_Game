"""From ArtSource/Dormitory run blender -b WardWorkshop.blend --python-exit-code 1 -P export_ward.py

Run with the saved workshop file in a background process. The mesh names are
referenced by RollCall. Keep them stable when editing the furniture in Blender.
Material viewport colours supply the vertex tints used by WardFinishes.shader.
"""
import bpy
import bmesh
from mathutils import Matrix
from pathlib import Path

if not bpy.app.background or Path(bpy.data.filepath).name != "WardWorkshop.blend":
    raise RuntimeError("Open WardWorkshop.blend in background mode")
scene = bpy.context.scene
out = Path(__file__).resolve().parents[2] / "Assets/_Scenes/Gameplay/RollCallArt/Ward"
if not out.is_dir() or len(scene.objects) < 18:
    raise RuntimeError("Check the workshop scene and Unity destination before export")
for o in scene.objects:
    if o.type != 'MESH':
        continue
    m = o.data
    # Roll Call shares a common room origin across separately animated submeshes.
    m.transform(o.matrix_world)
    o.matrix_world = Matrix.Identity(4)
    bm = bmesh.new()
    bm.from_mesh(m)
    bmesh.ops.triangulate(bm, faces=list(bm.faces), quad_method='BEAUTY', ngon_method='EAR_CLIP')
    tiny = [f for f in bm.faces if f.calc_area() < 1.0e-10]
    if tiny:
        bmesh.ops.delete(bm, geom=tiny, context='FACES_ONLY')
    bm.to_mesh(m)
    bm.free()
    m.update()
    attr = m.color_attributes.new(name='Age', type='FLOAT_COLOR', domain='CORNER')
    for poly in m.polygons:
        color = m.materials[poly.material_index].diffuse_color
        for i in poly.loop_indices:
            attr.data[i].color = color
    m.materials.clear()
    m.update()
bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(
    filepath=str(out/'NightWard.fbx'), object_types={'MESH'}, bake_anim=False,
    colors_type='LINEAR', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
    use_mesh_modifiers=False, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
)
