"""Blender 5, run in background with --factory-startup --python empty_lift.py.
Export local origins for Unity, then lay out the inspection copy in metres.
"""
from pathlib import Path
import bpy,random,os
from mathutils import Vector
from math import sin,cos,pi
folder=Path(__file__).resolve().parent
dst=str(folder.parents[1]/"Assets"/"Art"/"RollCall"/"Ward")+os.sep
scene=bpy.data.scenes.new("The Empty Lift")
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


brass=('ca8e49',.76,.49);sable=('201c1b',.36,.29);teal=('274341',.48,.29)
leather=('8d4322',.04,.34);edge=('b66a34',.08,.39);rope=('ae8056',.05,.24)
hide=('582e1e',.06,.34);glass=('ffbe67',2.38,.51);jade=('208958',1.78,.37)
# Cast driving sheave, grooved tyre and stepped hub
spin((0,0,0),[(1.17,-.14),(1.2,-.18),(1.37,-.18),(1.42,-.14),(1.42,-.09),(1.36,-.044),(1.36,.044),(1.42,.09),(1.42,.148),(1.38,.18),(1.21,.18),(1.17,.132)],[trim,iron,brass,trim,scale,iron,trim,gold,trim,iron,brass,trim],72,axe,True)
for i in range(8):
 a=i*pi/4
 c,s=cos(a),sin(a)
 k=len(V)
 box(.71,0,0,1.11,.165,.143,trim,.029)
 box(.69,-.075,0,1.04,.038,.067,brass)
 box(1.14,0,0,.134,.209,.223,iron,.021)
 for j in range(k,len(V)):
  x,y,z=V[j];V[j]=(c*x-s*z,y,s*x+c*z)
for r,y,w,m in [(.33,.15,.32,trim),(.305,-.17,.046,brass),(.251,-.216,.047,iron),(.167,-.263,.097,copper),(.122,-.36,.067,brass)]:
 disc(0,0,y,r,w,m,40)
bolts(0,0,-.264,.208,8,.024)
bolts(0,0,-.181,1.283,32,.034)
rim((0,-.182,0),1.224,.019,gold,n=72)
finish("Traction")
# Yoked oak platforms, hanging eye and load bars
for j in range(11):
 x=(j-5)*.236
 box(x,0,-.066,.232,1.42,.132,random.choice([wood,hide,('8f5130',.07,.24)]),.014)
 for y in [-.59,.59]:rod((x,y,0),(x,y,.006),.017,iron,6)
for y in [-.71,.71]:
 box(0,y,-.139,2.69,.089,.192,iron,.022)
 box(0,y,-.06,2.69,.104,.031,brass)
for x in [-1.24,1.24]:
 box(x,0,-.12,.146,1.56,.236,trim,.014)
 for y in [-.736,.736]:
  box(x,y,-.106,.174,.12,.212,brass,.023)
  disc(x,-.11,y-.062,.041,.02,scale,8)
  rod((x,y,.018),(x,.43,.413),.028,iron)
 spin((x,.43,0),[(.121,0),(.12,.076),(.083,.104),(.08,.211),(.044,.273),(.044,1.42),(.068,1.49),(.069,1.55)],[trim,brass,trim,brass,iron,brass,trim],14)
 for h in [.56,1.236,1.479]:band(x,.43,h,.046)
 rod((x,.43,1.5),(0,.43,1.938),.046,brass)
 disc(x,1.51,.527,.076,.192,trim,12);disc(x,1.51,.334,.038,.035,gold,8)
for z in [.32,.43]:rod((-1.25,.43,z),(1.25,.43,z),.021,trim)
box(0,.43,1.936,.238,.184,.183,trim,.024)
rim((0,.43,2.061),.096,.035,brass)
disc(0,1.937,.33,.045,.047,gold,6)
finish("Carrier")
# Load cable with a shallow helical lay, one metre long
rod((0,0,0),(0,0,1),.037,rope,12)
for j in range(3):
 curve([(.03*cos(i*.38+2.094*j),.03*sin(i*.38+2.094*j),i/68) for i in range(69)],.011,edge,5)
finish("Hawser")
# Cable passes over two idlers
for s in [-1,1]:
 x=s*2.818
 disc(x,0,.57,.198,.69,trim)
 disc(x,0,-.12,.154,.041,brass)
 disc(x,0,-.161,.088,.025,scale)
 box(x,.339,.559,.186,.152,1.25,iron)
 arc(x,0,0,.182,0 if s==1 else pi,pi/2,rope,.041)
 rod((x,0,.182),(s*.67,0,1.231),.041,rope)
