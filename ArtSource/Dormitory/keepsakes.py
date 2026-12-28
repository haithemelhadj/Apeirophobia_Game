"""Reading room props. Run with Blender 5 in background mode."""
from pathlib import Path
exec((Path(__file__).parent/'ward_mesh.py').read_text())

# Rolled enamel bed tags, visible from the aisle.
for label in ['021','023']:
    box(0,0,0,.027,.353,.144,'rim',.011)
    box(.013,0,0,.009,.339,.135,'gold',.004)
    box(.018,0,0,.006,.322,.12,'paper',.003)
    for s in [-1,1]:
        disc(.025,s*.142,0,.009,.005,'rim',12)
    bpy.ops.object.text_add(location=(.022,0,-.001),rotation=(pi/2,0,pi/2))
    txt=bpy.context.object
    txt.data.body=label
    txt.data.align_x='CENTER'
    txt.data.align_y='CENTER'
    txt.data.size=.123
    txt.data.extrude=.001
    txt.data.space_character=1.11
    bpy.ops.object.convert(target='MESH')
    add(bpy.context.object,'ink')
    join('Bed'+label)

# A bookmark pressed between the pages and left to unravel over the table edge.
def yarn(pts,r):
    curve=bpy.data.curves.new('Yarn','CURVE')
    curve.dimensions='3D'
    curve.resolution_u=4
    curve.bevel_depth=r
    curve.bevel_resolution=1
    path=curve.splines.new('BEZIER')
    path.bezier_points.add(len(pts)-1)
    for p,co in zip(path.bezier_points,pts):
        p.co=co
        p.handle_left_type=p.handle_right_type='AUTO'
    ob=bpy.data.objects.new('Yarn',curve)
    bpy.context.collection.objects.link(ob)
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active=ob
    bpy.ops.object.convert(target='MESH')
    add(bpy.context.object,'red')

disc(0,0,.086,.062,.15,'red',20,False)
for z in [.013,.165]:disc(0,0,z,.076,.023,'oak',22,False)
for i in range(9):disc(0,0,.032+i*.014,.065,.011,'red',24,False)
disc(0,0,.178,.031,.005,'ink',24,False)
yarn([(.055,0,.042),(.14,.084,.007),(.21,.038,.006),(.156,-.055,.006),(.085,-.19,.006),(.166,-.295,.006),(.34,-.31,.006),(.384,-.30,-.003),(.425,-.315,-.029),(.438,-.32,-.191),(.452,-.329,-.375)],.006)
ball(.452,-.329,-.375,.015,'red')
join('Bobbin')

# Two uneven runs of wax down each stub.
for i in range(11):
    a=2*pi*i/11
    h=.018+.095*(.5+.5*sin(a*4+.5))
    x,y=.049*cos(a),.049*sin(a)
    disc(x,y,-h/2,.009,h,'paper',9,False)
    ball(x,y,-h,.009,'paper')
disc(0,0,-.137,.081,.008,'paper',20,False)
join('Wax')
export('Keepsakes')
