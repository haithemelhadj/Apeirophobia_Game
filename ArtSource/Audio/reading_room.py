"""Render the library's air, wood and floor sounds with NumPy and SciPy."""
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

# A low irregular draft with a weak whistle through the window boards.
t=seconds(19)
wind=band(t,65,173)*(.58+.15*np.sin(t*1.9)+.09*np.sin(t*.79))
wind+=.31*band(t,298,485)*(.59+.24*np.sin(t*.88))
wind+=.23*band(t,185,195)*(.5+.44*np.sin(t*.94))
wind+=.048*band(t,790,1890)
wind+=.13*band(t,541,550)*np.exp(-((t-8)/2.8)**2)
n=rate*2
phase=np.linspace(0,np.pi/2,n)
wind[:n]=wind[-n:]*np.cos(phase)+wind[:n]*np.sin(phase)
save('BetweenBoards',wind[:-n],.41)

# Chair feet stick, chatter, then settle. Model the wood with short decaying modes.
t=seconds(1.22)
env=np.interp(t,[0,.12,.22,.34,.47,.67,.96,1.12,1.22],[0,0,.67,.32,.77,.44,.18,0,0])
drag=env*(.4*band(t,130,380)+.22*band(t,550,1750)+.12*band(t,1900,2600))
rate_of_slip=49+18*np.sin(t*5.5)+6*np.sin(t*23)+rng.normal(0,5,len(t))
phase=np.cumsum(rate_of_slip)/rate
pulses=np.flatnonzero(np.diff(phase.astype(int)))
for sample in np.r_[pulses,int(.975*rate)]:
    tick=t[:min(int(.12*rate),len(t)-sample)]
    gain=.74 if sample==int(.975*rate) else env[sample]*rng.uniform(.2,1.2)
    for f,decay,level in [(113,34,1),(214,42,.54),(477,56,.34),(931,92,.11)]:
        drag[sample:sample+len(tick)]+=gain*level*np.sin(2*np.pi*f*tick)*np.exp(-decay*tick)
save('ChairOnBoards',drag,.66)
