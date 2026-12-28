from pathlib import Path
exec((Path(__file__).parent/'ward_mesh.py').read_text())
# Octagonal school regulator with a narrow weight chamber.
box(.075,0,1.49,.20,.69,2.77,'rim',.032)
box(.18,0,1.23,.022,.60,1.57,'black',.009)
for s in [-1,1]:
    box(.205,.34*s,1.19,.173,.088,1.65,'wood',.014)
    box(.292,.34*s,1.19,.012,.021,1.61,'oak',.004)
    box(.275,.286*s,1.19,.025,.012,1.58,'gold',.004)
    for z in [.42,1.91]:
        box(.209,.34*s,z,.19,.132,.17,'oak',.016)
        disc(.316,.34*s,z,.044,.026,'gold',18)
    disc(.21,.267*s,3.022,.045,.18,'rim',16,False)
    ball(.21,.267*s,3.135,.065,'oak')
    ball(.21,.267*s,3.215,.024,'shine')
for i,(z,w,h) in enumerate([(.09,.88,.16),(.19,.95,.08),(.25,.84,.06),(.32,.80,.12),(1.99,.92,.09),(2.06,1,.06),(2.97,.88,.08),(3.03,.74,.044)]):
    box(.15,0,z,.34,w,h,'wood' if i%2 else 'rim',.018)
    box(.324,0,z+h*.24,.007,w*.97,.012,'gold' if i%2 else 'oak')
for s in [-1,1]:
    disc(.22,.216*s,1.525,.006,.963,'gold',10,False)
    disc(.22,.216*s,1.25+s*.123,.038,.26,'patina',16,False)
    for offset in [-.106,.106]:disc(.22,.216*s,1.25+s*.123+offset,.041,.019,'shine',16,False)
box(.19,0,3.11,.184,.19,.156,'wood',.02)
ball(.19,0,3.224,.102,'gold')
disc(.19,0,3.337,.027,.083,'shine',16,False)
Z=2.47
disc(.15,0,Z,.628,.24,'rim',8)
disc(.268,0,Z,.594,.068,'oak',8)
disc(.312,0,Z,.566,.045,'rim',8)
disc(.342,0,Z,.534,.042,'black')
join('Regulator')
ring(.364,0,Z,.513,.028,'gold')
ring(.389,0,Z,.49,.007,'shine')
disc(.373,0,Z,.486,.013,'paper',72)
ring(.384,0,Z,.452,.003,'ink')
ring(.384,0,Z,.289,.003,'patina')
ring(.383,0,Z,.277,.002,'gold')
for j in range(60):
    a=j*pi/30
    box(.384,.435*sin(a),Z+.435*cos(a),.005,.012 if j%5==0 else .005,.04 if j%5==0 else .017,'ink',0,-a)
# Engraved Roman indices built from strokes, including the clockmaker's four.
for j,label in enumerate(['XII','I','II','III','IIII','V','VI','VII','VIII','IX','X','XI']):
    a=j*pi/6
    widths=[.028 if c=='I' else .054 for c in label]
    q=-sum(widths)/2
    for c,w in zip(label,widths):
        q+=w/2
        for dx,dy,angle in ([(0,0,0)] if c=='I' else [(0,0,.42),(0,0,-.42)] if c=='X' else [(-.019,0,.38),(.019,0,-.38)]):
            box(.39,(q+dx)*cos(a)+.357*sin(a),Z-(q+dx)*sin(a)+.357*cos(a),.008,.012,.094,'ink',0,angle-a)
        q+=w/2
for length,angle,width in [(.294,-1.05,.026),(.405,.21,.016)]:
    box(.404,length*.38*sin(angle),Z+length*.38*cos(angle),.018,width,length*1.24,'ink',.004,-angle)
    ring(.415,length*.64*sin(angle),Z+length*.64*cos(angle),width*1.4,.009,'ink')
disc(.421,0,Z,.044,.025,'gold')
disc(.441,0,Z,.021,.022,'red')
join('IvoryDial')
box(.0,0,-.53,.026,.033,1.05,'patina',.004)
box(.019,0,-.53,.008,.009,1.05,'shine')
disc(.0,0,-1.047,.158,.048,'gold')
ring(.027,0,-1.047,.144,.01,'shine')
disc(.03,0,-1.047,.108,.016,'patina')
disc(.042,0,-1.047,.089,.015,'shine')
disc(.057,.034,-1.024,.076,.01,'patina')
disc(.0,0,-1.226,.028,.046,'gold',14,False)
join('MoonWeight')
export('LastBell')
