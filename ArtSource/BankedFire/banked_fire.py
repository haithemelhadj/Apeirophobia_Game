"""Blender 5, run in background with --factory-startup --python banked_fire.py.
Export local origins for Unity, then lay out the inspection copy in metres.
"""
from pathlib import Path
import bpy,random,os
from mathutils import Vector
from math import sin,cos,pi
folder=Path(__file__).resolve().parent
dst=str(folder.parents[1]/"Assets"/"Art"/"RollCall"/"Ward")+os.sep
scene=bpy.data.scenes.new("The Banked Fire")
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

# Domed Scotch boiler and the radial firebox
box(0,.11,.245,3.15,1.138,.49,scale,.049)
box(0,.09,.49,3.26,1.202,.11,iron,.019)
spin((0,.87,1.99),[(1.526,0),(1.61,.08),(1.63,1.04),(1.617,1.14),(1.57,1.245),(1.446,1.35),(.97,1.457),(.52,1.49)],[dark,iron,trim,iron,scale,iron,iron],64,axe)
rim((0,-.316,1.99),1.585,.057,trim,axe,56)
rim((0,-.501,1.99),1.38,.025,trim,axe,56)
bolts(0,1.99,-.48,1.453,36,.044)
spin((0,-.54,1.79),[(.949,0),(.977,.12),(.951,.143),(.87,.172),(.804,.237),(.78,.268),(.636,.299)],[scale,trim,iron,scale,trim,iron],56,axe)
bolts(0,1.79,-.718,.882,22)
rim((0,-.82,1.79),.676,.029,copper,axe,44)
box(.0,-.848,1.79,.951,.051,.682,fire,.023)
for x in [-.514,.514]:box(x,-.879,1.79,.098,.108,.82,iron,.021)
for z in [1.411,2.169]:box(0,-.879,z,1.035,.109,.089,trim,.014)
for i in range(-4,5):box(i*.1,-.904,1.79,.044,.08,.727,scale)
for z in [1.49,2.12]:
 box(-.717,-.835,z,.394,.125,.099,trim,.022)
 rod((-.862,-.89,z-.099),(-.862,-.89,z+.099),.069,iron,14)
box(.67,-.884,1.79,.256,.099,.148,trim)
disc(.64,1.79,-.939,.073,.076,gold,12)
rod((.64,-1.008,1.79),(.94,-1.008,1.947),.035,iron)
rod((.848,-1.008,1.899),(1.097,-1.008,2.03),.051,wood)
for s in (-1,1):
 x=s*1.87
 bend([(x,-.16,.05),(x,-.16,3.356),(s*1.01,-.16,3.356),(s*1.01,-.16,2.902)],.128,copper)
 for z in [.18,.645,2.26,2.93]:band(x,-.16,z,.13)
 band(1.41*s,-.16,3.356,.13,(1,0,0))
 x=s*.584
 rod((x,.134,3.21),(x,.134,5.18),.242,scale,26)
 band(x,.134,3.74,.242);band(x,.134,4.5,.242)
for i in range(3):
 box(0,-.482,.186+.091*i,1.09,.058,.056,black)
# raised analogue gauge
bend([(.874,-.569,2.32),(1.125,-.79,2.32),(1.125,-.79,2.98)],.026,gold)
disc(1.125,2.878,-.721,.324,.182,iron)
disc(1.125,2.878,-.904,.288,.017,ash)
rim((1.125,-.919,2.878),.306,.032,gold)
for i in range(33):
 a=3.83-i*.144;r=.197 if i%4==0 else .228
 rod((1.125+r*cos(a),-.932,2.878+r*sin(a)),(1.125+.26*cos(a),-.932,2.878+.26*sin(a)),.008,red if i>25 else black,5)
disc(1.125,2.878,-.933,.034,.056,trim,12)
for z in [1.63,2.265]:disc(1.735,z,-.2,.104,.46,trim,12)
rod((1.735,-.647,1.63),(1.735,-.647,2.265),.062,fire)
for z in (1.611,1.719,2.185,2.291):band(1.735,-.647,z,.079)
for s in (-1,1):rod((1.735+s*.055,-.711,1.719),(1.735+s*.055,-.711,2.185),.012,gold)
finish("BankedFire")
rod((-.055,0,0),(.221,0,0),.014,black,7);finish("DialHand")
# A turnable spoked wheel and free-standing drain
for j in range(6):
 a=pi*j/3;rod((0,0,0),(.246*cos(a),0,.246*sin(a)),.018,red)
