"""Lantern Keeper | Blender 5.0 | Run with Blender --python build_keeper.py.
All coordinates in metres. Front faces -Y. Outputs live next to this script.
"""
import bpy as b, numpy as np, os
from math import sin,cos,tau,pi,radians,sqrt
from mathutils import Vector as V
out=os.path.dirname(__file__)
def path(file): return os.path.join(out,file)
scene=b.data.scenes.new("After closing.001")
b.context.window.scene=scene
def enum(op,prop,name):
    return next(i.identifier for i in op.get_rna_type().properties[prop].enum_items if i.identifier.lower()==name.lower())
def link(obj):
    scene.collection.objects.link(obj)
    return obj

# Seamless wax bloom, ground-in dust, scuffs and cloth pores
N=1024
y,x=np.mgrid[0:N,0:N]/N
rng=np.random.default_rng(132)
def cloud(n,m):
    a=rng.normal(size=(n,m))
    i,j=(y*n).astype(int),(x*m).astype(int)
    s,t=y*n-i,x*m-j
    s,t=s*s*(3-2*s),t*t*(3-2*t)
    row=lambda k:a[k,j]*(1-t)+a[k,(j+1)%m]*t
    return row(i)*(1-s)+row((i+1)%n)*s
def texture(name,channels):
    im=b.data.images.new(name,N,N,alpha=True)
    cs=im.colorspace_settings
    # Non-color data is written directly, including packed gloss in alpha.
    cs.name=next(i.name for i in cs.bl_rna.properties["name"].enum_items if 'non-color' in i.name.lower()) if len(cs.bl_rna.properties["name"].enum_items) else cs.name
    im.pixels.foreach_set(np.clip(np.stack(channels,-1),0,1).astype(np.float32).ravel())
    im.filepath_raw=path(name+".png")
    im.save()
    return im
grain=cloud(512,512)*.45+rng.normal(size=x.shape)*.42
patina=cloud(6,6)*.65+cloud(17,17)*.48+cloud(43,40)*.35+cloud(92,99)*.27
scratch=np.maximum(0,cloud(32,650)-1.45)
wear=np.clip((patina+.42*grain+.5*scratch-1.05)*1.4,0,1)
value=.705+patina*.087+.066*grain+.15*scratch
ones=np.ones_like(x)
dye=texture("KeeperGrain",[value+.26*wear,value+.045*wear,value-.14*wear,ones])
gloss=.74-.1*patina-.18*wear+.06*grain
mask=texture("KeeperMask",[.92*ones-.45*wear,gloss,gloss,gloss])
h=.14*grain+.12*patina+.3*scratch+.2*wear
u,v=[np.roll(h,1,k)-np.roll(h,-1,k) for k in (1,0)]
mag=.5/np.sqrt(1+u*u+v*v)
normal=texture("KeeperNormal",[.5+mag*u,.5+mag*v,.5+mag,ones])
# Descriptive material names are also used as the Unity import map.
palette={
    "Storm":("324354",.09,.47),"Patrol":("263649",.06,.39),
    "Lapels":("1B2330",.07,.42),"Abraded":("866142",.21,.34),
    "Hide":("503329",.08,.52),"Glove":("342724",.06,.46),
    "Rubber":("18191e",.03,.32),"Brass":("d49b52",.81,.69),
    "Iron":("52413a",.62,.53),"Flesh":("cd8560",0,.32),
    "Blush":("ac5c45",0,.31),"Shadow":("421f1c",0,.27),
    "Stubble":("746357",0,.18),"Wick":("ffcb64",0,.61)}
