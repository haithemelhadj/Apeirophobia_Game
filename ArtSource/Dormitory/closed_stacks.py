"""The closed stacks. Distances in metres, +X faces the reader."""
from pathlib import Path
exec((Path(__file__).parent/'ward_mesh.py').read_text())

# Pocket doors and jamb, with the same panels as the reading room.
for s in [-1,1]:
    box(0,s*.88,2,.19,1.748,4,'rim',.014)
    for h in [.65,2.47]:
        box(.122,s*.88,h,.092,1.46,h*.7+.36,'wood',.024)
        box(.164,s*.88,h,.063,1.34,h*.7+.21,'rim',.016)
    box(.19,.172*s,1.04,.056,.152,.384,'gold',.011)
    ball(.254,.172*s,1.07,.08,'shine')
    join('LeftLeaf' if s<0 else 'RightLeaf')
for s in [-1,1]:
    box(0,s*1.92,2.15,.52,.336,4.3,'black',.018)
    box(.22,s*1.92,2.15,.113,.126,4.3,'oak',.02)
box(0,0,4.15,.56,4.28,.346,'rim',.029)
box(.27,0,4.25,.038,4.22,.052,'gold')
join('Lintel')

# A vaulted reading window with a brass fanlight.
for side in [-1,1]:
    box(0,1.47*side,2,.18,.16,4,'rim',.02)
    for z in [.43,2.57,3.85]:
        box(.04,1.47*side,z,.24,.23,.16,'oak',.013)
for k in range(-3,4):
    box(0,k*.356,1.84,.066,.036,3.18,'blue',.003)
for h in [.26,1.26,2.36,3.38]:
    box(.008,0,h,.095,2.9,.065,'blue',.005)
box(.084,0,.16,.41,3.17,.23,'wood',.03)
for rad,col in [(.63,'blue'),(.55,'gold'),(.14,'patina')]:
    ring(.12,0,3.03,rad,.019,col)
for i in range(8):
    a=i*pi/4
    box(.109,.36*cos(a),3.03+.36*sin(a),.029,.43,.024,'gold',.004,a)
join('Fanlight')

# One spiral climbing around a cast iron spindle. Broken off just short of the gallery.
def tube(path,r,k):
    curve=bpy.data.curves.new('Rail','CURVE')
    curve.dimensions='3D'
    curve.bevel_depth=r
    curve.bevel_resolution=1
    sp=curve.splines.new('POLY')
    sp.points.add(len(path)-1)
    for p,co in zip(sp.points,path):p.co=(*co,1)
    ob=bpy.data.objects.new('Rail',curve)
    bpy.context.collection.objects.link(ob)
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active=ob
    ob.select_set(True)
    bpy.ops.object.convert(target='MESH')
    add(bpy.context.object,k)

disc(0,0,2.27,.071,4.54,'blue',16,False)
for z in [.12,.28,2.1,3.82,4.31]:
    disc(0,0,z,.127,.085,'gold',20,False)
for j in range(23):
    a=j*.38-2
    h=.164*(j+1)
    bpy.ops.mesh.primitive_cube_add(size=1,location=(0,0,0))
    ob=bpy.context.object
    for v in ob.data.vertices:
        d=.06 if v.co.x<0 else 1.16
        u=a+(.196 if v.co.y>0 else -.196)
        v.co=(d*cos(u),d*sin(u),h+v.co.z*.066)
    add(ob,'wood',.009)
    x,y=1.092*cos(a),1.092*sin(a)
    disc(x,y,h+.39,.019,.79,'blue',10,False)
    disc(x,y,h+.061,.046,.07,'patina',10,False)
    if j%3==0:ball(x,y,h+.78,.056,'gold')
for rad,dh,r,k in [(1.095,.78,.037,'oak'),(1.095,.63,.013,'gold'),(.976,-.105,.063,'blue')]:
    tube([(rad*cos(j*.095-2),rad*sin(j*.095-2),.164+j*.041+dh) for j in range(89)],r,k)
join('Spiral')

# Two-sided enamel shelf number and curled hanging bracket.
box(0,0,0,.11,1.065,.51,'black',.04)
box(.047,0,0,.049,1.008,.435,'gold',.022)
box(.073,0,0,.024,.954,.392,'blue',.013)
for side in [-1,1]:
    disc(.092,side*.421,0,.026,.016,'shine',10)
    disc(0,side*.342,.48,.016,.5,'patina',10,False)
    ball(0,side*.342,.265,.046,'gold')
bpy.ops.object.text_add(location=(.09,0,0),rotation=(pi/2,0,pi/2))
obj=bpy.context.object
obj.data.body='023'
obj.data.align_x='CENTER';obj.data.align_y='CENTER'
obj.data.size=.376;obj.data.space_character=1.09
obj.data.extrude=.006
bpy.ops.object.convert(target='MESH')
add(bpy.context.object,'paper')
join('Index')

# Narrow brass carriage tracks and a dangling catalogue lamp.
disc(0,0,.54,.014,1.08,'black',12,False)
for z,r in [(.16,.086),(.096,.11),(-.152,.297)]:
    disc(0,0,z,r,.035,'gold',20,False)
bpy.ops.mesh.primitive_cone_add(vertices=24,radius1=.292,radius2=.086,depth=.25,location=(0,0,-.022))
add(bpy.context.object,'blue',.008)
disc(0,0,-.172,.274,.018,'paper',24,False)
join('BellShade')
export('ClosedStacks')
