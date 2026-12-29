"""Build the enamel service set with Blender 5 in background mode.

Run blender --background --factory-startup --python serving_hatch.py
The FBX uses mesh-local origins. The editable file lays out parts for inspection.
"""
from pathlib import Path
import bpy,random,os
from mathutils import Vector
from math import sin,cos,pi
folder=Path(__file__).resolve().parent
dst=str(folder.parents[1]/"Assets"/"Art"/"RollCall"/"Ward")+os.sep
scene=bpy.data.scenes.new("The serving hatch")
old=bpy.context.window.scene
bpy.context.window.scene=scene
random.seed(21)
V=[];F=[];M=[]
# colour, metal, smoothness
iron=('34464a',.74,.37); dark=('172325',.45,.36); copper=('a35a36',.74,.51); brass=('d7a258',.73,.57); green=('34655d',.25,.35); tile=('376461',.14,.51); chalk=('e2dcc0',.06,.62); blue=('204b63',.4,.56); red=('a33721',.53,.45); black=('16191a',.04,.26); warm=('ffac45',2.3,.42); wood=('724431',.02,.29)
def face(v,m):
 F.append(tuple(v));M.append(m)
def box(x,y,z,w,d,h,m,b=.008):
 # clipped corner rings, inset bevel
 r=min(b,w*.22,d*.22,h*.22);i=len(V)
 for k,(level,off) in enumerate([(-h/2,.7*r),(-h/2+r,0),(h/2-r,0),(h/2,.7*r)]):
  a=w*.5-off;c=d*.5-off;u=r-off
  V.extend([(x+X,y+Y,z+level) for X,Y in [(-a+u,-c),(a-u,-c),(a,-c+u),(a,c-u),(a-u,c),(-a+u,c),(-a,c-u),(-a,-c+u)]])
  if k:
   for j in range(8):
    s=i+(k-1)*8;v=s+j;n=s+(j+1)%8
    face([v,n,n+8,v+8],m)
 face(range(i+7,i-1,-1),m);face(range(i+24,i+32),m)
def spin(origin,profile,mat,n=20,axis=(0,0,1),closed=False):
 p=Vector(origin);rot=Vector(axis).to_track_quat('Z','Y').to_matrix();i=len(V)
 for r,h in profile:
  for k in range(n):
   t=k*2*pi/n;V.append(tuple(p+rot@Vector((r*cos(t),r*sin(t),h))))
 for j in range(len(profile) if closed else len(profile)-1):
  a=i+j*n;b=i+(j+1)%len(profile)*n
  for k in range(n):
   q=(k+1)%n;face([a+k,a+q,b+q,b+k],mat[min(j,len(mat)-1)] if type(mat)==list else mat)
 if not closed:
  end=i+(len(profile)-1)*n
  face(range(i+n-1,i-1,-1),mat[0] if type(mat)==list else mat)
  face(range(end,end+n),mat[-1] if type(mat)==list else mat)
def rod(a,b,r,m,n=10):
 v=Vector(b)-Vector(a);spin(a,[(r,0),(r,v.length)],m,n,v)
def rim(a,r,t,m,axis=(0,-1,0),n=24):
 spin(a,[(r+t*cos(q*pi/4),t*sin(q*pi/4)) for q in range(8)],m,n,axis,True)
def curve(coords,r,m,n=8):
 path=[Vector(p) for p in coords];i=len(V);u=None
 for j,p in enumerate(path):
  w=(path[min(len(path)-1,j+1)]-path[max(0,j-1)]).normalized()
  if u is None:u=w.orthogonal()
  v=w.cross(u).normalized();u=v.cross(w).normalized()
  for k in range(n):V.append(tuple(p+r*(u*cos(k*2*pi/n)+v*sin(k*2*pi/n))))
  if j:
   for k in range(n):
    a=i+(j-1)*n+k;b=i+(j-1)*n+(k+1)%n;face([a,b,b+n,a+n],m)