rim((0,0,0),.244,.033,ruby,axe,32);disc(0,0,.036,.069,.095,trim,18);disc(0,0,-.062,.042,.027,gold,6)
disc(.21,0,-.023,.023,.103,gold,12)
finish("DrainWheel")
bend([(0,0,.02),(0,0,1.459),(0,.9,1.459),(0,.9,3.92),(1.32,.9,3.92)],.112,copper)
for z in [.105,.223,.595,.927,1.19,1.423,2.03,3.462]:band(0,0 if z<1.275 else .9,z,.112)
disc(0,.752,-.043,.117,.178,iron,20);disc(0,.752,-.211,.084,.088,gold,14)
finish("Feed")
# loaded coal wagon with sloping sides and cast handprints
hopper=('42504a',.49,.34)
for s in (-1,1):
 for k in range(5):
  h=.343+.111*k
  box(0,s*(.372+k*.014),h,1.303+k*.067,.046,.116,hopper)
 box(0,s*.435,.865,1.662,.074,.064,trim)
 box(0,s*.437,.899,1.656,.072,.016,gold)
 box(0,s*.392,.302,1.38,.066,.09,scale)
 for k in [-1,1]:
  rod((k*.628,s*.402,.314),(k*.773,s*.475,.862),.043,iron)
  for j in range(4):
   rod((k*(.644+.036*j),s*(.388+.017*j),.395+.13*j),(k*(.644+.036*j),s*(.44+.017*j),.395+.13*j),.015,brass,7)
 box(s*.549,0,.266,.075,.97,.113,iron)
 for k in range(5):box(s*(.637+k*.034),0,.342+.111*k,.044,.743+k*.03,.111,hopper)
box(0,0,.247,1.481,.78,.084,wood)
box(0,0,.854,1.496,.794,.047,black)
bend([(-.696,-.231,.566),(-.896,-.231,.661),(-.896,.231,.661),(-.696,.231,.566)],.024,gold)
for j in range(9):
 for k in range(5):
  x=-.666+.164*j+random.uniform(-.04,.04);y=(k-2)*.148
  z=.874+.14*(1-abs(x))*(1-2*abs(y))
  r=random.uniform(.093,.142)
  spin((x,y,z),[(r*.7,-.086),(r,.01),(.64*r,random.uniform(.051,.115)),(.29*r,.121)],random.choice([black,('302b36',.24,.36),('181821',.16,.32)]),6,(random.uniform(-.57,.57),random.uniform(-.6,.6),1))
for s in (-1,1):
 x=.121*s;z=.59-s*.044
 disc(x,z,-.447,.062,.009,ash,9)
 for k in (-2,-1,0,1,2):
  t=.041 if k==s*2 else .096-.01*abs(k)
  rod((x+k*.021,-.455,z+.038),(x+k*.039+s*.012,-.472,z+.04+t),.012,ash,7)
finish("Handprints")
spin((0,0,0),[(.168,-.047),(.175,-.017),(.179,.038),(.167,.055),(.143,.06),(.13,.042),(.068,.037),(.061,.086),(.041,.09)],[iron,scale,trim,iron,copper,scale,iron,gold],28,axe)
for j in range(6):
 a=pi*j/3;disc(.109*cos(a),.109*sin(a),-.042,.013,.016,trim,6)
finish("CartWheel")

# rails and sleepers
for s in (-1,1):
 box(0,s*.443,.022,1,.087,.039,iron)
 box(0,s*.443,.049,1,.052,.019,trim)
 for i in (-.25,.25):
  box(i,s*.436,.015,.119,.29,.028,scale)
  for j in (-1,1):rod((i,s*.443+j*.083,.022),(i,s*.443+j*.083,.047),.022,trim,6)
finish("IronWay")
# brick bond and cut-stone ribs around the vault
brick=[('724330',.02,.24),('744739',.035,.27),('503832',.02,.32),('6b4036',.03,.3),('80513d',.04,.39)]
box(0,.075,2.677,3,.105,5.35,('443b36',.02,.25))
for j in range(29):
 width=3/8
 for k in range(8+j%2):
  l=max(-1.5,-1.5+(k-.5*(j%2))*width)
  u=min(1.5,-1.5+(k+1-.5*(j%2))*width)
  box((l+u)*.5,.01,.091+.184*j,u-l-.008,.062+random.random()*.014,.177,random.choice(brick),.009)
finish("StokeBrick")
for s in (-1,1):
 x=s*2.91
 for j in range(9):box(x,0,.175+j*.35,.396,.339,.343,random.choice(brick),.019)
 for z in [.139,2.99,3.158]:box(x,0,z,.512,.442,.144,trim,.017)
