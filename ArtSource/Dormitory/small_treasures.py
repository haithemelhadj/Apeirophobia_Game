"""Blender 5 background mode. Dormitory toys and brass key."""
from pathlib import Path
exec((Path(__file__).parent/'ward_mesh.py').read_text())
for name,c in [('lake',(.036,.267,.338)),('scarlet',(.69,.051,.025)),('cream',(.91,.73,.437))]:
    mat=bpy.data.materials.new(name);mat.diffuse_color=(*c,1);materials[name]=mat

# Wooden railway engine with paired turned wheels.
box(0,0,.14,.204,.461,.066,'scarlet',.013)
box(0,-.121,.265,.213,.18,.209,'lake',.01)
box(0,-.121,.387,.258,.23,.037,'scarlet',.012)
box(0,.087,.215,.18,.228,.119,'lake',.028)
for side in [-1,1]:
    box(side*.111,-.12,.295,.012,.096,.087,'cream',.009)
    for i in [-1,0,1]:
        disc(side*.113,i*.152,.073,.073,.041,'rim',24)
        disc(side*.136,i*.152,.073,.049,.014,'gold',22)
        disc(side*.145,i*.152,.073,.022,.01,'scarlet',12)
disc(0,.131,.311,.039,.113,'black',20,False)
disc(0,.131,.371,.054,.023,'gold',20,False)
disc(0,.007,.289,.041,.046,'gold',16,False)
join('LastTrain')

# Painted humming top resting on a low display ring.
disc(0,0,.012,.106,.024,'wood',24,False)
disc(0,0,.063,.029,.088,'gold',16,False)
for i,(z,r,k) in enumerate([(.11,.094,'lake'),(.14,.13,'cream'),(.17,.156,'scarlet'),(.2,.16,'gold'),(.23,.146,'scarlet'),(.26,.119,'cream'),(.29,.072,'lake')]):
    disc(0,0,z,r,.032,k,28,False)
disc(0,0,.35,.033,.11,'gold',20,False)
ball(0,0,.413,.046,'scarlet')
join('HummingTop')

def hull(points,width,k):
    n=len(points)
    vertices=[(side*width,y,z) for side in [-1,1] for y,z in points]
    faces=[tuple(reversed(range(n))),tuple(range(n,2*n))]
    for i in range(n):
        j=(i+1)%n
        faces.append((i,j,j+n,i+n))
    m=bpy.data.meshes.new(k)
    m.from_pydata(vertices,[],faces);m.update()
    ob=bpy.data.objects.new(k,m);bpy.context.collection.objects.link(ob)
    bpy.context.view_layer.objects.active=ob
    add(ob,k,.004)
hull([(-.166,0),(.127,0),(.269,.129),(-.239,.129)],.104,'lake')
box(0,.014,.128,.239,.514,.024,'scarlet',.006)
disc(0,-.02,.294,.012,.362,'oak',12,False)
hull([(-.006,.168),(.207,.168),(-.006,.435)],.01,'cream')
hull([(-.182,.169),(-.043,.169),(-.043,.399)],.01,'scarlet')
hull([(-.122,.451),(-.02,.431),(-.02,.484)],.008,'scarlet')
for j in range(-1,2):disc(.106,j*.092,.079,.021,.007,'gold',16)
join('RainBoat')

# A brass bit key presented side-on.
ring(0,-.092,0,.052,.012,'gold')
ring(0,-.092,0,.03,.006,'shine')
box(0,.043,0,.023,.186,.025,'gold',.004)
for y in [.081,.116]:box(0,y,-.025,.025,.022,.049,'shine',.003)
box(0,-.023,0,.027,.013,.046,'shine',.003)
join('WardKey')

for j in range(4):
    y=.029*sin(j*3.8)
    z=j*.104
    cover=['rim','wood','blue','red'][j]
    box(0,y,z+.053,.376,.55,.088,'paper',.006)
    for side in [-1,1]:box(0,y,z+.052+side*.046,.397,.572,.012,cover,.003)
    box(.192,y,z+.052,.033,.575,.102,cover,.008)
    for side in [-1,1]:box(.21,y+side*.198,z+.052,.009,.017,.099,'gold',.003)
join('SchoolBooks')
for i in [-1,1]:
    for j in [-1,1]:box(i*.173,j*.218,.197,.043,.048,.394,'rim',.006)
    box(0,i*.217,.285,.38,.04,.069,'wood',.005)
    box(i*.173,0,.306,.04,.47,.064,'oak',.004)
box(0,0,.383,.462,.582,.066,'oak',.018)
join('LowStool')
box(0,0,.205,.434,.615,.41,'blue',.023)
for z in [.037,.335,.378]:box(0,0,z,.448,.627,.025,'oak',.006)
for s in [-1,1]:box(0,s*.217,.208,.454,.043,.416,'rim',.005)
box(.229,0,.269,.035,.173,.077,'gold',.004)
join('LunchBox')
export('SmallTreasures')
