"""Blender 5, run in background with --factory-startup --python listening_wall.py.
Export local origins for Unity, then lay out the inspection copy in metres.
"""
from pathlib import Path
import bpy,random,os
from mathutils import Vector
from math import sin,cos,pi
folder=Path(__file__).resolve().parent
dst=str(folder.parents[1]/"Assets"/"Art"/"RollCall"/"Ward")+os.sep
scene=bpy.data.scenes.new("The Listening Wall")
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
hide=('582e1e',.06,.34);glass=('ffbe67',2.38,.51);jade=('39be87',1.78,.47)

# Bell, throat, rolled lip and concentric wear bands. All horn axes point into the playable aisle.
bronze=('9b562e',.68,.44);lead=('303533',.64,.35);oxide=('497164',.46,.31)
tube=('b5663a',.69,.47);light=('ffb448',2.33,.44);jade=('224843',.3,.51)
def bell():
 spin((0,0,0),[(.194,0),(.193,.092),(.201,.153),(.211,.231),(.243,.321),(.283,.428),(.381,.548),(.49,.624),(.566,.65),(.579,.676),(.566,.693),(.527,.682),(.469,.655),(.365,.589),(.261,.466),(.209,.358),(.173,.262),(.163,.138),(.154,.018)],[iron,brass,trim,tube,tube,bronze,brass,brass,gold,brass,gold,bronze,bronze,bronze,trim,hide,sable,sable],56,axe,True)
 disc(0,0,0,.163,.035,sable)
 rim((0,-.682,0),.561,.017,gold,n=56)
 for z,r in [(.18,.205),(.211,.209),(.533,.363)]:rim((0,-z,0),r,.009,brass,n=40)
 for k in range(8):
  a=k*pi/4
  curve([(r*cos(a),-y,r*sin(a)) for y,r in [(.17,.193),(.32,.242),(.427,.283),(.55,.385),(.63,.501),(.659,.552)]],.007,brass,5)
bell()
for k,(x,y,z) in enumerate(V):
 a=__import__('math').atan2(z,x)
 d=1+.042*cos(7*a+.31)*max(0,-y/.69)**4
 V[k]=(x*d,y,z*d)
finish("VoiceBell")
# Riser including a removable sleeve between two flanges.
def pipe(lower):
 bend([(0,0,0),(0,.556,0),(0,.556,.49)],.147,tube)
 band(0,.556,.377,.154)
 if lower:
  rod((0,.556,.451),(0,.556,.902),.151,bronze)
  band(0,.556,.63,.168)
 bend([(0,.556,.869),(0,.556,1.326),(.212,.556,1.518),(1.033,.556,1.79),(1.242,.556,2.117),(1.242,.556,2.083),(1.242,1.936,2.083)],.152,tube)
 for z in [.972]:
  x=0 if z<1 else 1.242
  band(x,.556,z,.164)
 band(.615,.556,1.651,.155,(.821,0,.272))
 for x,z in [(0,1.121),(1.242,2.09)]:
  box(x,1.26,z,.235,1.239,.09,lead)
  band(x,.556,z,.151)
  box(x,1.811,z,.406,.094,.262,trim)
  for s in [-1,1]:disc(x+s*.153,z,1.77,.031,.042,brass,6)
 # Dark throat at the two ends of the missing band
 if not lower:
  disc(0,0,.037,.241,.082,trim)
  rod((0,.556,.461),(0,.556,.471),.119,sable,20)
  rod((0,.556,.857),(0,.556,.873),.119,sable,20)
pipe(True)
finish("SoundLine")
pipe(False)
finish("SplitLine")
spin((0,0,0),[(.179,-.227),(.18,-.183),(.153,-.164),(.153,.14),(.182,.169),(.18,.224),(.117,.224),(.117,-.227)],[brass,gold,tube,brass,gold,trim,sable,trim],24,(0,0,1),True)
band(0,0,0,.169)
disc(0,0,-.17,.067,.046,brass,8)
finish("Ferrule")
# Curved transom, inset jamb and two-sided shutter
for x in [-.765,.765]:
 box(x,0,.823,.142,.27,1.66,iron,.034)
 for j in range(5):disc(x,.204+.319*j,-.141,.026,.023,brass,8)
arc(0,1.64,0,.764,0,pi,iron,.089,36)
arc(0,1.64,-.051,.778,0,pi,brass,.024,36)
for j in range(11):
 a=pi*(j+.5)/11
 disc(.765*cos(a),1.64+.765*sin(a),-.083,.032,.036,brass,8)