def finish(title):
 assert all(min(f)>=0 and max(f)<len(V) and len(set(f))==len(f) for f in F),title
 me=bpy.data.meshes.new(title);me.from_pydata(V,[],F);me.update()
 ob=bpy.data.objects.new(title,me);scene.collection.objects.link(ob)
 uv=me.uv_layers.new(name="Finish")
 enum=lambda prop,which:next(i.identifier for i in prop.enum_items if i.identifier==which)
 props=me.color_attributes.bl_rna.functions['new'].parameters
 attr=me.color_attributes.new(name='Wear',type=enum(props['type'],'BYTE_COLOR'),domain=enum(props['domain'],'CORNER'))
 uv=me.uv_layers["Finish"]
 for f,m in zip(me.polygons,M):
  color=[int(m[0][j:j+2],16)/255 for j in (0,2,4)]
  for k in f.loop_indices:
   attr.data[k].color_srgb=(*color,1)
   uv.data[k].uv=(m[1],m[2])
 assert not me.validate(verbose=True)
 print(title,len(me.vertices),flush=True)
 V.clear();F.clear();M.clear()
def plate(x,y,z,n=24):
 spin((x,y,z),[(.088,0),(.096,.002),(.12,.015),(.158,.034),(.163,.039),(.157,.044),(.142,.041),(.115,.023),(.088,.016)],[blue,chalk,chalk,blue,blue,chalk,chalk,chalk],n)
def stack(x,y,z,n):
 for i in range(n):
  spin((x+.004*sin(i),y,z+.027*i),[(.111,0),(.15,.017),(.156,.022),(.153,.026)], [chalk,blue,chalk],16)
 plate(x,y,z+n*.027,18)
def kettle(x,y,z):
 spin((x,y,z),[(.129,0),(.155,.021),(.16,.19),(.145,.225),(.113,.24),(.117,.26),(.139,.267),(.122,.287),(.045,.307),(.025,.333),(.044,.344),(.032,.374)],[blue,chalk,chalk,chalk,blue,blue,copper,copper,dark,brass,brass])
 curve([(x-.113,y,z+.058),(x-.199,y,z+.106),(x-.218,y,z+.21),(x-.276,y,z+.244)],.034,chalk)
 curve([(x+.132*cos(t*pi/14),y,z+.23+.24*sin(t*pi/14)) for t in range(15)],.014,iron)
 for s in (-1,1):rod((x+s*.133,y-.04,z+.218),(x+s*.133,y+.04,z+.218),.024,brass)
def wheel(x,y,z,r,mat):
 rim((x,y,z),r,.019,mat)
 for k in range(6):
  t=k*pi/3+.25;rod((x,y,z),(x+r*cos(t),y,z+r*sin(t)),.012,mat,7)
 rod((x,y+.125,z),(x,y-.028,z),.041,iron)
 rod((x,y-.025,z),(x,y-.046,z),.026,brass,6)
plate(0,0,0,32);finish("BlueRim")
kettle(0,0,0);finish("OldKettle")
stack(0,0,0,5);finish("MessStack")
# back panel and lift
box(0,.05,1.97,2.67,.14,3.94,iron,.026)
box(0,-.035,2.03,2.31,.06,1.84,black)
for k in range(6):
 box(0,-.101,2.63+.167*k,2.31,.075,.164,green,.015)
 box(0,-.147,2.57+.167*k,2.28,.038,.018,copper)
box(0,-.192,2.56,2.4,.153,.119,brass,.024)
box(0,-.166,2.489,2.1,.08,.037,warm)
for k in range(3):
 box(-.784+.784*k,-.058,.53,.74,.089,.88,green,.029)
 box(-.784+.784*k,-.113,.53,.65,.045,.779,iron,.024)
 box(-.784+.784*k,-.147,.83,.23,.049,.04,brass)
for z in (1.036,1.74):
 box(0,-.314,z,2.63,.682,.092,wood,.019)
 box(0,-.656,z,2.66,.046,.081,brass)
for s in (-1,1):
 x=s*1.232
 box(x,-.133,2.03,.195,.245,3.91,dark,.024)
 rod((x,-.315,.07),(x,-.315,3.77),.05,copper,16)
 for z in (.18,1.13,2.48,3.07,3.75):
  rod((x,-.315,z-.057),(x,-.315,z+.057),.072,brass,12)
 for k in range(8):
  z=.31+k*.426;rod((x-.077*s,-.23,z),(x-.077*s,-.266,z),.021,brass,6)
 wheel(x*.85,-.344,3.586,.197,brass)
 for j in (-1,1):
  xx=x*.85+.181*j
  rod((xx,-.341,2.57),(xx,-.341,3.59),.014,iron)
 box(x*.78,-.287,2.631,.185,.106,.192,dark)
 rod((x*.78,-.333,2.631),(x*.78,-.377,2.631),.037,brass,6)