mats={}
for label,(hexcol,metal,smooth) in palette.items():
    m=b.data.materials.new("LK_"+label+".001")
    m.use_nodes=True
    tree=m.node_tree
    bs=next(n for n in tree.nodes if n.type=="BSDF_PRINCIPLED")
    color=[(int(hexcol[k:k+2],16)/255)**2.2 for k in (0,2,4)]+[1]
    m.diffuse_color=color
    inputs=bs.inputs
    inputs["Base Color"].default_value=color
    inputs["Metallic"].default_value=metal
    inputs["Roughness"].default_value=1-smooth*.74
    if label=="Wick":
        inputs["Emission Color"].default_value=color
        inputs["Emission Strength"].default_value=5
    else:
        def node(kind,x,y):
            n=tree.nodes.new('ShaderNode'+kind)
            n.location=(x,y)
            return n
        def tex(pic,y):
            n=node('TexImage',-940,y)
            n.image=pic
            return n
        wire=tree.links.new
        mul=node('MixRGB',-370,370)
        mul.blend_type=next(i.identifier for i in mul.bl_rna.properties["blend_type"].enum_items if i.name.lower()=="multiply")
        mul.inputs[0].default_value=1
        mul.inputs[1].default_value=color
        wire(tex(dye,500).outputs[0],mul.inputs[2])
        wire(mul.outputs[0],inputs["Base Color"])
        nm=node("NormalMap",-350,-340)
        nm.inputs[0].default_value=.28 if label in ("Flesh","Blush") else .72
        wire(tex(normal,-260).outputs[0],nm.inputs[1])
        wire(nm.outputs[0],inputs["Normal"])
        rough=node("Math",-340,60)
        rough.operation=next(i.identifier for i in rough.bl_rna.properties["operation"].enum_items if i.name.lower()=="multiply add")
        rough.inputs[1].default_value=-smooth
        rough.inputs[2].default_value=1
        wire(tex(mask,120).outputs[1],rough.inputs[0])
        wire(rough.outputs[0],inputs["Roughness"])
    mats[label]=m

bones={}
verts=[];faces=[];uvs=[];slots=[];weights=[]
def pivot(name,parent,p):
    global joint
    bones[name]=(parent,V(p))
    joint=name