arc(0,0,0,1.4,1.072,pi-1.072,rope,.041,36)
finish("Fairlead")
# The brake handle and mechanical quadrant
disc(0,.124,.086,.155,.196,trim)
disc(0,.124,-.111,.126,.044,brass)
disc(0,.124,-.158,.084,.02,iron)
box(0,0,.034,.46,.28,.066,iron,.011)
arc(0,.124,.082,.311,.57,2.57,brass,.021)
finish("Ratchet")
rod((0,0,0),(0,0,.57),.028,brass)
spin((0,0,.572),[(.037,-.063),(.049,-.042),(.067,-.029),(.076,.021),(.046,.064),(.009,.076)],[brass,trim,ruby,ruby,brass])
finish("BrakeArm")
# Calibrated slugs, carry loop, brass ribs
spin((0,0,0),[(.149,0),(.177,.029),(.175,.077),(.144,.086),(.127,.281),(.103,.31)],[iron,brass,trim,teal,brass],12)
arc(0,.305,0,.081,0,pi,iron,.022,12)
for z in [.132,.215]:rim((0,0,z),.139,.011,brass,(0,0,1),12)
disc(0,.172,-.13,.042,.017,gold,10)
finish("Ballast")
# Bent leather school bag and flap, saddle stitching, twin straps
box(0,0,.251,.666,.268,.478,hide,.052)
box(0,-.063,.25,.652,.223,.44,leather,.036)
box(0,-.186,.171,.532,.082,.228,edge,.029)
for x in [-.208,.208]:
 box(x,-.236,.16,.069,.026,.202,hide)
 for z in [.073,.12,.16]:disc(x,z,-.254,.008,.005,brass,8)
curve([(-.29,.074,.467),(-.42,.054,.364),(-.45,.064,.051),(-.39,.005,.004),(-.31,-.053,.091)],.023,hide)
box(0,0,.489,.596,.199,.018,sable)
finish("Satchel")
box(0,-.19,.383,.69,.093,.245,leather,.031)
box(0,-.042,.477,.688,.32,.081,edge,.033)
arc(0,.51,0,.121,0,pi,hide,.023)
for x in [-.208,.208]:
 box(x,-.239,.369,.069,.026,.249,hide)
 for s in [-1,1]:
  box(x+.049*s,-.271,.237,.016,.02,.114,gold)
  box(x,-.271,.237+.05*s,.112,.02,.014,brass)
 box(x,-.276,.252,.013,.018,.065,brass)
for i in range(29):box(-.302+i*.0216,-.239,.293,.011,.004,.004,ash,.001)
box(0,-.241,.39,.139,.026,.065,brass)
V[:]=[(x,y-.118,z-.477) for x,y,z in V]
finish("SatchelFlap")

# Dial reads platform separation. Inner teal band denotes matching deck heights.
disc(0,0,.21,.987,.285,iron,64)
disc(0,0,-.071,.898,.05,ash,64)
rim((0,-.117,0),.928,.058,brass,n=64)
for i in range(33):
 a=pi*(.03+.94*i/32)
 rod((.815*cos(a),-.129,.815*sin(a)),((.672 if i%4==0 else .74)*cos(a),-.129,(.672 if i%4==0 else .74)*sin(a)),.013,sable,6)
# Flush enamel on the face. A hollow torus segment exposed its open ends
# and intersected the face when viewed from either side of the gallery.
# Match EmptyLift's 67 degree sweep, 0.22 m tolerance and 1.6 m half-travel.
half_band=67*pi/180*.22/1.6
def enamel_sector(r0,r1,angle,depth,finish):
 start=len(V)
 for j in range(17):
  a=pi/2-angle+2*angle*j/16
  for r in (r0,r1):
   V.append((r*cos(a),-depth,r*sin(a)))
  if j:
   k=start+2*j
   face([k-2,k-1,k+1,k],finish)
enamel_sector(.512,.665,half_band+.023,.126,sable)
enamel_sector(.527,.651,half_band,.131,jade)
for x in [-.157,.157]:
 disc(x,-.364,-.129,.107,.019,trim,12)
bolts(0,0,-.176,.932,12,.028)
finish("HoistDial")
box(0,0,.266,.054,.034,.942,ruby,.012)
disc(0,0,.044,.12,.108,trim)
disc(0,0,-.066,.064,.039,gold)
finish("Pointer")
disc(0,0,.01,.083,.033,glass)
finish("TellTale")
# Riveted cover for maintenance staff
box(0,0,.492,1.585,.179,.973,teal,.037)
for z in [.085,.865]:box(0,0,z,1.627,.223,.085,trim)
for x in [-.706,.706]:
 box(x,0,.481,.09,.238,.964,iron)
 for j in range(5):disc(x,.084+.195*j,-.121,.029,.019,brass,8)
