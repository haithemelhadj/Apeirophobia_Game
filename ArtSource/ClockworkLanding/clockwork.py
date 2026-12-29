"""Blender 5, run in background with --factory-startup --python clockwork.py.
Export local origins for Unity, then lay out the inspection copy in metres.
"""
from pathlib import Path
import bpy,random,os
from mathutils import Vector
from math import sin,cos,pi
folder=Path(__file__).resolve().parent
dst=str(folder.parents[1]/"Assets"/"Art"/"RollCall"/"Ward")+os.sep
scene=bpy.data.scenes.new("The Clockwork Landing")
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


# Screen horizontal, recess depth, height. Unity maps these to +Z, -X, +Y.
from math import radians
lead=('303533',.64,.35);jade=('2f5349',.42,.46);umber=('603b25',.56,.28); aged=('ae7139',.77,.39);blueiron=('344151',.72,.33)
parchment=('efc177',.12,.42); ink=('291919',.32,.31); signal=('ffcc74',2.36,.35)
def anglebox(x,y,z,w,d,h,m,q):
 start=len(V);box(x,y,z,w,d,h,m)
 for k in range(start,len(V)):
  a,b,c=V[k];V[k]=(a*cos(q)+c*sin(q),b,c*cos(q)-a*sin(q))
def wheel(r,n):
 # Cast teeth, turned rims and recessed web.
 rim((0,0,0),.87*r,.095*r,aged,n=n*2)
 rim((0,-.079*r,0),.887*r,.016*r,brass,n=n*2)
 for i in range(n):
  anglebox(0,0,.969*r,2.94*r/n,.126*r,.14*r,aged,2*pi*i/n)
 for i in range(6):
  anglebox(0,0,.48*r,.082*r,.101*r,.75*r,trim,i*pi/3)
  anglebox(0,-.052*r,.48*r,.035*r,.023*r,.75*r,brass,i*pi/3)
 disc(0,0,.145*r,.198*r,.295*r,aged)
 rim((0,-.146*r,0),.155*r,.022*r,gold)
 disc(0,0,-.143*r,.103*r,.089*r,scale,8)
wheel(1.126,32);finish("GreatWheel")
wheel(.704,20);finish("Idler")
disc(0,0,.71,2.712,.693,iron,112)
disc(0,0,.014,2.43,.065,parchment,112)
for r,t,y,m in [(2.696,.054,0,brass),(2.59,.093,-.02,umber),(2.497,.047,-.061,gold),(2.435,.05,-.086,ink),(2.39,.014,-.068,aged),(2.044,.007,-.065,aged),(.614,.009,-.065,aged)]:
 rim((0,y,0),r,t,m,n=112)
bolts(0,0,-.105,2.589,36,.047)
for j in range(60):
 q=pi*j/30;large=j%5==0
 anglebox(0,-.076,2.14 if large else 2.236,.073 if large else .029,.024,.394 if large else .184,ink,q)
 if large:disc(1.837*sin(q),1.837*cos(q),-.068,.041,.028,aged,12)
disc(0,0,-.06,.336,.126,trim,44);rim((0,-.18,0),.301,.039,brass)
finish("DialPlate")
def hand(length,width,m):
 start=len(V)
 profile=[(-width*.32,-.61),(-width,-.324),(-width*.49,length*.67),(0,length),(width*.49,length*.67),(width,-.324),(width*.32,-.61)]
 for y in [0,-.078]:V.extend([(x,y,z) for x,z in profile])
 face(range(start,start+7),m);face(range(start+13,start+6,-1),m)
 for k in range(7):
  a=start+k;b=start+(k+1)%7;face((a,a+7,b+7,b),m)
 box(0,-.084,length*.398,.021,.009,length*.841,gold)
 disc(0,0,-.076,width*1.62,.084,brass)
 disc(0,0,-.152,width,.039,iron,10)
hand(1.72,.132,ink);finish("HourSpade")
hand(2.221,.101,ruby);finish("MinuteSpade")
rod((0,0,0),(0,0,-5.609),.068,aged,16)
for z in [-1,-4.75,-5.03]:band(0,0,z,.106)
spin((0,0,-5.65),[(.36,-.158),(.571,-.126),(.641,-.044),(.641,.044),(.594,.101),(.502,.218),(.296,.297),(.104,.352)],[trim,brass,aged,gold,aged,aged,brass],56,axe)
disc(0,-5.65,-.349,.089,.063,iron,8)
finish("PendulumBob")

