"""Filtered fire, coal pops and steam for the boiler room. Python standard library."""
from pathlib import Path
import array, math, random, wave
root = Path(__file__).resolve().parent
dst = root.parents[1]/"Assets"/"Art"/"RollCall"/"Ward"
random.seed(23)
rate=24000
def render(name,seconds,steam):
    values=[]
    low=mid=high=deep=pop=0.
    for i in range(rate*seconds):
        t=i/rate
        white=random.uniform(-1,1)
        high+=.43*(white-high)
        mid+=.08*(white-mid)
        low+=.033*(mid-low)
        deep+=.017*(low-deep)
        if random.random()<.00059:
            pop=random.uniform(.06,.45)
        pop*=.994
        sample=(high-mid)*.6 if steam else (low-deep)*2.2+mid*.093+pop*high
        breath=.83+.11*math.sin(t*math.pi*6/seconds)+.055*math.sin(t*math.pi*16/seconds)
        values.append(sample*breath*min(1,i/320,(rate*seconds-i)/320))
    with wave.open(str(dst/(name+'.wav')),'wb') as f:
        f.setparams((1,2,rate,0,'NONE',''))
        f.writeframes(array.array('h',(int(19200*x) for x in values)).tobytes())
render('BankedCoals',9,False)
render('PipeBreath',5,True)
