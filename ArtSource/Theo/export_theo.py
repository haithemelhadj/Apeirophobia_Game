"""Run blender -b Theo_NightPorter.blend --python-exit-code 1 -P export_theo.py from the source directory.
The body is exported at rest. Each action uses its Blender frame range including both endpoints.
"""
import bpy, sys
from pathlib import Path
from mathutils import Matrix
s=bpy.context.scene
if not bpy.app.background or Path(bpy.data.filepath).name!="Theo_NightPorter.blend":
    raise RuntimeError('Export Theo_NightPorter.blend in background mode')
out=Path(__file__).resolve().parents[2]/'Assets/Character/NightPorter'
if not out.is_dir():raise RuntimeError('Unity destination is missing')
rig=next(o for o in s.objects if o.type=='ARMATURE')
bpy.context.view_layer.objects.active=rig
rig.animation_data.action=None
for b in rig.pose.bones:b.matrix_basis=Matrix.Identity(4)
bpy.context.view_layer.update()
bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True)
for ob in s.objects:
    if ob.type!='MESH':continue
    ob.select_set(True)
    mesh=ob.data
    attr=mesh.color_attributes['ClothDye']
    for face in mesh.polygons:
        tint=mesh.materials[face.material_index].diffuse_color
        for idx in face.loop_indices:attr.data[idx].color=tint
    mesh.materials.clear()
    mesh.update()
common=dict(use_selection=True,add_leaf_bones=False,axis_forward='-Z',axis_up='Y',use_custom_props=False)
bpy.ops.export_scene.fbx(filepath=str(out/'TheoModel.fbx'),object_types={'MESH','ARMATURE'},bake_anim=False,colors_type='LINEAR',use_mesh_modifiers=False,**common)
if '--model-only' in sys.argv:
    print("Exported TheoModel with the existing bind pose")
else:
    bpy.ops.object.select_all(action='DESELECT')
    rig.select_set(True)
    for name in ['Idle','Walk','Run','Crouch','Sneak','Hesitate','Reach','Push','Pull','Climb','Squeeze']:
        action=bpy.data.actions['Theo_'+name]
        rig.animation_data.action=action
        s.frame_start,s.frame_end=map(int,action.frame_range)
        s.frame_set(s.frame_start)
        bpy.context.view_layer.update()
        bpy.ops.export_scene.fbx(filepath=str(out/('Porter_'+name+'.fbx')),object_types={'ARMATURE'},bake_anim=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=False,bake_anim_simplify_factor=0,bake_anim_step=1,**common)