for j in range(6):
 box(0,-.11,.233+j*.094,.934,.058,.043,iron)
finish("Baffle")
# Sheet steel service door and illuminated porthole
box(0,.02,1.189,1.618,.24,2.379,teal,.06)
for x in [-.873,.873]:box(x,0,1.27,.151,.382,2.54,trim,.028)
box(0,0,2.478,1.776,.34,.151,trim,.026)
for y in [.134,2.246]:box(0,-.118,y,1.57,.04,.04,brass)
disc(0,1.544,-.109,.354,.078,glass,40)
rim((0,-.184,1.544),.366,.047,brass,n=40)
for w,h in [(.681,.028),(.028,.681)]:box(0,-.197,1.544,w,.04,h,iron)
for s in [-1,1]:
 for j in range(9):disc(.713*s,.257+j*.231,-.1,.025,.026,trim,8)
disc(-.53,.882,-.12,.082,.083,brass)
box(-.452,-.208,.891,.24,.048,.046,brass)
finish("Portlight")
spin((0,0,0),[(.037,-.077),(.121,-.028),(.137,.086),(.288,.071),(.291,.111),(.111,.219),(.067,.323),(.023,.34)],[glass,glass,ash,brass,trim,iron,trim])
rod((0,0,.29),(0,0,1.14),.018,scale)
finish("DropLight")
for x,r in [(-.726,.091),(-.485,.074),(0,.302),(.538,.159),(.807,.068)]:
 rod((x,0,-1),(x,0,11),r,random.choice([scale,iron,teal]))
 for i in range(4):band(x,0,i*3+random.random(),r)
finish("Headworks")
# Telescoping gangway
for i in range(16):
 x=(i-7.5)*.21
 box(x,0,-.042,.2,1.43,.084,wood,.011)
for y in [-.685,.685]:
 box(0,y,-.136,3.366,.099,.152,trim)
 for j in range(11):disc(-1.535+.308*j,-.13,y-.05,.022,.02,brass,6)
for x in [-1.466,0,1.466]:rod((x,.599,0),(x,.599,.69),.024,iron)
for z in [.346,.681]:rod((-1.474,.599,z),(1.474,.599,z),.023,brass)
finish("Transfer")
bpy.context.view_layer.update()
for o in scene.objects:o.select_set(True)
op=bpy.ops.export_scene.fbx
def pick(prop,x):return next(it.identifier for it in op.get_rna_type().properties[prop].enum_items if it.identifier==x)
op(filepath=dst+"EmptyLift.fbx",use_selection=True,bake_anim=False,bake_space_transform=True,axis_forward=pick('axis_forward','-Z'),axis_up=pick('axis_up','Y'),apply_scale_options=pick('apply_scale_options','FBX_SCALE_ALL'),colors_type=pick('colors_type','SRGB'))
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

layout={"Traction":(0,0,7.05),"Carrier":(-3,-.43,1.36),"Hawser":(-3,0,3.51),"Fairlead":(0,0,7.05),"Satchel":(3,-.35,4.56),"SatchelFlap":(3,-.232,5.037),"Ratchet":(-2.62,-.25,1.36),"BrakeArm":(-2.62,-.25,1.484),"Ballast":(-3.6,-.33,1.36),"HoistDial":(-4.5,1,4.5),"Pointer":(-4.5,.78,4.5),"TellTale":(-4.34,.84,4.136),"Baffle":(-5,.5,1.36),"Portlight":(5.34,.6,4.56),"DropLight":(5.34,.2,7.42),"Headworks":(-4.7,2,0),"Transfer":(0,3,2.96)}
for obj in list(scene.objects):
 obj.location=layout[obj.name]
 obj.data.materials.append(mat)
for name,pos in [("Carrier",(3,-.43,4.56)),("Hawser",(3,0,6.71))]:
 o=scene.objects[name].copy();scene.collection.objects.link(o);o.location=pos
scene.objects["Hawser"].scale.z=3.54
o.scale.z=.34
bpy.context.view_layer.update()
bpy.data.libraries.write(str(folder/"EmptyLift.blend"),{scene},compress=True)
bpy.context.window.scene=old
print("saved",os.path.getsize(dst+"EmptyLift.fbx"))