for i in range(26):
 a=pi/26*(i+.5);idx=len(V)
 box(0,0,0,.344,.355,.419,random.choice(brick),.023)
 for v in range(idx,len(V)):
  x,y,z=V[v];r=2.87+z
  V[v]=(r*cos(a)-x*sin(a),y,3.184+r*.696*sin(a)+x*cos(a)*.696)
finish("FurnaceVault")
# high, rounded basement window
box(0,.083,1.317,1.712,.17,2.682,scale)
for j in range(9):
 x=(j-4)*.172
 h=1.759+max(0,.784**2-x*x)**.5
 box(x,-.023,h*.5+.021,.167,.052,h,('77afce',1.47,.32))
 rod((x,-.104,0),(x,-.104,h+.07),.02,iron)
arc(0,1.798,-.101,.832,0,pi,iron,.099)
for z in (.06,.76,1.772):box(0,-.132,z,1.738,.096,.054,iron)
for s in (-1,1):box(.811*s,-.08,.899,.139,.152,1.834,iron)
box(0,-.122,.052,1.952,.459,.143,trim,.021)
finish("FanBars")
# enamelled pendant shade
rod((0,0,.194),(0,0,2.04),.014,black)
spin((0,0,0),[(.299,0),(.31,.016),(.311,.037),(.11,.155),(.063,.182),(.053,.235)],[gold,trim,iron,trim,scale],26)
spin((0,0,0),[(.036,-.072),(.07,-.033),(.062,.012)],fire,16)
finish("HearthShade")
# a curved supply main over a crawl opening
bend([(-1.88,0,.025),(-1.88,0,1.154),(1.88,0,1.154),(1.88,0,.025)],.195,copper)
for x in [-1.382,-.861,.861,1.382]:band(x,0,1.154,.198,(1,0,0))
for x in [-1.88,1.88]:band(x,0,.143,.195);band(x,0,.608,.195)
finish("CrawlMain")
# coal scuttle and shovel
spin((0,0,0),[(.212,0),(.258,.034),(.258,.083),(.3,.55),(.31,.572),(.31,.596),(.275,.594)],[dark,iron,green,trim,iron,black],20)
arc(0,.481,0,.282,0,pi,iron,.019)
box(.413,-.1,.169,.245,.06,.317,iron,.022)
rod((.413,-.111,.179),(.531,.046,1.245),.025,wood)
rim((.531,.046,1.273),.061,.018,iron,axe,14)
finish("StokerTools")
# paving in irregular fired stone blocks
box(0,0,-.089,3,2,.092,scale)
for j in range(5):
 for i in range(6+j%2):
  l=max(-1.5,-1.5+(i-.5*(j%2))*.5)
  u=min(1.5,-1.5+(i+1-.5*(j%2))*.5)
  box((l+u)*.5,(j-2)*.4,-.033,u-l-.006,.394,.064,random.choice([('625753',.08,.4),('62544b',.04,.33),('6a5448',.03,.37),('534745',.04,.38)]),.009)
finish("KilnFloor")

bpy.context.view_layer.update()
for o in scene.objects:o.select_set(True)
op=bpy.ops.export_scene.fbx
def pick(prop,x):return next(it.identifier for it in op.get_rna_type().properties[prop].enum_items if it.identifier==x)
op(filepath=dst+"BankedFire.fbx",use_selection=True,bake_anim=False,bake_space_transform=True,axis_forward=pick('axis_forward','-Z'),axis_up=pick('axis_up','Y'),apply_scale_options=pick('apply_scale_options','FBX_SCALE_ALL'),colors_type=pick('colors_type','SRGB'))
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
layout={"BankedFire":(0,0,0),"DialHand":(1.125,-.961,2.878),"Feed":(-2.53,-1.18,0),"DrainWheel":(-2.53,-1.5,.752),"Handprints":(-1.08,-2.5,.059),"CartWheel":(-.53,-2.94,.23),"IronWay":(-1.08,-2.5,0),"FurnaceVault":(0,1,0),"FanBars":(-4.1,.53,1.2),"StokeBrick":(0,1.5,0),"HearthShade":(-3.36,-.41,3.32),"CrawlMain":(4.21,0,0),"StokerTools":(2.26,-1.243,0),"KilnFloor":(-1,-2.5,0)}
for obj in scene.objects:
    obj.location=layout[obj.name]
    obj.data.materials.append(mat)
bpy.context.view_layer.update()
bpy.data.libraries.write(str(folder/"BankedFire.blend"),{scene},compress=True)
bpy.context.window.scene=old
print("saved",os.path.getsize(dst+"BankedFire.fbx"))