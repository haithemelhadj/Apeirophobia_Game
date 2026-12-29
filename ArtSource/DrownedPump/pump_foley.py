"""Create loopable intake machinery and a single close water contact."""
import random, wave, math, array
from pathlib import Path
dst=Path(__file__).resolve().parents[2]/'Assets'/'Art'/'RollCall'/'Ward'
random.seed(23)
def sound(name,duration,step):
    values=[]
    low=high=deep=0
    rate=24000
    drops=[(random.uniform(.024,.266),random.uniform(268,980)) for i in range(11)]
    for i in range(int(duration*rate)):
        t=i/rate
        r=random.uniform(-1,1)
        high+=.465*(r-high)
        low+=.11*(high-low)
        deep+=.012*(low-deep)
        if step:
            s=(.35*high+low+deep)*math.exp(-9*t)
            for start,hz in drops:
                u=t-start
                if u>0:
                    s+=.056*math.exp(-32*u)*math.sin(math.tau*u*hz*(1+.68*u))
        else:
            cycle=math.sin(math.tau*t)
            s=(deep*2+low*.12+math.sin(math.tau*48*t+.19*cycle)*.124+math.sin(math.tau*96*t)*.041)*(.666+.22*cycle)
        values.append(s*min(1,t*160,(duration-t)*50))
    amplitude=22200/max(abs(s) for s in values)
    with wave.open(str(dst/(name+'.wav')),'wb') as f:
        f.setparams((1,2,rate,0,'NONE',''))
        f.writeframes(array.array('h',(int(s*amplitude) for s in values)).tobytes())
sound('WetStep',.75,True)
sound('IntakeMotor',6,False)