box(0,-.186,3.97,2.8,.536,.153,iron,.034)
box(0,-.34,3.886,2.74,.29,.053,brass)
for j in range(5):box(0,-.108,3.568+.044*j,1.36,.084,.028,black)
for x in [-.832,-.483,.674]:stack(x,-.347,1.785,3 if x<0 else 5)
kettle(.11,-.357,1.79)
stack(-.77,-.434,1.082,6)
for x in (.44,.8):
 spin((x,-.363,1.082),[(.149,0),(.159,.03),(.162,.299),(.174,.313),(.169,.337),(.066,.369),(.035,.4)],[iron,copper,brass,iron,copper,black],20)
finish("ServiceLift")
# blue-green tile glaze with brass edging
box(0,.021,1.005,3,.04,2,iron)
for j in range(8):
 for i in range(10):
  box(-1.35+.3*i,0,.13+j*.25,.296,.033,.246,random.choice([tile,tile,('3c6663',.16,.5),('345a58',.15,.38),('406963',.15,.54)]),.007)
box(0,-.023,2.04,3,.105,.074,brass)
box(0,-.027,1.964,3,.101,.06,green)
box(0,-.029,.065,3,.116,.129,dark)
finish("BottleTile")
for i in range(2):
 z=3.86+.24*i;y=-.022
 rod((-1.5,y,z),(1.5,y,z),.055+i*.017,copper,14)
 for x in (-1.34,1.34):
  rod((x-.055,y,z),(x+.055,y,z),.09+i*.017,brass,14)
  box(x,y+.096,z,.087,.17,.334,iron)
finish("SteamMain")
for x in (-.242,.19):
 rod((x,0,.067),(x,0,4.75),.083,copper,16)
 for z in (.14,1.07,1.59,2.92,3.18,4.3):
  rod((x,0,z-.05),(x,0,z+.05),.119,iron,14)
  rod((x,0,z-.02),(x,0,z+.02),.125,brass,14)
wheel(-.242,-.19,1.33,.216,red)
rim((.19,-.15,2.31),.171,.033,brass)
rod((.19,-.17,2.31),(.19,-.06,2.31),.151,chalk,22)
rod((.19,-.19,2.31),(.252,-.19,2.408),.01,black)
for k in range(11):
 t=k*.42-.49
 rod((.19+.107*cos(t),-.18,2.31+.107*sin(t)),(.19+.136*cos(t),-.18,2.31+.136*sin(t)),.006,black,5)
finish("Pressure")
# low cart with open centre to vault along the same path
for z in (.174,.524):
 box(0,0,z,2.86,.792,.064,green,.023)
 for y in [-.382,.382]:box(0,y,z+.027,2.872,.035,.061,brass)
for s in (-1,1):
 x=s*1.382
 curve([(x,-.36,.105),(x,-.36,.781),(x,-.305,.86),(x,.305,.86),(x,.36,.781),(x,.36,.105)],.03,iron,10)
 rod((x,-.228,.86),(x,.228,.86),.038,wood)
 for y in [-.328,.328]:
  xx=x*.91
  rod((xx,y-.026,.086),(xx,y+.026,.086),.086,black,16)
  rod((xx,y-.03,.086),(xx,y+.03,.086),.051,brass,12)
  box(xx,y,.145,.046,.068,.115,iron)
  rod((x,y,.508),(x,y,.609),.046,copper)
for x in (-1.02,-.64,.71,1.08):stack(x,.035,.207,3)
finish("ServiceTrolley")
# caged wall lamps
box(0,.03,0,.163,.078,.505,iron,.024)
rod((0,0,.158),(0,-.283,.158),.041,brass)
spin((0,-.254,0),[(.09,-.168),(.128,-.14),(.104,-.118),(.101,.074),(.167,.088),(.101,.13),(.032,.15)],[iron,brass,warm,brass,copper,iron])
for k in range(6):
 t=k*pi/3
 rod((.106*cos(t),-.254+.106*sin(t),-.12),(.106*cos(t),-.254+.106*sin(t),.095),.009,dark)
