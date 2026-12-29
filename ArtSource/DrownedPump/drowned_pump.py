"""Blender 5, run in background with --factory-startup --python drowned_pump.py.
Export local origins for Unity, then lay out the inspection copy in metres.
"""
from pathlib import Path
import bpy,random,os
from mathutils import Vector
from math import sin,cos,pi
folder=Path(__file__).resolve().parent
dst=str(folder.parents[1]/"Assets"/"Art"/"RollCall"/"Ward")+os.sep
scene=bpy.data.scenes.new("Drowned Pump Room")
old=bpy.context.window.scene
bpy.context.window.scene=scene
random.seed(23)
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

iron=('4b4240',.71,.35);scale=('272929',.54,.34);copper=('b76330',.75,.52);trim=('885238',.66,.4)
gold=('dd954b',.72,.56);ruby=('bc3122',.56,.4);fire=('ff8023',2.16,.4);ash=('ded3ac',.07,.24)
axe=(0,-1,0)
def disc(x,z,y,r,t,m,n=32):
 rod((x,y,z),(x,y-t,z),r,m,n)
def arc(x,z,y,r,start,end,m,t,n=24):
 curve([(x+r*cos(a),y,z+r*sin(a)) for a in [start+(end-start)*k/n for k in range(n+1)]],t,m)
def bolts(x,z,y,r,count,radius=.036):
 for j in range(count):
  a=2*pi*(j+.5)/count
  disc(x+cos(a)*r,z+sin(a)*r,y,radius,.033,trim if j%3 else gold,6)
def bend(points,r,m):
 pts=[Vector(p) for p in points];out=[pts[0]]
 for a,p,b in zip(pts,pts[1:],pts[2:]):
  rad=min((a-p).length*.47,(b-p).length*.47,r*2.22)
  v=p+(a-p).normalized()*rad;w=p+(b-p).normalized()*rad
  for j in range(7):
   q=j/6;out.append(v*(1-q)**2+p*(2*q*(1-q))+w*q*q)
 out.append(pts[-1]);curve(out,r,m,16)
def band(x,y,z,r,axis=(0,0,1)):
 spin((x,y,z),[(r,-.078),(r*1.22,-.067),(r*1.22,-.04),(r*1.16,-.035),(r*1.16,.035),(r*1.22,.04),(r*1.22,.067),(r,.078)],[trim,gold,trim,iron,trim,gold,trim],18,axis)

import math
# Riveted iron vessels with faded vitreous enamel, oxidised brass and mineral runs
teal=('307171',.42,.39);rimmed=('6a6650',.75,.48);verd=('437e77',.48,.36);zinc=('738887',.71,.52)
pipe=('836a46',.73,.51);deep=('25434a',.55,.28);cream=('e4debc',.07,.49)
spin((0,0,0),[(1.062,0),(1.123,.126),(1.132,.203),(1.073,.284),(1.073,3.916),(1.066,4.019),(1.038,4.136),(.958,4.27),(.829,4.401),(.645,4.529),(.401,4.608),(.264,4.632),(.218,4.71)],[deep,pipe,deep,teal,teal,teal,teal,teal,verd,verd,teal,deep],56)
for h in (.29,3.885):
 spin((0,0,h),[(1.072,-.09),(1.114,-.07),(1.11,.073),(1.073,.092)],[rimmed,deep,pipe],48)
 for i in range(26):
  a=i*pi/13;c=cos(a);s=sin(a)
  rod((1.1*c,1.1*s,h),(1.146*c,1.146*s,h),.026,rimmed,6)
for j in (-1,1):
 x=j*.78
 box(x,-.741,2.071,.067,.064,3.518,deep)
 for k in range(12):disc(x,.492+k*.283,-.776,.015,.017,rimmed,6)
for z,r in [(1.41,.361),(3.135,.274)]:
 disc(0,z,-1.007,r+.051,.15,deep)
 rim((0,-1.17,z),r,.041,pipe)
 bolts(0,z,-1.164,r,10,.017)