box(0,0,.033,1.689,.4,.067,trim)
finish("Architrave")
# Hinge on left side
for j in range(2):
 y=.072-j*.133
 k=len(V)
 pts=[(-.697,0),(.697,0)]+[(.697*cos(i*pi/32),1.64+.697*sin(i*pi/32)) for i in range(33)]
 V.extend([(x+.698,y,z) for x,z in pts])
 face(range(k,k+35) if j else range(k+34,k-1,-1),jade)
for j in range(35):
 n=(j+1)%35
 face((j,n,n+35,j+35),trim)
for z in [.271,1.268,1.755]:
 box(.116,-.097,z,.271,.081,.085,trim)
 rod((0,-.116,z-.1),(0,-.116,z+.1),.041,brass)
disc(.698,1.604,-.063,.362,.043,iron,44)
rim((.698,-.119,1.604),.363,.051,brass,n=44)
for a in range(12):
 q=a*pi/6
 disc(.698+.36*cos(q),1.604+.36*sin(q),-.165,.019,.022,trim,8)
box(.698,-.185,1.604,.025,.029,.693,trim)
box(.698,-.185,1.604,.693,.029,.025,trim)
disc(1.221,.88,-.087,.072,.071,brass)
box(1.155,-.173,.88,.212,.046,.048,brass)
box(.698,-.071,.889,.392,.037,.141,brass)
finish("EchoDoor")
disc(0,0,0,.313,.018,light,44)
finish("MilkGlass")
# Grille, grate and tread
box(0,0,0,1.39,.062,1.164,sable)
for z in [-.53,.53]:box(0,-.048,z,1.415,.074,.083,trim)
for j in range(-7,8):box(j*.092,-.033,0,.029,.075,1.052,iron)
finish("AirSlot")
for j in range(13):box((j-6)*.076,0,-.028,.049,.56,.049,lead)
for y in [-.284,.284]:box(0,y,-.038,1.057,.048,.061,brass)
finish("FloorGrid")
# stair and supports, 16 risers
for j in range(16):
 box(.125+j*.25,0,.16+j*.201,.284,1.504,.08,iron)
 box(.017+j*.25,0,.198+j*.201,.06,1.52,.012,brass)
for s in [-.69,.69]:
 for j in range(5):
  rod((j,s,j*.804),(j,s,.819+j*.804),.028,trim)
  band(j,s,.079+j*.804,.04)
 for z in [.419,.835]:rod((0,s,z),(4,s,3.216+z),.029,brass)
 rod((0,s,-.073),(4,s,3.143),.092,iron)
finish("Switchback")
for s in [-.704,.704]:
 box(0,s,-.139,2.70,.08,.191,iron)
 for j in range(11):disc(-1.251+.25*j,-.151,s-.052,.023,.023,brass,6)
 for x in [-1.32,0]:rod((x,s,0),(x,s,.683),.024,iron)
 for z in [.378,.681]:rod((-1.35,s,z),(1.35,s,z),.021,brass)
for j in range(18):box(-1.275+.15*j,0,-.048,.143,1.388,.088,lead)
finish("GratedWalk")

# Tunnel lining
for s in [-1,1]:
 box(s*.724,0,.311,.127,.312,.647,iron)
 for j in range(3):disc(s*.724,.134+j*.192,-.171,.026,.024,brass,8)
arc(0,.594,0,.703,0,pi,iron,.094,36)
arc(0,.594,-.046,.683,0,pi,brass,.026,36)
finish("CrawlArch")
# Glazed square tile field with worn patches and mineral streaks.
for j in range(8):
 for i in range(10):
  x=(i-4.5)*.27;z=(j+.5)*.27
  m=random.choice([jade,('28514c',.2,.55),('28504b',.27,.48),('2d564f',.22,.46),('345a55',.24,.52)])
  box(x,0,z,.265,.063,.265,m,.009)
  if random.random()<.13:
   for k in range(3):
    h=random.uniform(.012,.104)
    box(x+random.uniform(-.1,.1),-.032,z+.13-h/2,.012,.003,h,oxide,.001)
finish("GlazedBay")
# Ribbed supply trunk running across the crawl space
rod((0,-1.15,0),(0,1.15,0),.166,iron,22)
for y in [-1.015,-.356,.357,1.015]:band(0,y,0,.171,(0,1,0))
finish("ReturnMain")
# Three brass digits on the blank service plate
for x,v in [(-.097,'abcdef'),(0,'abged'),(.097,'abgcd')]:
 for label,(xx,zz,w,h) in zip('abcdefg',[(0,.045,.052,.01),(.026,.023,.011,.045),(.026,-.023,.011,.045),(0,-.045,.052,.01),(-.026,-.023,.011,.045),(-.026,.023,.011,.045),(0,0,.052,.009)]):
  if label in v:box(x+xx,0,zz,w,.013,h,sable,.002)
