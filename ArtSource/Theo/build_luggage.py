import bpy,math
from pathlib import Path
from mathutils import Vector
from math import pi
out=Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
palette={'hide':('5A3324',1),'ox':('823F25',1),'mould':('293B3E',1),'trim':('221D1C',1),'brass':('C68D49',2),'patina':('97703B',2),'cloth':('8D7962',0),'black':('15191D',6),'tag':('E7CC8F',0),'rust':('A84326',3)}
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
def case(base,skin,draw):
    z=base
    piece(0,0,z+.067,.79,.855,.112,'trim',.023)
    piece(0,0,z+.506,.798,.864,.11,skin,.024)
    piece(0,0,z+.445,.794,.863,.022,'trim')
    piece(0,-.188,z+.273,.78,.465,.35,skin,.016)
    for s in [-1,1]:
        piece(.326*s,.216,z+.271,.125,.415,.35,skin,.012)
        piece(.398*s,0,z+.28,.016,.792,.044,'trim')
        for a in [-1,1]:
            piece(.368*s,.4*a,z+.283,.063,.064,.445,'trim',.012)
            for h in [.093,.451]:
                piece(.368*s,.4*a,z+h,.078,.079,.092,'patina',.012)
                pin(.407*s,.406*a,z+h)
            piece(.3*s,.424*a,z+.28,.051,.023,.444,'ox')
            for h in [.125,.256,.405,.502]:pin(.30*s,.436*a,z+h)
        piece(s*.30,0,z+.56,.056,.837,.009,'trim')
        for h in [.13,.41]:
            piece(s*.399,0,z+h,.007,.70,.006,'cloth')
        piece(s*.399,0,z+.304,.017,.242,.117,'patina')
        piece(s*.41,0,z+.304,.008,.212,.089,'black')
        piece(s*.417,0,z+.304,.006,.186,.074,'cloth')
        for i in range(4):
            piece(s*.421,.061-.032*i,z+.31,.005,.009,.034+.009*(i%2),'trim')
    if not draw:piece(0,.223,z+.273,.534,.405,.34,skin,.012)
    else:piece(0,.235,z+.148,.535,.382,.102,skin,.012)
case(0,'mould',True)
piece(0,.433,.50,.105,.016,.094,'patina')
piece(0,.444,.50,.064,.005,.066,'black')
join('Steamer')
piece(0,.426,.313,.514,.026,.225,'ox',.011)
piece(0,.242,.21,.5,.37,.019,'trim')
piece(0,.052,.31,.5,.017,.207,'hide')
for s in [-1,1]:
    piece(.243*s,.242,.306,.018,.36,.202,'hide')
    piece(.102*s,.459,.381,.026,.063,.053,'patina')
    for h in [.239,.389]:pin(.228*s,.44,h)
piece(0,.485,.38,.229,.025,.026,'brass',.01)
piece(0,.446,.273,.138,.012,.043,'brass')
piece(0,.455,.273,.108,.005,.029,'tag')
for i in range(5):piece(.01*i-.03,.462,.275,.004,.005,.016,'black')
for i in range(4):piece(.013*i,.225,.24+i*.011,.287,.197,.01,'tag',.002,.15*i)
piece(.029,.226,.308,.037,.184,.025,'rust',.006,.25)
join('LetterDrawer')
piece(0,.462,.493,.047,.042,.023,'brass')
pin(0,.485,.493,.018)
join('Catch')
case(0,'hide',False)
join('Suitcase')
case(0,'ox',False)
join('Valise')
bpy.context.preferences.filepaths.save_version=0
for i,ob in enumerate(groups[3:]):ob.location.x=1.15+i*1.15
bpy.ops.wm.save_as_mainfile(filepath=str(out/'LostLetters.blend'),compress=True)
for ob in groups:
    ob.location.x=0
    ob.data.materials.clear()
    ob.data.update()
bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=str(out/'LostLetters.fbx'),object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False,colors_type='LINEAR')