disc(0,1.41,-1.136,.322,.046,teal)
disc(0,3.135,-1.155,.239,.02,cream)
for i in range(29):
 a=pi*1.23-i*.158
 rod((.205*cos(a),-1.184,3.135+.205*sin(a)),((.151 if i%4==0 else .177)*cos(a),-1.184,3.135+(.151 if i%4==0 else .177)*sin(a)),.006,red if i>23 else black,5)
disc(0,3.135,-1.188,.03,.028,trim,12)
for k in range(21):
 x=random.uniform(-.28,.28)
 h=random.uniform(.14,.66)
 z=3.035-(.32**2-x*x)**.5
 y=-math.sqrt(1.074**2-x*x)
 rod((x,y,z),(x*.99,y-.004,z-h),random.uniform(.004,.012),random.choice([verd,('649289',.32,.32)]),5)
for h in (4.74,4.91):band(0,0,h,.222)
# Submerged skirt prevents an exposed seam at the lowest level
spin((0,0,0),[(1.077,-.387),(1.085,-.035),(1.071,.02)],deep,36)
finish('Cistern')
bend([(0,0,4.61),(0,0,5.63),(1.484,0,5.63),(1.484,0,6.89)],.191,pipe)
band(.813,0,5.63,.191,(1,0,0))
band(1.484,0,6.273,.191)
finish('Riser')
# Bent inlet returning through the tile wall from the brass handwheel
bend([(0,0,0),(.29,0,0),(.29,1.36,0),(.29,1.36,2.26)],.111,copper)
band(.29,.41,0,.113,(0,1,0));band(.29,1.36,1.64,.112)
finish('ValveReturn')
# Broken flange over the walkway
bend([(0,0,.152),(0,-.805,.152),(0,-.805,-.159)],.107,pipe)
band(0,-.485,.152,.11,(0,1,0))
rim((0,-.808,-.126),.118,.023,brass,(0,0,1))
finish('BleedElbow')
# Shoreline paving with anti-slip ribs
for i in range(8):
 box(0,-.144+i*.041,.007,1.822,.023,.026,deep,.004)
for s in (-1,1):box(s*.923,0,0,.047,.334,.043,rimmed)
finish("DrainMat")
bend([(-1.92,0,2.73),(0,0,2.73),(0,0,2.108),(1.92,0,2.108)],.111,pipe)
for x in (-.689,.689):band(x,0,2.73 if x<0 else 2.108,.114,(1,0,0))
finish('Crossfeed')
# cast windows with radial transoms
glass=('97cada',1.44,.23)
for i in range(13):
 x=(i-6)*.16
 h=3.58+math.sqrt(1.042**2-x*x)
 box(x,.008,h*.5,.161,.08,h,glass)
for x in (-1.046,1.046):
 box(x,-.039,1.81,.157,.196,3.62,deep)
 box(x,-.129,1.78,.035,.075,3.58,rimmed)
arc(0,3.58,-.031,1.05,0,pi,deep,.122,32)
arc(0,3.58,-.061,.327,0,pi,deep,.026)
for a in (pi*.222,pi*.5,pi*.778):
 rod((.314*cos(a),-.068,3.58+.314*sin(a)),(.984*cos(a),-.068,3.58+.984*sin(a)),.032,deep)
for x in (-.56,0,.56):box(x,-.058,1.79,.052,.063,3.58,deep)
for z in [1.106,2.45,3.58]:box(0,-.079,z,2.14,.093,.062,deep)
box(0,-.114,.024,2.401,.412,.151,deep)
finish("IntakeWindow")
# sectional steel bridge with perforations, stanchions and bronze top rail
for s in (-1,1):
 y=.573*s
 box(0,y,-.124,2.494,.115,.17,deep)
 box(0,y,-.033,2.494,.134,.049,zinc)
 for x in [-1.18,-.949,-.696,-.444,-.192,.061,.313,.566,.818,1.073]:
  rod((x,y,-.117),(x,y+s*.076,-.117),.019,pipe,7)
 for z in [.419,.818]:
  rod((-1.25,y,z),(1.25,y,z),.021 if z<.5 else .031,pipe,12)
 for x in [-1.197,0]:
  rod((x,y,-.186),(x,y,.824),.026,deep,12)
  for z in (.04,.418,.818):
   rod((x,y,z-.036),(x,y,z+.036),.044,pipe,12)
 for i in range(2):
  x=-1.196+.064*i
  box(x,y,-1.026,.069,.113,1.826,deep)
 box(-1.164,y,-1.874,.273,.242,.344,teal)
 rod((-.61,y,-.209),(-1.158,y,-.741),.046,deep)
