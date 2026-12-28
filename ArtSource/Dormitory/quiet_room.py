from pathlib import Path
exec((Path(__file__).parent/'ward_mesh.py').read_text())
# The library copy still carries 023's thread.
for z in [-.032,.032]:
    box(0,0,z,.264,.19,.012,'red',.005)
box(0,0,0,.247,.182,.056,'paper',.003)
box(0,-.093,0,.263,.022,.069,'red',.009)
box(.107,.007,.041,.009,.17,.004,'shine')
box(-.107,.007,.041,.009,.17,.004,'shine')
disc(0,0,.042,.048,.005,'gold',24,False)
disc(0,.011,.046,.037,.004,'red',24,False)
box(.1,0,.047,.21,.008,.004,'red')
box(.177,0,-.018,.117,.009,.007,'red')
join('Overdue')
for s in [-1,1]:
    box(0,s*.179,0,.43,.376,.024,'red',.006)
    box(0,s*.177,.032,.411,.335,.049,'paper',.01)
    for line in range(7):box(.037*line-.13,s*.183,.058,.006,.228,.003,'patina')
box(.203,0,.047,.389,.015,.01,'red')
box(.378,0,-.018,.014,.017,.12,'red')
join('ReadingCopy')
# A writing table built for two.
box(0,0,.64,1.13,2.62,.125,'wood',.032)
box(0,0,.705,1.02,2.4,.024,'blue',.01)
for s in [-1,1]:
    box(0,1.13*s,.535,1,.14,.16,'rim',.012)
    for i in [-1,1]:
        disc(.413*i,s*1.13,.306,.057,.61,'rim',14,False)
        for h in [.09,.39,.46]:disc(.413*i,s*1.13,h,.082,.038,'oak',14,False)
    box(.52,s*.885,.57,.061,.47,.079,'rim',.008)
    disc(.552,.88*s,.564,.03,.031,'gold',16)
    # Inkpot and candle tray
    disc(-.32,s*.89,.746,.146,.028,'gold',24,False)
    disc(-.32,s*.89,.82,.052,.171,'paper',20,False)
    disc(-.32,s*.89,.917,.01,.064,'ink',10,False)
join('ReadingTable')
box(0,0,.405,.5,.49,.077,'oak',.019)
for s in [-1,1]:
    for i in [-1,1]:
        box(i*.2,s*.21,.209,.04,.047,.418,'wood',.006)
    box(-.2,s*.21,.677,.037,.047,.63,'wood',.009)
    ball(-.2,s*.21,1,.049,'gold')
box(-.2,0,.91,.037,.471,.148,'wood',.008)
for i in range(5):box(-.2,(i-2)*.078,.65,.026,.035,.428,'rim',.003)
join('Chair')
for i in [-1,1]:
    box(0,i*.305,1.92,.113,.071,3.91,'wood',.012)
    for z in [.08,3.76]:
        box(0,i*.305,z,.126,.079,.091,'patina',.008)
        disc(.071,i*.305,z,.026,.023,'gold',12)
for i in range(11):box(0,0,.162+i*.33,.108,.58,.041,'oak',.007)
join('Ladder')
# Suspended inspection lamp, long iron spindle and punched brass rim.
disc(0,0,.454,.022,1.22,'rim',14,False)
for i in range(4):disc(0,0,.055+i*.037,.082,.025,'gold',24,False)
disc(0,0,-.036,.155,.14,'black',24,False)
bpy.ops.mesh.primitive_cone_add(vertices=32,radius1=.395,radius2=.135,depth=.274,location=(0,0,-.236))
add(bpy.context.object,'blue',.009)
disc(0,0,-.372,.408,.039,'gold',40,False)
disc(0,0,-.395,.351,.012,'paper',40,False)
ball(0,0,-.407,.091,'paper')
join('Inspector')
# Fitted double doors
for s in [-1,1]:
    box(0,s*.88,2,.19,1.748,4,'rim',.014)
    for h in [.65,2.47]:
        box(.122,s*.88,h,.092,1.46,h*.7+.36,'wood',.024)
        box(.164,s*.88,h,.063,1.34,h*.7+.21,'rim',.016)
    box(.19,.172*s,1.04,.056,.152,.384,'gold',.011)
    ball(.254,.172*s,1.07,.08,'shine')
    box(0,s*1.92,2.15,.52,.336,4.3,'black',.018)
    box(.22,s*1.92,2.15,.113,.126,4.3,'oak',.02)
box(0,0,4.15,.56,4.28,.346,'rim',.029)
box(.27,0,4.25,.038,4.22,.052,'gold')
join('ClosedDoors')
export('QuietRoom')