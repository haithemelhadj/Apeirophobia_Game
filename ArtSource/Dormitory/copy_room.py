"""The copy room. Run with Blender in background mode."""
from pathlib import Path
exec((Path(__file__).parent/'ward_mesh.py').read_text())
import random
rnd=random.Random(21)
# Unattended card index, fitted brass label holders and dark turned pulls.
box(0,0,.866,.48,1.96,1.73,'rim',.014)
for z in [.085,1.66,1.725]:
    box(0,0,z,.62,2.034,.065,'wood',.014)
for col in range(4):
    y=(col-1.5)*.471
    for row in range(7):
        z=.237+.213*row
        x=.254+rnd.choice([0,0,0,0,.017,.042])
        box(x,y,z,.102,.45,.198,'wood' if rnd.random()<.72 else 'oak',.009)
        box(x+.056,y,z+.032,.014,.244,.078,'gold',.003)
        box(x+.065,y,z+.033,.006,.212,.055,rnd.choice(['paper','paper','rim']))
        disc(x+.069,y,z-.043,.024,.037,'patina',12)
        disc(x+.088,y,z-.043,.039,.011,'gold',12)
join('CardIndex')

# Ribbed clerestory and a half circle of spokes.
for side in [-1,1]:
    box(0,1.182*side,2.21,.171,.135,4.42,'wood',.015)
    box(.09,1.181*side,2.23,.057,.083,4.42,'oak',.009)
    for z in [.18,1.2,2.95,4.18]:
        box(.039,1.18*side,z,.216,.195,.104,'patina',.007)
for i in range(-3,4):
    box(0,i*.283,1.77,.071,.032,2.22,'blue',.003)
for z in [.64,1.14,2.86,4.1]:
    box(.034,0,z,.15,2.43,.089,'rim',.004)
box(.018,0,.276,.19,2.44,.512,'blue',.017)
for i in range(13):
    a=i*pi/12
    box(.066,.62*cos(a),2.87+.62*sin(a),.046,1.06,.039,'patina',.005,a)
for i in range(24):
    a=(i+.5)*pi/24
    box(.069,1.1*cos(a),2.87+1.1*sin(a),.073,.155,.062,'gold',.006,a+pi/2)
box(.156,0,.631,.36,2.46,.091,'wood',.016)
join('ListeningGlass')

# Paired desk lamps and an enamel reader number that is duplicated on purpose.
disc(0,0,.042,.219,.083,'blue',28,False)
disc(0,0,.088,.172,.018,'gold',28,False)
disc(0,0,.345,.022,.51,'gold',14,False)
for z in [.16,.44,.59]:ball(0,0,z,.047,'patina')
for side in [-1,1]:
    box(0,.222*side,.59,.041,.462,.029,'gold',.005)
    box(0,.428*side,.503,.033,.029,.177,'patina',.006)
box(.03,0,.523,.337,.707,.123,'blue',.048)
box(.03,0,.456,.354,.724,.024,'gold',.008)
join('CopyLamp')
box(0,0,0,.079,.748,.321,'rim',.024)
box(.04,0,0,.016,.714,.298,'gold',.008)
box(.051,0,0,.011,.674,.253,'paper',.004)
for side in [-1,1]:disc(.064,side*.29,0,.018,.013,'ink',12)
bpy.ops.object.text_add(location=(.06,0,0),rotation=(pi/2,0,pi/2))
obj=bpy.context.object
obj.data.body='021'
obj.data.align_x='CENTER';obj.data.align_y='CENTER'
obj.data.size=.26;obj.data.space_character=1.1;obj.data.extrude=.005
bpy.ops.object.convert(target='MESH')
add(bpy.context.object,'ink')
join('Reader')
export('CopyRoom')