def grid(rows,mat,loop=False,caps=True):
    n=len(rows[0])
    start=len(verts)
    def face(ids,coords):
        faces.append(tuple(start+i for i in ids))
        slots.append(list(mats).index(mat))
        uvs.extend(coords)
    for row in rows:
        verts.extend(row)
        weights.extend([joint]*n)
    width=sum((V(rows[len(rows)//2][i])-V(rows[len(rows)//2][i-1])).length for i in range(n))
    width=max(.17,width*.79)
    v=0
    for j in range(len(rows) if loop else len(rows)-1):
        a=j*n; c=((j+1)%len(rows))*n
        d=v+max(.015,(V(verts[start+a])-V(verts[start+c])).length*.79)
        for i in range(n):
            k=(i+1)%n
            s=i*width/n;t=(i+1)*width/n
            face((a+i,a+k,c+k,c+i),[(s,v),(t,v),(t,d),(s,d)])
        v=d
    if caps and not loop:
        for ids in (list(range(n))[::-1],list(range(c,c+n))):
            face(ids,[(.5+.23*cos(tau*i/n),.5+.23*sin(tau*i/n)) for i in ids])
def loft(mat,levels,n=20,warp=None,caps=True):
    rows=[]
    for j,(z,cx,cy,rx,ry) in enumerate(levels):
        row=[]
        for i in range(n):
            a=tau*i/n
            dr,dz=warp(a,j) if warp else (0,0)
            row.append((cx+(rx+dr)*sin(a),cy-(ry+dr)*cos(a),z+dz))
        rows.append(row)
    grid(rows,mat,caps=caps)
def oval(mat,p,r,n=12,m=7,tilt=0):
    rows=[]
    for j in range(m+1):
        a=(j/m-.5)*3.09
        row=[]
        for i in range(n):
            t=tau*i/n
            x,y,z=r[0]*sin(t)*cos(a),-r[1]*cos(t)*cos(a),r[2]*sin(a)
            row.append((p[0]+x,p[1]+y*cos(tilt)-z*sin(tilt),p[2]+y*sin(tilt)+z*cos(tilt)))
        rows.append(row)
    grid(rows,mat)
def cord(mat,points,r,n=7,loop=False):
    pts=list(map(V,points)); rows=[];side=None
    for i,p in enumerate(pts):
        t=(pts[(i+1)%len(pts) if loop else min(i+1,len(pts)-1)]-pts[i-1 if loop else max(i-1,0)]).normalized()
        side=t.orthogonal().normalized() if side is None else (side-t*side.dot(t)).normalized()
        up=t.cross(side)
        rad=r if isinstance(r,(float,int)) else r[i]
        rows.append([p+rad*(side*cos(tau*j/n)+up*sin(tau*j/n)) for j in range(n)])
    grid(rows,mat,loop)
def ring(mat,p,rx,rz,r,n=20):
    cord(mat,[(p[0]+rx*sin(tau*i/n),p[1],p[2]+rz*cos(tau*i/n)) for i in range(n)],r,6,True)
def rim(mat,z,x,y,rx,ry,rad,warp=None,n=36):
    pts=[]
    for i in range(n):
        a=tau*i/n
        dr,dz=warp(a,0) if warp else (0,0)
        pts.append((x+(rx+dr)*sin(a),y-(ry+dr)*cos(a),z+dz))
    cord(mat,pts,rad,6,True)
def stud(x,y,z,r):
    oval("Iron",(x,y,z),(r,.018,r))
    oval("Brass",(x,y-.012,z),(r*.83,.014,r*.83))

pivot('Hips',None,(0,0,1.04))
loft("Lapels",[(.83,0,0,.39,.29),(1.07,0,0,.54,.43),(1.52,0,0,.56,.44)])
pivot("Tails","Hips",(0,0,1.46))
def skirts(a,j):
    fold=.021*sin(10*a+.5)+.014*sin(17*a)
    cut=.25*max(0,cos(a-.14))**8+.09*cos(a-1)+.032*sin(7*a)+.014*sin(26*a)
    return fold*(1-.16*j),cut*max(0,1-j*.24)
loft("Patrol",[(.38,0,.05,.785,.657),(.405,0,.05,.80,.67),(.54,0,.05,.79,.66),(.98,0,.04,.72,.61),(1.35,0,.02,.66,.57),(1.49,0,0,.61,.54)],80,skirts)
rim("Abraded",.4,0,.05,.80,.67,.009,skirts,80)
cord("Abraded",[(.12,-.618,.72),(.12,-.625,.8),(.08,-.585,1.12),(.10,-.55,1.42)],.009)
pivot("Back","Hips",(0,0,1.42))
loft("Patrol",[(1.28,0,0,.603,.52),(1.43,0,0,.64,.56),(1.55,0,-.016,.67,.585),(1.79,0,-.066,.76,.62),(2.1,0,-.12,.85,.62),(2.39,0,-.10,.76,.51),(2.61,0,0,.48,.32)],44,lambda a,j:(.013*sin(11*a+j*.36),.022*sin(a*4)))
for s in (-1,1):
    cord("Lapels",[(s*.43,-.63,2.32),(s*.29,-.745,2.14),(s*.145,-.75,1.92),(-s*.13,-.64,1.62)],[.09,.088,.053,.01],10)
    for z in (1.67,1.89,2.11): stud(s*.276,-.605-(z-1.65)*.242,z,.046)
loft("Hide",[(1.368,0,-.013,.663,.58),(1.38,0,-.013,.69,.596),(1.53,0,-.013,.697,.606),(1.55,0,-.013,.675,.59)],48)
for z in [1.39,1.526]:rim("Abraded",z,0,-.013,.696,.604,.006)
for s in [-1,1]:
    cord("Hide",[(s*.32,-.536,1.335),(s*.32,-.56,1.408),(s*.32,-.562,1.57)],.033)
    for j in range(3): oval("Rubber",(s*(.16+j*.045),-.604+j*.016,1.45),(.009,.012,.009),7,4)
cord("Brass",[(-.097,-.642,1.378),(.097,-.642,1.378),(.097,-.642,1.54),(-.097,-.642,1.54)],.016,8,True)
cord("Brass",[(-.12,-.654,1.453),(-.04,-.663,1.453)],.009)
pivot("Keys","Back",(.35,-.585,1.52))
ring("Iron",(.35,-.61,1.419),.029,.085,.016)
ring("Brass",(.35,-.63,1.28),.097,.099,.012)
for i in range(3):
    x=.282+i*.067;y=-.655-.019*(i%2);z=1.172+.026*(i%2==0);d=(i-1)*.061
    ring("Brass",(x,y,z),.029,.043,.011,12)
    cord("Brass",[(x,y,z-.04),(x+d,y-.026,z-.286)],[.012,.017])
    for a in [.217,.263]:cord("Brass",[(x+d*a/.28,y-.026,z-a),(x+d*a/.28+.041,y-.026,z-a)],.012)

# An arched two-tier mantle with a deep opening below the chin
joint="Back"
def mantle(a,j):
    f=max(0,cos(a))**6
    return (.027*sin(a*9+j*.24)+.017*sin(15*a))*(1-j*.12),(.32*f+.052*sin(5*a)+.017*cos(14*a))*max(0,1-j*.2)
for dz,rad,mat in [(0,1.06,"Lapels"),(.218,1.073,"Storm")]:
    z=1.644+dz
    q=dz*.25
    loft(mat,[(z,0,-.06,rad,.79+q),(z+.042,0,-.058,rad+.017,.794+q),(2.17,0,-.05,.97+q,.76+q),(2.41,0,-.059,.857+q,.727+q),(2.61,0,-.076,.67+q,.674+q),(2.733,0,-.11,.461+q,.51+q),(2.796,0,-.12,.277+q,.35+q),(2.82,0,-.148,.02,.019)],60,mantle,False)
    rim("Abraded",z+.01,0,-.06,rad+.008,.794+q,.009,mantle,60)
for s in [-1,1]:
    cord("Lapels",[(s*.12,-.54,2.735),(s*.244,-.67,2.62),(s*.312,-.762,2.42),(s*.361,-.788,2.12)],[.054,.088,.092,.045],12)
    stud(s*.364,-.823,2.15,.043)
cord("Lapels",[(0,.4,2.69),(0,.24,2.754),(0,-.13,2.823),(0,-.396,2.793),(0,-.678,2.675)],.018)

# Heavy cheeks, furrows and a hooked nose underneath a visor
pivot("Head","Back",(0,-.55,2.43))
loft("Flesh",[(2.018,0,-.98,.062,.051),(2.049,0,-.965,.132,.11),(2.123,0,-.916,.195,.177),(2.229,0,-.877,.221,.218),(2.391,0,-.838,.245,.212),(2.515,0,-.81,.223,.212),(2.586,0,-.796,.15,.155)],32)
oval("Flesh",(0,-1.045,2.082),(.132,.065,.067),18)
oval("Shadow",(0,-1.028,2.359),(.222,.04,.09),20)
for s in [-1,1]:
    oval("Blush",(s*.224,-.865,2.289),(.052,.058,.091))
    oval("Shadow",(s*.248,-.901,2.294),(.027,.029,.064))
    oval("Flesh",(s*.124,-1.004,2.221),(.098,.091,.101),16)
    for j in range(3):
        cord("Blush",[(s*(.055+j*.021),-1.109,2.227+j*.013),(s*(.105+j*.024),-1.088,2.171+j*.01),(s*(.14+j*.018),-1.052,2.089+j*.018)],[.006,.01,.003])
    for j in range(5):
        cord("Stubble",[(s*.214,-.805-j*.027,2.425),(s*.235,-.834-j*.023,2.287+j*.012),(s*.203,-.887-j*.026,2.163+j*.011)],[.021,.019,.005])
    oval("Blush",(s*.055,-1.133,2.202),(.046,.055,.036))
    oval("Shadow",(s*.057,-1.169,2.186),(.021,.018,.015))
loft("Flesh",[(2.161,0,-1.198,.021,.022),(2.175,0,-1.203,.051,.045),(2.208,0,-1.179,.068,.08),(2.276,0,-1.128,.061,.094),(2.398,0,-1.036,.042,.051)],18)
for mat,z,y,r in [("Blush",2.112,-1.102,.022),("Shadow",2.127,-1.119,.009)]:
    cord(mat,[(i*.023,y+.023*(i/5)**2,z-.031*(i/5)**2) for i in range(-5,6)],[r*(1-.65*abs(i)/5) for i in range(-5,6)])
def slope(t,i):return 0,-.069*cos(t)
loft("Glove",[(2.396,0,-.856,.268,.262),(2.522,0,-.856,.29,.28)],36,slope)
loft("Storm",[(2.496,0,-.847,.282,.28),(2.559,0,-.87,.353,.334),(2.625,0,-.886,.378,.346),(2.653,0,-.886,.36,.337),(2.667,0,-.886,.237,.217),(2.67,0,-.886,.004,.004)],40,slope)
for z,rx,mat in [(2.41,.272,"Iron"),(2.496,.292,"Abraded"),(2.618,.375,"Lapels")]:
    rim(mat,z,0,-.856 if z<2.5 else -.886,rx,rx*.94,.012,slope)
oval("Rubber",(0,-1.066,2.329),(.302,.234,.029),32,6,.31)
oval("Lapels",(0,-1.061,2.348),(.303,.235,.022),32,6,.31)
stud(0,-1.149,2.398,.065)
ring("Abraded",(0,-1.181,2.398),.039,.042,.007)

for s,side in [(-1,"R"),(1,"L")]:
    x=.365*s
    pivot("Thigh"+side,"Hips",(x,0,1.015))
    oval("Patrol",(x,-.034,.786),(.223,.26,.385),16)
    pivot("Knee"+side,"Thigh"+side,(x,-.06,.604))
    loft("Lapels",[(.258,x,.012,.197,.203),(.314,x,0,.212,.211),(.38,x,0,.174,.177),(.432,x,-.025,.188,.193),(.546,x,-.045,.196,.216),(.659,x,-.056,.21,.218),(.752,x,-.033,.173,.184)],20,lambda a,j:(.015*sin(a*6+j),.02*cos(a*3+j)))
    pivot("Boot"+side,"Knee"+side,(x,0,.15))
    loft("Rubber",[(.009,x,-.117,.147,.282),(.027,x,-.117,.178,.319),(.083,x,-.117,.178,.32),(.099,x,-.117,.159,.304)],24)
    rim("Abraded",.081,x,-.117,.177,.321,.009)
    loft("Hide",[(.084,x,-.117,.176,.318),(.129,x,-.117,.177,.318),(.18,x,-.126,.169,.287),(.226,x,-.092,.151,.239),(.248,x,-.024,.146,.188),(.32,x,-.002,.144,.175),(.399,x,0,.153,.164)],24)
    oval("Glove",(x,-.303,.147),(.163,.14,.078),16)
    for j in range(4):
        for d in [-1,1]:
            y=-.283+j*.031;z=.235+j*.026
            oval("Iron",(x+d*.065,y,z),(.018,.016,.014),8,4)
            cord("Abraded",[(x+d*.065,y,z),(x,y-.011,z+.015),(x-d*.065,y+.026,z+.025)],.006,5)
    x=.811*s
    y=-.86 if s<0 else -.412
    pivot("Sleeve"+side,"Back",(.69*s,-.098,2.045))
    cord("Patrol",[(.673*s,-.106,2.174),(.786*s,-.136,1.936),(.81*s,-.155,1.66),(.902*s,-.17,1.503),(.864*s,-.203,1.407)],[.216,.29,.26,.231,.19],20)
    oval("Patrol",(.874*s,-.185,1.49),(.244,.234,.242),18)
    pivot("Elbow"+side,"Sleeve"+side,(.875*s,-.183,1.495))
    wrist=V((x,y,1.395 if s<0 else .972))
    elbow=bones[joint][1];delta=wrist-elbow
    cord("Storm",[elbow+t*delta for t in (0,.21,.24,.37,.52,.67,.94,1)],[.218,.253,.24,.204,.241,.216,.184,.171],20)
    cord("Patrol",[elbow+t*delta for t in (.57,.59,.93,.95)],[.238,.253,.241,.224],24)
    for j in (.598,.924):cord("Abraded",[elbow+t*delta for t in (j,j+.019)],[.254 if j<.7 else .243]*2,24)
    cord("Glove",[elbow+t*delta for t in (.94,.99,1.13)],[.194,.199,.154],18)
    pivot("Hand"+side,"Elbow"+side,wrist)
    z=wrist.z-.104
    oval("Glove",(x,y-.088,z),(.165,.154,.179),16)
    for i in range(4):
        u=x+(i-1.5)*.071;v=y-.192+.016*abs(i-1)
        pts=[(u,v,z+.032),(u,v-.043,z-.038),(u,v-.039,z-.127),(u,v+.045,z-.154),(u,v+.094,z-.092)]
        if s>0:pts=[(x+.088-i*.04,y-.184+i*.069,z-.078),(x+.068-i*.04,y-.191+i*.069,z-.217+i*.014),(x-.009-i*.039,y-.2+i*.069,z-.29+i*.019),(x-.09-i*.035,y-.219+i*.069,z-.293+i*.024)]
        cord("Glove",pts,[.041,.047,.044,.035,.032][:len(pts)],10)
        oval("Glove",pts[1],(.047,.05,.051),9,5)
    cord("Glove",[(x-s*.12,y-.102,z+.056),(x-s*.159,y-.166,z-.027),(x-s*.178,y-.2,z-.128)],[.078,.061,.039],12)

# Lantern origin sits at its bail, Flame at the centre of the globe.
x=-.811;y=-1.015
startLamp=len(verts)
pivot("Bail","HandR",(x,y,1.105))
cord("Iron",[(x+dx,y,z) for dx,z in [(-.185,.818),(-.205,1.024),(-.15,1.099),(0,1.108),(.15,1.099),(.205,1.024),(.185,.818)]],.012)
def lathe(mat,profile):
    loft(mat,[(z,x,y,r,r) for z,r in profile],24)
lathe("Iron",[(.291,.18),(.312,.197),(.332,.192),(.342,.173),(.403,.158),(.428,.104),(.475,.097),(.48,.14),(.493,.146)])
lathe("Wick",[(.484,.098),(.519,.134),(.584,.141),(.668,.127),(.773,.094)])
lathe("Iron",[(.747,.143),(.764,.149),(.779,.101),(.796,.107),(.804,.139),(.865,.111),(.885,.066),(.927,.068),(.931,.097),(.948,.082),(.963,.019)])
for z,r in [(.317,.193),(.398,.16),(.475,.133),(.756,.147),(.814,.132),(.925,.073)]:
    rim("Brass",z,x,y,r,r,.007,n=22)
for s in [-1,1]:
    cord("Iron",[(x+s*dx,y,z) for dx,z in [(.089,.405),(.186,.435),(.211,.493),(.176,.789),(.145,.839),(.082,.845)]],.025,10)
    for d in (-1,1):
        cord("Brass",[(x+s*.135*t,y+d*(.149-.087*t*t),.605+.1*t) for t in [i/5 for i in range(-5,6)]],.006,6)
    stud(x+s*.175,y-.024,.811,.023)
for i in range(12):
    a=i*tau/12
    oval("Rubber",(x+.068*sin(a),y+.068*cos(a),.903),(.009,.009,.017),6,4)
pivot("Flame","Bail",(x,y,.612))

for i in range(startLamp,len(verts)):verts[i]=V(verts[i])+V((0,0,.112))
for name in ['Bail','Flame']:bones[name][1].z+=.112
mesh=b.data.meshes.new("Night rounds")
mesh.from_pydata(verts,[],faces)
mesh.update()
for m in mats.values(): mesh.materials.append(m)
mesh.polygons.foreach_set("material_index",slots)
mesh.polygons.foreach_set("use_smooth",[True]*len(faces))
mesh.uv_layers.new().data.foreach_set('uv',np.array(uvs,dtype='f').ravel())
body=link(b.data.objects.new("Oilskin.001",mesh))
arm=b.data.armatures.new("Keeper")
rig=link(b.data.objects.new("Nightshift.001",arm))
b.context.view_layer.objects.active=rig
rig.select_set(True)
def mode(name): b.ops.object.mode_set(mode=enum(b.ops.object.mode_set,"mode",name))
mode('edit')
for name,(parent,p) in bones.items():
    bone=arm.edit_bones.new(name)
    bone.head=p;bone.tail=p+V((0,0,.116))
    if parent: bone.parent=arm.edit_bones[parent]
mode('object')
body.parent=rig
mod=body.modifiers.new("Deform",next(i.identifier for i in b.types.Modifier.bl_rna.properties['type'].enum_items if i.identifier.lower()=='armature'))
mod.object=rig
for name in bones:
    body.vertex_groups.new(name=name).add([i for i,j in enumerate(weights) if j==name],1,next(i.identifier for i in b.types.VertexGroup.bl_rna.functions['add'].parameters['type'].enum_items if i.identifier.lower()=='replace'))
print('Body',len(verts),len(faces),len(bones))


# One timeline; cut at these frame boundaries on import. Distances per
# cycle match the gait controller, including asymmetric load on the right.
scene.render.fps=30
scene.frame_start=0
scene.frame_end=636
def act(name,rx=0,ry=0,rz=0,l=(0,0,0)):
    bone=rig.pose.bones[name]
    from mathutils import Euler
    basis=bone.bone.matrix_local.to_quaternion()
    rot=Euler(tuple(map(radians,(rx,ry,rz)))).to_quaternion()
    bone.rotation_quaternion=basis.inverted() @ rot @ basis
    bone.location=basis.inverted() @ V(l)
    for key in ("rotation_quaternion","location"):bone.keyframe_insert(data_path=key,frame=frame)

def ease(t):
    t=max(0,min(1,t))
    return t*t*(3-2*t)
def pulse(p,a,b,c,d):
    return ease((p-a)/(b-a))*(1-ease((p-c)/(d-c)))
def legs(side,phase,run,drop):
    # Distance driven by Unity. Follow a planted sole backwards for the stance,
    # then solve the thigh and knee from a raised heel through toe-off.
    from math import acos,atan2,degrees
    length,stance=(1.92,.359) if run else (1.18,.523)
    q=max(0,(phase-stance)/(1-stance))
    travel=length*(phase-.5*stance-ease(q))
    lift=sin(pi*q)**2*(.172 if run else .105)
    lift+=.018*pulse(phase,0.01,.07,.12,.21)
    height=.865+drop-lift
    l1,l2=.41536,.45795
    d=min(l1+l2-.0001,sqrt(height*height+travel*travel))
    thigh=degrees(atan2(travel,height)-acos((d*d+l1*l1-l2*l2)/(2*d*l1)))+8.3
    shin=degrees(acos((d*d-l1*l1-l2*l2)/(2*l1*l2)))-15.8
    toe=(17 if run else 11)*sin(2*pi*q)*sin(pi*q)**2
    act("Thigh"+side,thigh)
    act("Knee"+side,shin)
    act("Boot"+side,-thigh-shin+toe,0,-4 if side=="L" else 4)
takes=[('Listen',0,90),('Rounds',91,48),('Pursue',140,30),('Inspect',171,78),('Seize',250,28),
       ('Hush',279,36),('Attendance',316,108),('Shelve',425,86),('Spent',512,72),('Brace',585,21),('Pivot',607,29)]
for label,start,period in takes:
    scene.timeline_markers.new(label,frame=start)
    for k in range(period+1):
        frame=start+k
        p=k/period
        t=p*tau
        w=sin(t);c=cos(t)
        run=label=='Pursue'
        step=1.42 if run else 1 if label=='Rounds' else 0
        pivot=label=='Pivot'
        grab=ease(k/13) if label=='Seize' else 0
        scan=label=='Inspect'
        listen=ease(p*4) if label=='Hush' else 0
        reach=pulse(p,.14,.5,.78,.98) if label=='Shelve' else 0
        check=label=='Attendance'
        count=(pulse(p,.08,.22,.29,.42)+pulse(p,.41,.53,.78,.96)) if check else 0
        miss=pulse(p,.43,.7,.79,.94) if check else 0
        tired=sin(pi*p)**.7 if label=='Spent' else 0
        brace=ease(p*1.6) if label=='Brace' else 0
        lift=listen+scan*(.56+.34*c)+.55*count+.27*reach
        heave=sin(2*t)*tired
        drop=-(.111 if run else .065)*(.5+.5*cos(2*t-.48))-.013 if step else -.008
        sway=.052*step*sin(t+.1) if step else .017*w
        if pivot:sway=.07*w
        act("Hips",0,0,0,(sway,0,drop))
        bend=1.38*w+4*step+listen*3+scan*(6-3*c)+grab*12+6*reach+4*miss+12*tired+3*heave+8*brace
        twist=6*step*c+scan*12*sin(t-.47)-15*grab-11*reach-10*count+5*listen+4*pivot*w
        act("Back",bend,-sway*45-4*grab+4*listen,twist,(0,0,.012*w+.016*heave+.028*listen))
        neck=scan*21*sin(t+.46)+check*(16-37*ease((p-.26)/.26)+19*ease((p-.72)/.21))
        act("Head",1.9*w-3*step-7*listen+miss*6+5*tired-9*brace,3*c+13*listen+7*miss,neck+4*sin(t+.55)-twist*.58)
        act("Tails",-2*step+step*2*sin(2*t-.6)-2*brace,2*c*step,4*sin(t-.76)+9*pivot*w)
        act("Keys",-bend-7-6*step*sin(t*2-.9),4*w+9*step*sin(t-.5)+6*pivot*w,9*c)
        for sign,side in [(-1,"R"),(1,"L")]:
            if step:legs(side,(p+(.5 if sign<0 else 0))%1,run,drop)
            else:
                shuffle=max(0,sign*w)**2 if pivot else 0
                act("Thigh"+side,-13*shuffle)
                act("Knee"+side,29*shuffle)
                act("Boot"+side,-16*shuffle,0,-sign*4)
            left=sign>0
            armX=sign*step*(14 if left else 7)*cos(t-.23)-bend
            armX+=(-19*grab-36*reach-21*count-7*miss+5*tired if left else -4*grab-7*lift+7*tired)
            armY=-sign*(2+step)+(32*grab+18*reach+6*count if left else -3*lift)
            fore=1.8*w-((4*grab+8*reach+17*count-5*miss+6*reach*sin(2*t)) if left else (16*lift+4*step+9*brace))
            act("Sleeve"+side,armX,armY,-twist*.46)
            act("Elbow"+side,fore,0,-sign*3*c)
            act("Hand"+side,-.16*fore+left*reach*9*sin(2*t),3*w+left*miss*17,4*c-14*left*count)
            if not left:
                act("Bail",-armX-bend-.84*fore+step*8*sin(t-.8)+3*w+6*lift*c,-armY+3*c+5*step*sin(t-.4),-5*c)
scene.frame_set(0)
body.select_set(True)
rig.animation_data.action.name="Rounds"
b.ops.export_scene.fbx(filepath=path("LanternKeeper.fbx"),use_selection=True,add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,use_custom_props=False)
for pic in (normal,mask,dye):pic.pack()
b.data.libraries.write(path('LanternKeeper.blend'),{scene},fake_user=True,compress=True)
print('Exported',scene.name)