rim((0,-.254,-.024),.114,.008,iron,(0,0,1))
finish("Bulkhead")
# Zinc table. The top of the rolled lip is the plate contact plane.
zinc=('93a39b',.51,.49)
box(0,0,.918,1.138,2.609,.079,iron,.024)
box(0,0,.948,1.15,2.617,.033,zinc,.014)
for s in (-1,1):
 box(s*.547,0,.872,.046,2.51,.085,green,.012)
 box(s*.572,0,.896,.008,2.553,.021,brass,.002)
 for j in range(6):
  rod((s*.55,-1.18+j*.472,.864),(s*.579,-1.18+j*.472,.864),.013,brass,7)
 for k in (-1,1):
  x=s*.417;y=k*1.157
  spin((x,y,0),[(.064,0),(.064,.044),(.047,.067),(.038,.169),(.051,.183),(.051,.217),(.037,.227),(.034,.697),(.069,.809),(.082,.849),(.08,.914)],[black,brass,iron,copper,brass,copper,green,iron,copper,iron],12)
  curve([(x,y,.664),(x,y-.112*k,.805),(x,y-.242*k,.879)],.021,brass)
 rod((-.414,s*1.157,.187),(.414,s*1.157,.187),.021,iron)
rod((0,-1.16,.187),(0,1.16,.187),.033,green)
finish("ZincTable")
for s in (-1,1):
 curve([(s*.202,.23,.018),(s*.178,.162,.409),(s*.173,.18,.554),(s*.189,.231,.907),(s*.154,.223,.987),(s*.09,.219,1.006),(0,.219,1.006)],.019,iron,10)
 curve([(s*.21,-.211,.016),(s*.184,-.17,.39),(s*.167,-.125,.435),(s*.171,.168,.417)],.02,iron,10)
 rod((s*.186,-.19,.224),(s*.186,.184,.224),.015,copper)
 for y in (-.21,.229):
  rod((s*.206,y,.001),(s*.206,y,.05),.026,black,10)
box(0,0,.45,.465,.462,.055,wood,.023)
box(0,.218,.856,.454,.057,.237,green,.022)
box(0,.249,.86,.41,.012,.184,iron,.004)
for s in (-1,1):
 for z in (.792,.931):
  rod((.178*s,.18,z),(.178*s,.264,z),.013,brass,8)
finish("CanteenSeat")
bpy.context.view_layer.update()
for o in scene.objects:o.select_set(True)
op=bpy.ops.export_scene.fbx
def pick(prop,x):return next(it.identifier for it in op.get_rna_type().properties[prop].enum_items if it.identifier==x)
op(filepath=dst+"ServingHatch.fbx",use_selection=True,bake_anim=False,bake_space_transform=True,axis_forward=pick('axis_forward','-Z'),axis_up=pick('axis_up','Y'),apply_scale_options=pick('apply_scale_options','FBX_SCALE_ALL'),colors_type=pick('colors_type','SRGB'))
mat=bpy.data.materials.new("Patina and enamel")
mat.use_nodes=True
nodes=mat.node_tree.nodes
links=mat.node_tree.links
surface=next(n for n in nodes if n.type=="BSDF_PRINCIPLED")
albedo=nodes.new("ShaderNodeVertexColor")
albedo.layer_name="Wear"
albedo.location=(-520,180)
links.new(albedo.outputs[0],surface.inputs["Base Color"])
uv=nodes.new("ShaderNodeUVMap")
uv.uv_map="Finish"
uv.location=(-760,-120)
channels=nodes.new("ShaderNodeSeparateXYZ")
channels.location=(-530,-140)
links.new(uv.outputs[0],channels.inputs[0])
links.new(channels.outputs[0],surface.inputs["Metallic"])
rough=nodes.new("ShaderNodeMath")
rough.operation=next(i.identifier for i in rough.bl_rna.properties["operation"].enum_items if i.identifier=="SUBTRACT")
rough.inputs[0].default_value=1
rough.location=(-310,-220)
links.new(channels.outputs[1],rough.inputs[1])
links.new(rough.outputs[0],surface.inputs["Roughness"])
layout={"ZincTable":(4,0,0),"CanteenSeat":(4,-1.68,0),"ServiceLift":(0,0,0),"Pressure":(2.2,0,0),"SteamMain":(-3.2,0,0),"BottleTile":(-3.2,0,0),"Bulkhead":(-3.2,0,2.7),"OldKettle":(-.87,-2,.56),"MessStack":(.97,-2,.56),"BlueRim":(0,-2,.56),"ServiceTrolley":(0,-2,0)}
for obj in scene.objects:
    obj.location=layout[obj.name]
    obj.data.materials.append(mat)
bpy.context.view_layer.update()
bpy.data.libraries.write(str(folder/"ServingHatch.blend"),{scene},compress=True)
bpy.context.window.scene=old
print("saved",os.path.getsize(dst+"ServingHatch.fbx"))