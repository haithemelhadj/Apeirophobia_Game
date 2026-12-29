"""Render the steps and library carriage with NumPy and SciPy."""
from pathlib import Path
import numpy as np
from scipy.signal import butter, sosfilt
from scipy.io.wavfile import write

out=Path(__file__).resolve().parents[2]/'Assets/Audio/RollCall'
rng=np.random.default_rng(23)
rate=24000

def seconds(length):
    return np.arange(round(rate*length))/rate

def band(t,lo,hi):
    noise=rng.standard_normal(len(t))
    signal=sosfilt(butter(3,[lo,hi],fs=rate,btype='bandpass',output='sos'),noise)
    return signal/np.std(signal)

def save(name,data,peak):
    data=data/np.max(abs(data))*peak
    write(out/(name+'.wav'),rate,np.round(data*32767).astype('<i2'))

# Heel, sole, then a floorboard response. Vary the relative timing for each shoe.
for index in range(4):
    t=seconds(.72)
    samples=np.zeros(len(t))
    def contact(when,gain,weight):
        age=np.maximum(0,t-when)
        attack=1-np.exp(-age*1450)
        tone=sum(amp*np.sin(2*np.pi*f*age*weight)*np.exp(-age*decay)
                 for f,amp,decay in [(86,.31,21),(142,.73,41),(218,.32,29),(331,.16,52),(792,.12,84)])
        grain=.41*band(t,170,850)*np.exp(-age*66)+.16*band(t,1150,3350)*np.exp(-age*110)
        samples[:]+=gain*attack*(tone+grain)
    contact(.038,1,1.04-index*.032)
    contact(.109+index*.007,.36+index*.076,.94)
    samples+=band(t,440,2250)*.022*np.exp(-((t-.133-index*.009)/.058)**2)
    samples+=band(t,89,179)*.065*np.exp(-((t-.165)/.106)**2)
    samples*=np.minimum(1,t*36)
    save('Heel'+str(index),samples,.59)

# Weight on brass rollers, a reluctant start and the impact on the stop.
t=seconds(2.1)
env=np.interp(t,[0,.05,.23,.38,.65,1.32,1.68,1.85,2.1],[0,0,.47,.38,.83,.77,.4,0,0])
wheel=np.cumsum(env*49)/rate
grind=env*(band(t,39,102)*.32+band(t,162,318)*.12+band(t,650,1070)*.035)
grind*=.88+.12*np.cos(2*np.pi*wheel)
grind+=.12*env*np.sin(2*np.pi*(t*125+wheel*2))+.031*env*band(t,370,403)
for when,gain in [(.045,.54),(.22,.21),(1.71,.99),(1.806,.33)]:
    u=np.maximum(0,t-when)
    grind+=gain*(1-np.exp(-1400*u))*(np.sin(u*580)*np.exp(-21*u)+band(t,91,430)*np.exp(-u*41))
save('Carriage',grind,.76)
