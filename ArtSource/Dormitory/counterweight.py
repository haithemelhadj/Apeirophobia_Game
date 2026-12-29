"""Blender 5, background mode. The two stations share the same number."""
from pathlib import Path
exec((Path(__file__).parent/'ward_mesh.py').read_text())

# Flush hinged treadle, with a brass shoe guard and raised anti-slip ridges.
box(0,0,.014,2.44,1.33,.044,'patina',.009)
box(0,0,.034,2.38,1.25,.018,'blue',.006)
for i in range(-7,8):
    box(0,i*.075,.044,2.13,.022,.009,'patina',.003)
for side in [-1,1]:
    box(0,.617*side,.048,2.385,.048,.018,'gold',.005)
    for x in [-1.11,1.11]:
        disc(x,side*.54,.051,.032,.013,'shine',12,False)
join('Treadle')

# A child's height oak sounding board, listening horn and paired contacts.
box(0,0,1.29,.246,1.19,2.58,'rim',.027)
box(.105,0,1.28,.117,1.02,2.425,'wood',.013)
for z in [.092,.962,2.45,2.55]:
    box(.034,0,z,.31,1.33,.079,'oak',.012)
for s in [-1,1]:
    box(.153,s*.538,1.26,.071,.085,2.44,'oak',.008)
    for z in [.19,.895,1.035,2.357]:
        disc(.19,s*.53,z,.028,.025,'gold',16)
for z in [.255,.56,.838]:
    box(.168,0,z,.02,.909,.013,'rim',.003)
for r,x,k in [(.27,.171,'patina'),(.223,.193,'gold'),(.202,.216,'wood')]:
    disc(x,0,.566,r,.037,k)
ring(.238,0,.566,.18,.008,'shine')
for s in [-1,1]:disc(.236,s*.135,.566,.021,.016,'gold',12)
for r,x,k in [(.446,.171,'patina'),(.376,.195,'gold'),(.346,.22,'ink')]:
    disc(x,0,1.642,r,.039,k)
for i in range(-4,5):
    z=i*.067
    box(.251,0,1.642+z,.044,2*math.sqrt(.34**2-z*z),.03,'patina',.01)
ring(.257,0,1.642,.353,.022,'shine')
for i in range(12):
    a=i*pi/6
    disc(.206,.409*sin(a),1.642+.409*cos(a),.018,.02,'shine',12)
box(.175,0,2.242,.236,.622,.16,'blue',.017)
join('SoundingBoard')

# Two worn counterweights run in brass grooves beside the gate.
for s in [-1,1]:
    disc(0,s*.113,1.28,.026,2.45,'gold',12,False)
for z in [.08,2.53]:
    box(0,0,z,.241,.351,.111,'patina',.014)
disc(.025,0,2.66,.185,.092,'rim',32)
ring(.07,0,2.66,.143,.019,'gold')
disc(.092,0,2.66,.049,.09,'patina',16)
join('RunnerGear')
box(0,0,0,.228,.313,.54,'blue',.024)
for z in [-.23,-.17,.17,.23]:
    box(0,0,z,.244,.332,.035,'gold',.007)
disc(.106,0,0,.109,.031,'patina',26)
disc(.135,0,0,.065,.024,'gold',24)
join('Balance')

# Knit scarf over the crest rail. Folded ribbon with a raised seam and fringes.
rows=[]
for i in range(22):
    t=i/22
    rows.append((-.255,.607+.381*t))
for i in range(17):
    a=pi*i/16
    rows.append((-.2-.055*cos(a),.988+.064*sin(a)))
for i in range(1,31):
    t=i/30
    rows.append((-.145+.199*t**6,.988-.52*t))
verts=[];faces=[]
for i,(x,z) in enumerate(rows):
    for j in range(13):
        u=j/12
        verts.append((x+.012*sin(u*12+i*.055),-.061+u*.18+.015*sin(i*.13),z+.004*cos(u*8)))
        if i and j:
            k=len(verts)-1
            faces.append((k-14,k-13,k,k-1))
m=bpy.data.meshes.new('Stitches')
m.from_pydata(verts,[],faces);m.update()
o=bpy.data.objects.new('Stitches',m)
bpy.context.collection.objects.link(o);bpy.context.view_layer.objects.active=o
for p in m.polygons:p.use_smooth=True
mod=o.modifiers.new('Knit','SOLIDIFY');mod.thickness=.006
bpy.ops.object.modifier_apply(modifier=mod.name)
add(o,'red')
for i in range(12):
    box(.055+.009*sin(i),-.053+i*.015,.451,.009,.01,.044+.011*cos(i),'red',.002)
join('LeftBehind')
export('Counterweight')
