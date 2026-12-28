from pathlib import Path
exec((Path(__file__).parent/'ward_mesh.py').read_text())
import random
rng=random.Random(23)
for name,col in {'oxblood':'883d30','juniper':'365753','dust':'64767c','tobacco':'ac7345','plum':'553244','gilt':'cdab6d','fern':'27795c','cream':'fbe6aa'}.items():
    m=bpy.data.materials.new(name)
    m.diffuse_color=tuple((int(col[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
    materials[name]=m
# Lightweight box batches for hundreds of individual spines.
verts=[];faces=[];keys=[]
def bind(x,y,z,d,w,h,k):
    offset=len(verts)
    for i in range(8):verts.append((x+(.5 if i&1 else -.5)*d,y+(.5 if i&2 else -.5)*w,z+(.5 if i&4 else -.5)*h))
    for f in [(0,4,6,2),(1,3,7,5),(0,1,5,4),(2,6,7,3),(0,2,3,1),(4,5,7,6)]:
        faces.append(tuple(offset+j for j in f));keys.append(k)
def shelve():
    mesh=bpy.data.meshes.new('Volumes')
    mesh.from_pydata(verts,[],faces)
    obj=bpy.data.objects.new('Volumes',mesh)
    bpy.context.collection.objects.link(obj)
    order=list(materials)
    for m in materials.values():mesh.materials.append(m)
    for poly,k in zip(mesh.polygons,keys):poly.material_index=order.index(k)
    parts.append(obj)
for shelf in range(2):
    offset=shelf*10
    box(0,offset,2.1,.42,1.88,4.2,'rim',.032)
    box(.205,offset,2.1,.065,1.82,4,'black',.01)
    for s in [-1,1]:
        box(.23,offset+s*.909,2.08,.56,.123,4.14,'wood',.023)
        box(.51,offset+s*.909,2.08,.045,.071,4.09,'oak',.008)
        for h in [.23,3.87]:
            box(.48,offset+s*.909,h,.1,.148,.16,'rim',.012)
            disc(.54,offset+s*.909,h,.036,.024,'gold',12)
    for h,w in [(.14,.23),(4.07,.18),(4.18,.067)]:
        box(.157,offset,h,.78,2.02,w,'rim',.018)
        box(.547,offset,h,.016,1.97,.028,'oak',.004)
    for level in range(9):
        z=.286+level*.407
        box(.205,offset,z,.6,1.83,.045,'wood',.007)
        box(.514,offset,z,.025,1.73,.021,'oak',.003)
        y=-.844
        while y<.76:
            w=rng.uniform(.048,.115)
            h=rng.uniform(.204,.348)
            cover=rng.choice(['tobacco','plum','oxblood','juniper','blue','rim','wood','dust'])
            if rng.random()<.08:y+=.104;continue
            x=.462+rng.uniform(-.027,.03);mid=offset+y+w/2
            bind(x-.109,mid,z+.024+h/2,.22,w-.004,h,cover)
            for dh in [.048,h-.036]:
                bind(x+.002,mid,z+.024+dh,.006,w-.012,.006,'gilt' if rng.random()<.7 else 'black')
            if rng.random()<.5:bind(x+.003,mid,z+h*.7,.008,w*.62,h*.134,'gilt' if rng.random()<.4 else 'rim')
            y+=w
    shelve()
    for part in parts:part.location.y-=offset
    join('Stack'+str(shelf))
    verts=[];faces=[];keys=[]
# Low return desk and two different-sized piles.
for s in [-1,1]:
    for t in [-1,1]:
        box(.318*s,.822*t,.345,.095,.097,.69,'rim',.015)
        box(.318*s,.822*t,.09,.128,.122,.075,'oak',.008)
box(0,0,.709,.9,1.96,.095,'wood',.024)
box(0,0,.63,.82,1.86,.083,'rim',.01)
box(.012,0,.762,.755,1.7,.014,'juniper',.004)
for s in [-1,1]:
    box(.401,s*.426,.568,.058,.794,.135,'oak',.012)
    disc(.444,s*.426,.565,.032,.036,'gold',16)
for i in range(5):
    ang=rng.uniform(-.22,.22)
    for dz,h,k in [(0,.006,'oxblood'),(.025,.045,'paper'),(.052,.007,'oxblood')]:
        box(.04,-.534,.774+i*.057+dz,.341,.24,h,k,.002,ang)
# Open ledger with a place for two borrowers.
for s in [-1,1]:
    box(.208,.025+s*.132,.782,.345,.267,.019,'oxblood',.005)
    box(.208,.025+s*.13,.805,.323,.255,.036,'paper',.007)
    for line in range(8):
        box(.086+line*.034,.025+s*.127,.824,.004,.197,.002,'patina')
box(.36,.025,.823,.387,.012,.008,'red')
box(.547,.025,.765,.009,.012,.118,'red')
join('Returns')
# Enamel green reading lamp.
disc(-.09,.61,.795,.139,.049,'gold',32,False)
disc(-.09,.61,.845,.087,.061,'patina',28,False)
disc(-.09,.61,1.047,.019,.383,'gold',16,False)
for side in [-1,1]:
    arm=side*.159
    box(-.09,.61+arm,1.26,.023,.02,.18,'gold',.005)
    ball(-.09,.61+arm,1.35,.029,'gold')
box(-.09,.61,1.21,.026,.332,.029,'gold',.006)
for z,d,w in [(1.311,.25,.33),(1.35,.216,.324),(1.39,.161,.284)]:
    box(-.077,.61,z,d,w,.056,'fern',.018)
box(-.077,.61,1.277,.252,.344,.019,'shine',.007)
box(-.077,.61,1.259,.217,.302,.023,'cream',.008)
join('ReadingLamp')
export('Circulation')