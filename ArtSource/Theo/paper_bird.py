import bpy,math
from pathlib import Path
from mathutils import Vector
from math import pi
out=Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
palette={'hide':('5A3324',1),'ox':('823F25',1),'mould':('293B3E',1),'trim':('221D1C',1),'brass':('C68D49',2),'patina':('97703B',2),'cloth':('8D7962',0),'black':('15191D',6),'tag':('E7CC8F',0),'rust':('A84326',3)}
palette.update(paper=('FFE7B3',0),crease=('BD864E',0),tip=('FFF2CE',0),thread=('DB4423',3))
mats={}
for k,(col,idx) in palette.items():
    m=bpy.data.materials.new(k)
    m.diffuse_color=tuple((int(col[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
    m.metallic=float(idx==2);m.roughness=.39 if idx==2 else .62
    mats[k]=m
parts=[]
groups=[]
def piece(x,y,z,w,d,h,k,b=.006,angle=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z))
    ob=bpy.context.object;ob.scale=(w,d,h)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    ob.rotation_euler.z=angle
    mod=ob.modifiers.new("Soft edge","BEVEL");mod.width=min(b,min(w,d,h)*.41);mod.segments=3
    bpy.ops.object.modifier_apply(modifier=mod.name)
    ob.data.materials.append(mats[k]);parts.append(ob)
def pin(x,y,z,r=.011,k='brass'):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=10,ring_count=6,radius=r,location=(x,y,z))
    ob=bpy.context.object;ob.data.materials.append(mats[k]);parts.append(ob)
def join(name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    bpy.ops.object.join()
    o=bpy.context.object;o.name=name;o.data.name=name
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    m=o.data;m.uv_layers.clear() if hasattr(m.uv_layers,"clear") else None
    while len(m.uv_layers):m.uv_layers.remove(m.uv_layers[0])
    uv=m.uv_layers.new(name="Grain");finish=m.uv_layers.new(name="FinishAO")
    attr=m.color_attributes.new(name='Dye',type='FLOAT_COLOR',domain='CORNER')
    for p in m.polygons:
        mat=m.materials[p.material_index];idx=palette[mat.name][1]
        axis=max(range(3),key=lambda i:abs(p.normal[i]))
        for j in p.loop_indices:
            x,y,z=m.vertices[m.loops[j].vertex_index].co
            uv.data[j].uv=((y,z),(x,z),(x,y))[axis]
            finish.data[j].uv=(idx,min(1,.61+z*1.38))
            attr.data[j].color=mat.diffuse_color
    m.uv_layers.active_index=0
    m.update();groups.append(o);parts.clear()
    print(o.name,len(m.vertices))

def fold(points,shade):
    m=bpy.data.meshes.new("Fold")
    m.from_pydata(points,[],[list(range(len(points)))])
    o=bpy.data.objects.new("Fold",m)
    bpy.context.scene.collection.objects.link(o)
    m.materials.append(mats[shade]);parts.append(o)
def line(a,b,rad,k):
    a,b=Vector(a),Vector(b)
    bpy.ops.mesh.primitive_cylinder_add(vertices=7,radius=rad,depth=(b-a).length,location=(a+b)/2)
    o=bpy.context.object
    o.rotation_euler=(b-a).to_track_quat("Z","Y").to_euler()
    o.data.materials.append(mats[k]);parts.append(o)
nose=(0,-.115,.038);chest=(0,-.056,-.02);tail=(0,.17,.075)
for s in (-1,1):
    cheek=(s*.024,-.082,.045)
    back=(s*.033,.048,.02)
    fold([chest,cheek,nose],"crease")
    fold([cheek,nose,(0,-.117,.083),(0,-.151,.059)],"paper")
    fold([cheek,(0,-.117,.083),(0,-.053,.103)],"tip")
    fold([chest,cheek,(0,-.053,.103),back],"paper")
    fold([back,chest,tail],"crease")
    fold([back,tail,(0,.045,.062)],"paper")
    fold([chest,(0,.055,-.026),tail],"paper")
    tip=(s*.166,.092,.136)
    mid=(s*.083,.021,.045)
    fold([chest,tip,mid],"crease")
    fold([chest,(s*.02,-.052,.004),tip],"tip")
    fold([mid,tip,(s*.125,.128,.055)],"paper")
    fold([mid,back,(s*.125,.128,.055)],"tip")
    fold([mid,chest,back],"paper")
    pin(s*.016,-.093,.066,.004,"black")
    line((s*.01,-.018,-.014),(s*.017,-.004,.073),.004,"thread")
line((0,0,0),(.005,.008,-.069),.005,"thread")
line((.005,.008,-.069),(-.014,.035,-.128),.004,"thread")
line((.005,.008,-.069),(.024,.021,-.104),.004,"thread")
pin(0,0,.072,.011,'thread')
join("Paper bird")
line((0,0,.075),(0,0,2.46),.0037,"thread")
for i in range(3):pin(0,0,.165+i*.028,.009,'brass')
join("Cord")
# Small fragments caught beneath the drawer.
for i in range(3):
    piece(.04*(i-1),.384,.321+i*.005,.185,.066,.003,'paper',.002,-.18+.23*i)
piece(.013,.4,.339,.021,.076,.008,'thread',.002,-.12)
join("Note")
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'PaperBird.blend'),compress=True)
for ob in groups:
    ob.data.materials.clear()
    ob.data.update()
bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=str(out/'PaperBird.fbx'),object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False,colors_type='LINEAR')