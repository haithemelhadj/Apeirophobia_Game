"""Run with Blender in background mode. Dimensions are metres, +X is the face."""
import bpy, bmesh, math
from math import pi, sin, cos
from pathlib import Path
from mathutils import Matrix,Vector
assert bpy.app.background
bpy.ops.wm.read_factory_settings(use_empty=True)
out=Path(__file__).resolve().parent
colors={'wood':'754326','rim':'3d241c','black':'1a1617','oak':'95623b','gold':'d59241','shine':'efbd67','ink':'24191b','paper':'ffe8b2','red':'a53122','blue':'22363a','patina':'7f4c26'}
materials={}
for name,hexval in colors.items():
    m=bpy.data.materials.new(name)
    m.diffuse_color=tuple((int(hexval[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
    m.metallic=1 if name in ('gold','shine','patina') else 0
    m.roughness=.39 if m.metallic else .72
    materials[name]=m
parts=[]
def add(ob,k,bevel=0):
    ob.data.materials.append(materials[k])
    if bevel:
        mod=ob.modifiers.new('Worn edge','BEVEL');mod.width=bevel;mod.segments=2
        bpy.ops.object.modifier_apply(modifier=mod.name)
    parts.append(ob)
def box(x,y,z,a,b,c,k,bevel=0,angle=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z))
    o=bpy.context.object;o.scale=(a,b,c)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    o.rotation_euler.x=angle
    add(o,k,bevel)
def disc(x,y,z,r,h,k,n=48,front=True):
    bpy.ops.mesh.primitive_cylinder_add(vertices=n,radius=r,depth=h,location=(x,y,z),rotation=(0,pi/2 if front else 0,0))
    add(bpy.context.object,k,min(.004,h*.19))
def ring(x,y,z,r,w,k):
    bpy.ops.mesh.primitive_torus_add(major_radius=r,minor_radius=w,major_segments=60,minor_segments=8,location=(x,y,z),rotation=(0,pi/2,0))
    add(bpy.context.object,k)
def ball(x,y,z,r,k):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=10,radius=r,location=(x,y,z));add(bpy.context.object,k)
def join(name,metal=False):
    bpy.ops.object.select_all(action='DESELECT')
    for ob in parts:ob.select_set(True)
    bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join()
    ob=bpy.context.object;ob.name=name;ob.data.name=name
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    m=ob.data
    while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
    uv=m.uv_layers.new(name='Planar')
    finish=m.uv_layers.new(name='FinishAO')
    dye=m.color_attributes.new(name='Age',type='FLOAT_COLOR',domain='CORNER')
    for p in m.polygons:
        mat=m.materials[p.material_index]
        axis=max(range(3),key=lambda i:abs(p.normal[i]))
        for j in p.loop_indices:
            x,y,z=m.vertices[m.loops[j].vertex_index].co
            uv.data[j].uv=((y,z),(x,z),(x,y))[axis]
            finish.data[j].uv=(2 if mat.metallic else 5,1)
            dye.data[j].color=mat.diffuse_color
    m.uv_layers.active_index=0;m.update();parts.clear()
    print(name,len(m.vertices))
def export(name):
    # Keep authoring files outside Assets and replace the existing FBX in place.
    unity = out.parents[1] / "Assets/Art/RollCall/Ward"
    if not unity.is_dir():
        raise FileNotFoundError(unity)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')),compress=True)
    for ob in bpy.context.scene.objects:
        ob.data.materials.clear();ob.data.update()
    bpy.ops.export_scene.fbx(filepath=str(unity/(name+'.fbx')),object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False,colors_type='LINEAR',bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL')