finish("RoomNumber")

# Wall sconces, foot rails and an iron steam return at the entrance.
spin((0,0,0),[(.086,-.265),(.171,-.222),(.162,-.196),(.14,-.168),(.134,.142),(.188,.158),(.181,.186),(.104,.243),(.061,.292),(.039,.339)],[iron,brass,lead,light,iron,brass,trim,iron,brass],18)
for i in range(8):
 a=i*pi/4
 rod((.161*cos(a),.161*sin(a),-.206),(.161*cos(a),.161*sin(a),.171),.012,trim,6)
rim((0,0,-.054),.158,.013,brass,(0,0,1))
rod((0,.062,.198),(0,.461,.198),.042,trim)
finish("CagedLamp")
for y in [-.039,.039]:box(0,y,-.127,2.696,.095,.204,lead,.016)
for i in range(10):disc((i-4.5)*.27,-.116,-.078,.023,.021,brass,8)
for x in [-1.345,.0]:
 rod((x,0,0),(x,0,.508),.023,trim)
 band(x,0,.062,.043)
 spin((x,0,.498),[(.012,-.04),(.046,-.033),(.05,.015),(.023,.046)],brass,10)
for z in [.196,.472]:rod((-1.35,0,z),(1.35,0,z),.019,brass)
finish("KickRail")
bend([(0,0,4.734),(0,0,2.873),(-.523,0,2.611),(-.523,0,1.572),(.096,0,1.242),(.096,0,-.408)],.119,trim)
for z,x in [(.325,.096),(1.06,.096),(1.799,-.523),(2.377,-.523),(3.121,0),(4.273,0)]:band(x,0,z,.136)
for j in range(2):
 x=-.771-.166*j
 rod((x,0,0),(x,0,5),.061,lead)
 for z in [.366,1.336,2.616,3.948]:band(x,0,z,.066)
finish("SteamLeg")
# Return valve backing and small line visible above the plate.
bend([(0,0,-.724),(0,0,.19),(.252,0,.404),(.252,0,2.872)],.057,trim)
for z in [.61,1.021,2.432]:band(.252,0,z,.068)
disc(0,0,.058,.144,.194,iron)
rim((0,-.145,0),.12,.021,brass)
finish("ValveStem")


bpy.context.view_layer.update()
for o in scene.objects:o.select_set(True)
op=bpy.ops.export_scene.fbx
def pick(prop,x):return next(it.identifier for it in op.get_rna_type().properties[prop].enum_items if it.identifier==x)
op(filepath=dst+"ListeningWall.fbx",use_selection=True,bake_anim=False,bake_space_transform=True,axis_forward=pick('axis_forward','-Z'),axis_up=pick('axis_up','Y'),apply_scale_options=pick('apply_scale_options','FBX_SCALE_ALL'),colors_type=pick('colors_type','SRGB'))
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


layout={"CagedLamp":(8.91,-.71,1.51),"KickRail":(-5.4,-3.1,0),"SteamLeg":(-4.88,-1,0),"ValveStem":(4.454,-.32,3.921),"VoiceBell":(-2.7,-1.86,.912),"SoundLine":(-2.7,-1.86,.912),"SplitLine":(2.7,-1.86,.912),"Ferrule":(2.7,-1.304,1.576),"Architrave":(-1.458,0,3.216),"EchoDoor":(-2.156,0,3.216),"MilkGlass":(1.242,-.126,4.82),"GlazedBay":(-2.7,.262,0),"Switchback":(4.95,-1.03,0),"CrawlArch":(7.75,-.63,0),"AirSlot":(7.75,.22,.59),"GratedWalk":(-1.458,-.798,3.216),"ReturnMain":(6.52,-1.09,1.154),"FloorGrid":(-2.7,-2.45,0),"RoomNumber":(3.942,-.103,4.105)}
for obj in list(scene.objects):
 obj.location=layout[obj.name]
 obj.data.materials.append(mat)
def repeat(name,d):
 o=scene.objects[name].copy();scene.collection.objects.link(o);o.location.x+=d
for i in (1,2):
 for name in ["VoiceBell","Architrave","EchoDoor","GratedWalk","FloorGrid"]:repeat(name,2.7*i)
repeat("SoundLine",2.7)
for i in range(4):
 for j in range(3):
  if i==0 and j==0:continue
  o=scene.objects["GlazedBay"].copy();scene.collection.objects.link(o);o.location+=Vector((2.7*i,0,2.16*j))
bpy.context.view_layer.update()
bpy.data.libraries.write(str(folder/"ListeningWall.blend"),{scene},compress=True)
bpy.context.window.scene=old
print("saved",os.path.getsize(dst+"ListeningWall.fbx"))