# Modular flanged landings, nosings, handrails and forged stanchions.
def guard(x,y,z):
 rod((x,y,z),(x,y,z+.9),.026,aged)
 for k in [.067,.44,.869]:band(x,y,z+k,.042)
def rail(x,y,z,end,rise,n):
 for j in range(n+1):guard(x+(end-x)*j/n,y,z+rise*j/n)
 for t in [.44,.881]:rod((x,y,z+t),(end,y,z+t+rise),.029,brass)
def stringer(x,y,z,end,rise):
 length=((end-x)**2+rise**2)**.5
 i=len(V);box(0,0,0,length,.116,.21,iron,.025)
 for j in range(round(length/.31)):disc(-length*.5+.155+j*.31,0,-.057,.028,.019,trim,7)
 for k in range(i,len(V)):
  a,b,c=V[k];V[k]=((x+end)/2+(a*(end-x)-c*rise)/length,y+b,z+rise*.5+(c*(end-x)+a*rise)/length)
for i in range(22):
 x=(i+.5)*6.7/22;z=(i+1)*3.08/22
 box(x,0,z-.052,.318,1.48,.104,iron,.012)
 box(x-.123,0,z,.059,1.46,.013,aged)
for y in [-.696,.696]:
 rail(0,y,0,6.7,3.08,6);stringer(0,y,-.117,6.7,3.08)
finish("GrandFlight")
for j in range(7):
 for k in range(3):
  box(-1.8+.6*j,-1.14+k*1.14,-.073,.594,1.135,.146,random.choice([lead,iron,scale]),.014)
for y in [-1.68,1.68]:stringer(-2.1,y,-.176,2.1,0)
for x in [-1.78,1.78]:
 box(x,0,-.27,.202,3.4,.29,iron)
 for side in [-1,1]:
  rod((x,0,-1.24),(x,side*1.47,-.31),.082,trim)
finish("RivetDeck")
rail(-2.1,0,0,2.1,0,3);finish("LandingRail")
for x in [-.142,.142]:box(x,0,0,.055,.51,13.6,iron)
box(0,0,0,.273,.12,13.6,scale)
for j in range(12):
 z=-6.23+j*1.12;box(0,0,z,.412,.57,.151,trim)
 for x in [-.127,.127]:disc(x,z,-.283,.042,.029,brass,8)
finish("PierColumn")
for j in range(2):
 x=j*.564;r=.186 if j else .287
 rod((x,0,-6.8),(x,0,6.8),r,trim if j else blueiron,20)
 for z in [-5.52,-3.08,-1.25,.49,3.19,5.612]:band(x,0,z,r)
finish("Risers")

# Square cheek pieces, sprung door with an external right hinge.
box(0,.278,1.26,2.246,.38,2.86,scale,.046)
for x in [-.864,.864]:
 box(x,0,1.27,.197,.285,2.54,iron,.043)
 box(x*.917,-.147,1.245,.037,.036,2.49,brass)
 for j in range(7):disc(x,.17+j*.357,-.143,.036,.028,aged,7)
box(0,0,2.516,1.94,.29,.176,iron,.038)
box(0,-.153,2.448,1.604,.029,.042,brass)
for x in [-.87,-.64,.64,.87]:disc(x,2.511,-.15,.032,.021,aged,8)
box(0,-.054,.028,1.699,.5,.058,brass)
finish("Threshold")
box(-.759,0,1.235,1.51,.142,2.394,jade,.04)
box(-.759,-.073,1.24,1.367,.022,2.245,('3d5149',.39,.32),.021)
for x in [-1.444,-.074]:
 for i in range(8):disc(x,.153+i*.304,-.076,.019,.018,aged,7)
for z in [.318,1.254,2.087]:
 box(-.094,-.092,z,.319,.089,.105,trim)
 rod((0,-.116,z-.127),(0,-.116,z+.127),.046,brass)
