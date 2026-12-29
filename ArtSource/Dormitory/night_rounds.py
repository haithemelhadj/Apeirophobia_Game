"""Blender 5 in background mode. Scale in metres."""
from pathlib import Path
exec((Path(__file__).parent/'ward_mesh.py').read_text())
import random
rng=random.Random(23)

# The missing winding thread, brass ratchet and wooden cleat.
disc(0,0,0,.139,.044,'rim',28)
disc(.029,0,0,.119,.023,'gold',28)
disc(.063,0,0,.088,.075,'red',28)
disc(.102,0,0,.102,.021,'patina',28)
ring(.116,0,0,.091,.007,'shine')
disc(.119,0,0,.039,.039,'gold',12)
for i in range(6):
    a=i*pi/3
    disc(.115,.062*sin(a),.062*cos(a),.014,.007,'ink',10)
box(.147,.062,0,.018,.138,.031,'gold',.006)
disc(.172,.125,0,.028,.059,'oak',16)
join('Spool')
box(0,0,.124,.013,.012,.248,'red')
ring(0,0,0,.046,.01,'red')
disc(0,0,.058,.02,.029,'gold',12,False)
join('LoopPull')

# A rolling book bin and the book return bridge. Both leave a clear landing.
def shelf(z):
    box(0,0,z,1.366,.846,.064,'wood',.008)
    for s in [-1,1]:
        box(0,s*.413,z+.01,1.38,.032,.056,'oak',.006)
        box(s*.658,0,z+.012,.038,.863,.078,'patina',.005)
def books(x,z):
    y=-.37
    while y<.345:
        w=rng.uniform(.043,.079)
        h=rng.uniform(.19,.258)
        box(x,y+w/2,z+h/2,.246,w-.005,h,rng.choice(['blue','wood','red','rim','blue','oak']),.004)
        for band in [.17,.84]:
            box(x+.124,y+w/2,z+h*band,.006,w-.009,.009,'gold')
        y+=w
for s in [-1,1]:
    for i in [-1,1]:
        disc(.564*s,i*.309,.087,.081,.06,'ink',20)
        disc(.59*s,i*.309,.087,.048,.035,'gold',16)
        box(.62*s,i*.309,.143,.023,.062,.159,'patina',.005)
        box(.644*s,i*.378,.37,.056,.064,.363,'rim',.005)
shelf(.183)
shelf(.521)
books(.476,.216)
for s in [-1,1]:
    box(0,.433*s,.371,1.216,.028,.238,'blue',.007)
    for i in range(-3,4):
        disc(i*.149,0,.557,.017,.008,'gold',10,False)
    for i in [-1,1]:
        box(i*.282,.452*s,.366,.032,.014,.19,'gold',.004,-i*.45)
join('BookBin')

# Keep the lower edge just below standing height and above the crouched head.
shelf(1.003)
shelf(1.35)
books(.496,1.038)
for s in [-1,1]:
    for i in [-1,1]:
        box(.647*s,.388*i,.661,.049,.063,1.322,'rim',.006)
        box(.647*s,.388*i,.091,.067,.074,.125,'patina',.005)
    box(0,.39*s,1.192,1.272,.047,.276,'blue',.007)
    for i in range(-3,4):
        box(i*.094,.419*s,1.178+abs(i)*.017,.102,.02,.024,'gold',.003)
join('ReturnBridge')

# Numbered clasps on the chained book.
box(0,0,0,.08,.39,.166,'patina',.011)
for i in [-1,0,1]:
    box(.043,i*.102,0,.044,.087,.127,'blue',.008)
    for j in range(-2,3):
        box(.067,i*.102,j*.021,.008,.062,.009,'gold',.002)
for i in [-1,1]:disc(.047,i*.17,0,.014,.015,'shine',12)
join('BookClasp')
export('NightRounds')