for j in range(24):box((j-11.5)*2.5/24,0,-.037,.092,1.142,.068,random.choice([zinc,iron,rimmed]))
finish("Spillway")
for s in (-1,1):
 x=s*.307
 curve([(x,0,.018),(x,0,1.705),(x,.029,1.812),(x,.133,1.85),(x,.231,1.766),(x,.236,1.42)],.031,pipe,12)
 for z in (.164,1.208,1.528):band(x,0,z,.035)
for j in range(6):rod((-.307,0,.112+j*.214),(.307,0,.112+j*.214),.029,zinc,12)
finish("WetRungs")
# release cage
for s in (-1,1):
 x=.33*s
 rod((x,0,.02),(x,0,1.268),.028,pipe)
 band(x,0,.087,.046);band(x,0,1.204,.041)
box(0,0,1.268,.77,.125,.104,deep)
box(0,0,.076,.79,.227,.125,deep)
rim((0,0,1.46),.127,.029,pipe)
finish("FloatGuide")
spin((0,0,0),[(.112,-.155),(.227,-.087),(.248,0),(.218,.114),(.112,.166),(.047,.185)],[pipe,ruby,cream,ruby,pipe],24)
rim((0,0,0),.246,.019,brass,(0,0,1))
finish("Buoy")
rod((0,0,0),(0,0,.227),.037,trim)
box(0,0,.228,.32,.073,.066,ruby)
finish("LockPin")
# folded ivory bird, with wings raised
V.extend([(-.175,0,.012),(.116,0,.012),(-.033,-.057,.057),(-.033,.057,.057),(-.098,-.201,.162),(-.098,.201,.162),(.033,0,.045),(.096,0,.187),(.168,0,.142),(-.171,0,.133)])
for a,b,c in [(0,2,1),(0,1,3),(2,4,6),(3,6,5),(2,6,1),(3,1,6),(6,7,1),(7,8,1),(0,9,2),(0,3,9),(0,6,2),(0,3,6)]:
 face((a,b,c),cream)
 i=len(V);V.extend([V[a],V[c],V[b]])
 face((i,i+1,i+2),cream)
finish("PaperWake")
bpy.context.view_layer.update()
for o in scene.objects:o.select_set(True)
op=bpy.ops.export_scene.fbx
def pick(prop,x):return next(it.identifier for it in op.get_rna_type().properties[prop].enum_items if it.identifier==x)
op(filepath=dst+"DrownedPump.fbx",use_selection=True,bake_anim=False,bake_space_transform=True,axis_forward=pick('axis_forward','-Z'),axis_up=pick('axis_up','Y'),apply_scale_options=pick('apply_scale_options','FBX_SCALE_ALL'),colors_type=pick('colors_type','SRGB'))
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
layout={"ValveReturn":(-3,0,2.7),"BleedElbow":(0,-1,2),"DrainMat":(1,-3.8,.05),"Cistern":(0,0,0),"Riser":(0,0,0),"Crossfeed":(1.99,0,0),"IntakeWindow":(-2.5,1.1,1.12),"Spillway":(0,-2.41,1.49),"WetRungs":(-.59,-3.09,0),"FloatGuide":(2.46,-1,0),"Buoy":(2.46,-1,.54),"LockPin":(2.46,-1,.795),"PaperWake":(.276,-3.358,.24)}
for obj in scene.objects:
    obj.location=layout[obj.name]
    obj.data.materials.append(mat)
bpy.context.view_layer.update()
bpy.data.libraries.write(str(folder/"DrownedPump.blend"),{scene},compress=True)
bpy.context.window.scene=old
print("saved",os.path.getsize(dst+"DrownedPump.fbx"))