disc(-.759,1.615,-.086,.396,.052,iron,48)
disc(-.759,1.615,-.137,.316,.009,signal,48)
rim((-.759,-.144,1.615),.36,.049,brass,n=44)
bolts(-.759,1.615,-.187,.36,12,.023)
box(-.759,-.169,1.615,.029,.046,.657,trim)
box(-.759,-.169,1.615,.657,.046,.029,trim)
box(-1.322,-.107,.797,.13,.059,.311,aged,.022)
disc(-1.322,.832,-.113,.051,.121,brass)
box(-1.213,-.251,.832,.261,.061,.056,brass)
finish("SpringDoor")
box(0,0,1.216,1.548,.028,2.415,('ffb35b',1.46,.51))
finish("LightWell")

# Damp tread and separate heel. Uneven brass-coloured reflected edge.
wet=('111a1c',.22,.93)
for r,h,x in [(.089,.114,.051),(.076,.061,-.099)]:
 start=len(V);spin((x,0,.002),[(r,.001),(r,.005),(r*.872,.009)],[wet,('887250',.41,.92),wet],16)
 for k in range(start,len(V)):
  a,b,c=V[k];V[k]=(x+(a-x)*h/r,b*.813,c)
for j in range(3):box(.021+.038*j,0,.011,.015,.107,.004,scale,.002)
finish("WetSole")



bpy.context.view_layer.update()
for o in scene.objects:o.select_set(True)
op=bpy.ops.export_scene.fbx
def pick(prop,x):return next(it.identifier for it in op.get_rna_type().properties[prop].enum_items if it.identifier==x)
op(filepath=dst+"ClockworkLanding.fbx",use_selection=True,bake_anim=False,bake_space_transform=True,axis_forward=pick('axis_forward','-Z'),axis_up=pick('axis_up','Y'),apply_scale_options=pick('apply_scale_options','FBX_SCALE_ALL'),colors_type=pick('colors_type','SRGB'))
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



emission=nodes.new("ShaderNodeMath")
emission.operation=next(i.identifier for i in emission.bl_rna.properties["operation"].enum_items if i.identifier=="GREATER_THAN")
links.new(channels.outputs[0],emission.inputs[0])
emission.inputs[1].default_value=1.2
links.new(albedo.outputs[0],surface.inputs["Emission Color"])
links.new(emission.outputs[0],surface.inputs["Emission Strength"])
emission.location=(-310,-430)
def place(name,x,y,z,turn=0,tilt=0):
 o=scene.objects[name]
 if o.data.materials:
  o=o.copy();scene.collection.objects.link(o)
 else:o.data.materials.append(mat)
 o.location=(x,y,z);o.rotation_euler=(0,radians(tilt),radians(turn))
for name,y,t in [('DialPlate',3.5,0),('HourSpade',3.27,-58),('MinuteSpade',3.06,56),('PendulumBob',3.85,-7)]:place(name,0,y,9.446,tilt=t)
place('GreatWheel',2.94,3.88,8.276);place('Idler',3.42,3.88,10.032)
for i in range(4):
 sign=(-1)**i;z=i*3.08;x=5.45*sign
 place('RivetDeck',x,0,z);place('LandingRail',x+.48*sign,1.61,z)
 list(scene.objects)[-1].scale.x=.77
 place('Threshold',x,1.41,z);place('SpringDoor',x+.759,1.275,z);place('LightWell',x,1.401,z)
 if i<3:place('GrandFlight',sign*3.35,1.48,z,180 if sign==1 else 0)
for x in [-5.45,-1.675,1.675]:
 place('RivetDeck',x,0,0)
 if abs(x)<3: list(scene.objects)[-1].scale.x=3.35/4.2
for x in [-7.04,7.04]:
 place('PierColumn',x,1.952,4.58);place('Risers',x,2.814,4.82)
for i in range(14):place('WetSole',-2+i*.5,-.43+.114*(-1)**i,0)
bpy.context.view_layer.update()
bpy.data.libraries.write(str(folder/"ClockworkLanding.blend"),{scene},compress=True)
bpy.context.window.scene=old
print("saved",os.path.getsize(dst+"ClockworkLanding.fbx"))
